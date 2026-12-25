using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CasualtiesUnknownPTBR.Core
{
    internal enum NativeLanguageStatus { Ready, MissingFile, InvalidJson, IncompatibleSchema, InvalidPreference, UnreadableFile, EmptyFallback }

    // Guardo o motivo da falha e se precisei completar o idioma com o inglês.
    internal sealed class NativeLanguageRead
    {
        internal string Id { get; }
        internal NativeLanguageStatus Status { get; }
        internal Language? Language { get; }
        internal string Detail { get; }
        internal string VersionWarning { get; }
        internal JObject? EnglishTemplate { get; }
        internal bool NeedsOverlay { get; }
        internal bool Ready => Status == NativeLanguageStatus.Ready && Language != null;

        internal NativeLanguageRead(string id, NativeLanguageStatus status, Language? language, string detail,
            string versionWarning = "", JObject? englishTemplate = null, bool needsOverlay = false)
        {
            Id = id;
            Status = status;
            Language = language;
            Detail = detail;
            VersionWarning = versionWarning;
            EnglishTemplate = englishTemplate;
            NeedsOverlay = needsOverlay;
        }
    }

    // Confiro se o jogo consegue usar o idioma antes de trocar a instância de Language.
    internal static class NativeLanguageSchema
    {
        internal const string ExpectedVersion = BuiltGameProfile.LanguageVersion;
        private static readonly Regex SafeId = new Regex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z", RegexOptions.CultureInvariant);

        internal static bool IsReference(string? id) => !string.IsNullOrWhiteSpace(id) &&
            SafeId.IsMatch(id!) && !string.Equals(id, "error", StringComparison.OrdinalIgnoreCase);

        internal static NativeLanguageRead Read(string dataPath, string id, NativeLanguageRead? english = null)
        {
            if (!IsReference(id)) return new NativeLanguageRead(id, NativeLanguageStatus.InvalidPreference, null, "Invalid language reference");
            string file = Path.Combine(dataPath, "Lang", id + ".json");
            if (!File.Exists(file)) return new NativeLanguageRead(id, NativeLanguageStatus.MissingFile, null, file);
            try
            {
                var settings = new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
                // Uma data escrita no texto também precisa continuar sendo uma string.
                using var reader = new JsonTextReader(new StringReader(File.ReadAllText(file))) { DateParseHandling = DateParseHandling.None };
                JToken token = JToken.Load(reader, settings);
                while (reader.Read())
                    if (reader.TokenType != JsonToken.Comment) return Bad(id, "Unexpected content after language object");
                if (!(token is JObject root)) return Bad(id, "Language root must be an object");
                if (!HasText(root["name"]) || !HasText(root["version"])) return Bad(id, "Missing language name or version");
                string version = (string)root["version"]!;
                string warning = version == ExpectedVersion ? "" : "Language.version=" + version + " (tested " + ExpectedVersion + ")";
                Language? language = root.ToObject<Language>();
                if (string.Equals(id, "EN", StringComparison.OrdinalIgnoreCase))
                {
                    if (!IsUsable(language)) return Bad(id, "Incomplete official EN");
                    return new NativeLanguageRead(id, NativeLanguageStatus.Ready, language, file, warning, root);
                }

                english ??= Read(dataPath, "EN");
                if (english.EnglishTemplate == null) return Bad(id, "Official EN unavailable: " + english.Status + " " + english.Detail);
                var merge = new EnglishFallback();
                merge.Complete(root, english.EnglishTemplate);
                if (!merge.HasLocalText) return Bad(id, "No usable translated entries");
                if (merge.NeedsOverlay) language = root.ToObject<Language>();
                if (!IsUsable(language)) return Bad(id, "Incomplete native language data");
                if (version != english.Language!.version)
                    warning = "Language.version=" + version + " (installed EN " + english.Language.version + ")";
                if (merge.Paths.Count > 0)
                    warning = (warning.Length == 0 ? "" : warning + ". ") + "EN fallback (" + merge.Paths.Count + "): " +
                        string.Join(", ", merge.Paths.Take(12)) + (merge.Paths.Count > 12 ? ", ..." : "");
                return new NativeLanguageRead(id, NativeLanguageStatus.Ready, language, file, warning, needsOverlay: merge.NeedsOverlay);
            }
            catch (JsonReaderException ex) { return new NativeLanguageRead(id, NativeLanguageStatus.InvalidJson, null, ex.Message); }
            catch (JsonSerializationException ex) { return Bad(id, ex.Message); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { return new NativeLanguageRead(id, NativeLanguageStatus.UnreadableFile, null, ex.Message); }
        }

        private static bool HasText(JToken? value) => value?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string?)value);

        private static NativeLanguageRead Bad(string id, string detail) =>
            new NativeLanguageRead(id, NativeLanguageStatus.IncompatibleSchema, null, detail);

        // Preencho só as lacunas que consigo associar à mesma entrada no inglês.
        private sealed class EnglishFallback
        {
            internal readonly List<string> Paths = new List<string>();
            internal bool HasLocalText { get; private set; }
            internal bool NeedsOverlay { get; private set; }

            internal void Complete(JObject local, JObject english)
            {
                foreach (JProperty section in english.Properties())
                {
                    if (section.Name == "name" || section.Name == "description" || section.Name == "version") continue;
                    JToken? replacement = Repair(local[section.Name], section.Value, section.Name,
                        section.Name == "character" || section.Name == "notes");
                    if (replacement != null) local[section.Name] = replacement;
                }
            }

            private JToken? Repair(JToken? local, JToken english, string path, bool indexedGroups = false)
            {
                if (local?.Type != english.Type) return FromEnglish(english, path);
                if (local is JObject obj && english is JObject reference)
                {
                    // Os recursos identificam a nota e precisam existir nesta instalação.
                    bool isNote = (path.StartsWith("notes/", StringComparison.Ordinal) || path.StartsWith("pdaNotes/", StringComparison.Ordinal)) &&
                        reference["Item1"] != null && reference["Item2"] != null;
                    if (isNote && (!JToken.DeepEquals(obj["Item2"], reference["Item2"]) || !JToken.DeepEquals(obj["Item3"], reference["Item3"])))
                        return FromEnglish(english, path);
                    foreach (JProperty entry in reference.Properties())
                    {
                        if (isNote && (entry.Name == "Item2" || entry.Name == "Item3")) continue;
                        JToken? replacement = Repair(obj[entry.Name], entry.Value, path + "/" + entry.Name);
                        if (replacement != null) obj[entry.Name] = replacement;
                    }
                }
                else if (local is JArray list && english is JArray items)
                {
                    // O jogo usa o índice do personagem e da camada.
                    // Dentro de cada um, as falas não têm ID.
                    if (!indexedGroups && list.Count != items.Count)
                    {
                        if (items.Count > 0 && items[0] is JObject note && note["Item2"] != null)
                            return AlignNotes(list, items, path);
                        return FromEnglish(english, path);
                    }
                    while (list.Count > items.Count)
                    {
                        NeedsOverlay = true;
                        list.RemoveAt(list.Count - 1);
                    }
                    for (int i = 0; i < items.Count; i++)
                    {
                        JToken? replacement = Repair(i < list.Count ? list[i] : null, items[i], path + "/" + i);
                        if (replacement == null) continue;
                        if (i == list.Count) list.Add(replacement);
                        else list[i] = replacement;
                    }
                }
                else if (english.Type == JTokenType.String)
                {
                    if (HasText(english) && !HasText(local)) return FromEnglish(english, path);
                    if (HasText(local)) HasLocalText = true;
                }
                return null;
            }

            private JArray AlignNotes(JArray local, JArray english, string path)
            {
                // Um recurso repetido não identifica uma nota depois de uma inserção ou remoção.
                NeedsOverlay = true;
                var previous = local.OfType<JObject>().ToLookup(Resource);
                var current = english.OfType<JObject>().ToLookup(Resource);
                var result = new JArray();
                for (int i = 0; i < english.Count; i++)
                {
                    var entry = (JObject)english[i];
                    var key = Resource(entry);
                    var matches = previous[key];
                    if (matches.Count() != 1 || current[key].Count() != 1)
                    {
                        result.Add(FromEnglish(entry, path + "/" + i));
                        continue;
                    }
                    var copy = (JObject)matches.First().DeepClone();
                    result.Add(Repair(copy, entry, path + "/" + i) ?? copy);
                }
                return result;
            }

            private static (string?, string?) Resource(JObject note) =>
                ((string?)note["Item2"], (string?)note["Item3"]);

            private JToken FromEnglish(JToken value, string path)
            {
                NeedsOverlay = true;
                Paths.Add(path);
                return value.DeepClone();
            }
        }

        internal static NativeLanguageStatus Classify(Language? language) => IsUsable(language) ? NativeLanguageStatus.Ready :
            language == null || language.main == null || language.main.Count == 0 ? NativeLanguageStatus.EmptyFallback : NativeLanguageStatus.IncompatibleSchema;

        private static bool HasEntries(Dictionary<string, string>? dictionary) =>
            dictionary != null && dictionary.Count > 0 && dictionary.Values.All(value => value != null);

        internal static bool IsUsable(Language? language) => language != null &&
            !string.IsNullOrWhiteSpace(language.version) && !string.IsNullOrWhiteSpace(language.name) &&
            HasEntries(language.main) && HasEntries(language.buildings) && HasEntries(language.moodles) && HasEntries(language.other) &&
            language.character?.Length >= 3 &&
            language.character.All(c => c != null && c.Count > 0 && c.Values.All(lines => lines != null && lines.Count > 0 && lines.All(line => line != null))) &&
            language.notes?.Length > 0 && language.notes.All(notes => notes != null && notes.Count > 0 &&
                notes.All(note => note.Item1 != null && note.Item2 != null && note.Item3 != null)) &&
            language.pdaNotes?.Count > 0 && language.pdaNotes.All(note => note.Item1 != null && note.Item2 != null) &&
            language.pauseQuotes?.Count > 0 && language.pauseQuotes.Values.All(values =>
                values != null && values.Count > 0 && values.All(value => !string.IsNullOrWhiteSpace(value))) &&
            new[] { "discretionwarning", "tutorialwarning", "startlorenote" }.All(key =>
                language.other.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value));
    }
}
