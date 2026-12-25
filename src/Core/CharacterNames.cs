using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace CasualtiesUnknownPTBR.Core
{
    // Guardo só as frases que mudaram pra devolver a redação do Aqua quando o jogador desmarcar a opção.
    internal static class CharacterNames
    {
        private static readonly ConditionalWeakTable<Language, List<Action>> Undo = new();
        private static readonly Regex Mentions = new(@"\bExperimentos?\b");

        internal static void Refresh()
        {
            if (LocaleIdentity.IsActive() && Locale.currentLang != null)
                Apply(Locale.currentLang, Plugin.WelcomeSettings?.OriginalNames.Value == true);
        }

        // O mesmo PDA pode falar de um Experimento e do experimento feito no laboratório.
        private static string Original(string text) =>
            Mentions.Replace(text, match => match.Value == "Experimentos" ? "Experiments" : "Experiment");

        internal static void Apply(Language language, bool originals)
        {
            if (Undo.TryGetValue(language, out var undo))
            {
                if (originals) return;
                foreach (var restore in undo) restore();
                Undo.Remove(language);
                return;
            }
            if (!originals) return;

            undo = new List<Action>();
            Undo.Add(language, undo);
            void Change(string before, string after, Action<string> write)
            {
                if (before == after) return;
                undo.Add(() => write(before));
                write(after);
            }

            var other = language.other;
            foreach (string key in new[] { "experiment", "char0name", "tutorialspecieslock", "startlorenote" })
                if (other.TryGetValue(key, out var text))
                    Change(text, Original(text), value => other[key] = value);

            // Se eu trocar o apelido do SAW-03 no JSON, a ficha acompanha a chave milky.
            if (other.TryGetValue("milky", out var nickname) && !string.IsNullOrWhiteSpace(nickname))
            {
                if (other.TryGetValue("char1name", out var title))
                    Change(title, title.Replace(nickname, "Milky"), value => other["char1name"] = value);
                Change(nickname, "Milky", value => other["milky"] = value);
            }

            if (language.character.Length > 1 && language.character[1].TryGetValue("watchlike", out var watch))
            {
                for (int i = 0; i < watch.Count; i++)
                {
                    int index = i;
                    Change(watch[i], Original(watch[i]), value => watch[index] = value);
                }
            }

            // Os outros campos apontam pro desenho e pra fonte. O jogo procura os nomes em inglês.
            foreach (var group in language.notes)
                for (int i = 0; i < group.Count; i++)
                {
                    int index = i;
                    var note = group[i];
                    Change(note.text, Original(note.text), value => group[index] = (value, note.sprite, note.font));
                }
            for (int i = 0; i < language.pdaNotes.Count; i++)
            {
                int index = i;
                var note = language.pdaNotes[i];
                Change(note.text, Original(note.text), value => language.pdaNotes[index] = (value, note.sprite));
            }
        }
    }
}
