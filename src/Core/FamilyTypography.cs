using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using Object = UnityEngine.Object;

namespace CasualtiesUnknownPTBR.Core
{
    // Cada fonte do jogo recebe o próprio complemento de glifos enquanto o Aqua está ativo.
    internal static class FamilyTypography
    {
        private const string Prefix = "Aqua.Fonts.";
        private static readonly Assembly Assembly = typeof(FamilyTypography).Assembly;
        private static readonly HashSet<string> Available = new HashSet<string>(
            Assembly.GetManifestResourceNames().Where(s => s.StartsWith(Prefix, StringComparison.Ordinal) && s.EndsWith(".aqua", StringComparison.Ordinal))
                .Select(s => s.Substring(Prefix.Length, s.Length - Prefix.Length - 5)), StringComparer.Ordinal);

        // Guardo quais caracteres substituí e se precisei criar a lista de fontes de reserva pra
        // desfazer a troca depois.
        private sealed class Pair
        {
            internal TMP_FontAsset Parent = null!;
            internal TMP_FontAsset Supplement = null!;
            internal uint[] Replaced = Array.Empty<uint>();
            internal bool CreatedList;
        }

        private static readonly Dictionary<TMP_FontAsset, Pair> Pairs = new Dictionary<TMP_FontAsset, Pair>();
        private static readonly HashSet<TMP_FontAsset> Rejected = new HashSet<TMP_FontAsset>();
        private static readonly Dictionary<string, TMP_FontAsset> ByProfile = new Dictionary<string, TMP_FontAsset>();
        private static readonly Dictionary<string, uint[]> Replacements = new Dictionary<string, uint[]>();
        private static readonly Dictionary<string, JObject> Definitions = new Dictionary<string, JObject>();

        internal static Stream Open(string resource) =>
            Assembly.GetManifestResourceStream(Prefix + resource) ?? throw new FileNotFoundException(resource);

        internal static JObject ReadInfo(ZipArchive zip)
        {
            using var stream = zip.GetEntry("dados.json")!.Open();
            using var reader = new StreamReader(stream);
            return JObject.Parse(reader.ReadToEnd());
        }

        internal static byte[] ReadEntry(ZipArchive zip, string name)
        {
            using var entry = zip.GetEntry(name)!.Open();
            using var bytes = new MemoryStream();
            entry.CopyTo(bytes);
            return bytes.ToArray();
        }

        private static void Set(TMP_FontAsset font, string name, object value) =>
            typeof(TMP_FontAsset).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
                .SetValue(font, value);

        private static TMP_FontAsset Load(TMP_FontAsset parent, JObject info, byte[] bytes)
        {
            int w = (int)info["largura"]!, h = (int)info["altura"]!;
            if (w <= 0 || h <= 0 || bytes.Length != checked(w * h)) throw new InvalidDataException(parent.name);
            var font = ScriptableObject.CreateInstance<TMP_FontAsset>();
            var texture = new Texture2D(w, h, TextureFormat.Alpha8, false, true);
            var material = new Material(parent.material);
            try
            {
                font.name = "Aqua PT " + parent.name;
                texture.name = font.name + " Atlas";
                texture.filterMode = parent.atlasTexture.filterMode;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.LoadRawTextureData(bytes);
                texture.Apply(false, true);
                material.name = font.name + " Material";
                material.mainTexture = texture;
                if (material.HasProperty("_TextureWidth")) material.SetFloat("_TextureWidth", w);
                if (material.HasProperty("_TextureHeight")) material.SetFloat("_TextureHeight", h);
                font.material = material;
                font.faceInfo = parent.faceInfo;
                font.normalStyle = parent.normalStyle;
                font.normalSpacingOffset = parent.normalSpacingOffset;
                font.boldStyle = parent.boldStyle;
                font.boldSpacing = parent.boldSpacing;
                font.italicStyle = parent.italicStyle;
                font.tabSize = parent.tabSize;
                font.atlasTextures = new[] { texture };
                font.atlasPopulationMode = AtlasPopulationMode.Static;
                Set(font, "version", "1.1.0");
                Set(font, "atlasWidth", w);
                Set(font, "atlasHeight", h);
                Set(font, "atlasPadding", parent.atlasPadding);
                Set(font, "atlasRenderMode", parent.atlasRenderMode);
                foreach (JArray row in info["glifos"]!)
                {
                    uint cp = (uint)row[0];
                    var rect = new GlyphRect((int)row[1], (int)row[2], (int)row[3], (int)row[4]);
                    var metrics = new GlyphMetrics((float)row[5], (float)row[6], (float)row[7], (float)row[8], (float)row[9]);
                    var glyph = new Glyph(cp, metrics, rect, (float)row[11], 0);
                    font.glyphTable.Add(glyph);
                    font.characterTable.Add(new TMP_Character(cp, font, glyph) { scale = (float)row[10] });
                }
                font.ReadFontAssetDefinition();
                Object.DontDestroyOnLoad(font);
                Object.DontDestroyOnLoad(texture);
                Object.DontDestroyOnLoad(material);
                return font;
            }
            catch
            {
                Object.Destroy(material);
                Object.Destroy(texture);
                Object.Destroy(font);
                throw;
            }
        }

        internal static bool IsNativeFamily(TMP_FontAsset font) =>
            font != null && (Available.Contains(font.name) || font.name == "ScienceUnifont" ||
                font.name == "unifont" || font.name == "Aqua Unifont Symbols SDF");

        internal static void Attach(TMP_FontAsset? parent)
        {
            if (parent == null || Pairs.ContainsKey(parent) || Rejected.Contains(parent) || !Available.Contains(parent.name)) return;
            string name = parent.name;
            if (parent.material == null || parent.atlasTexture == null) return;
            try
            {
                string key = name + "/" + parent.material.GetInstanceID();
                if (!Definitions.TryGetValue(name, out JObject info))
                {
                    using var resource = Open(name + ".aqua");
                    using var zip = new ZipArchive(resource, ZipArchiveMode.Read);
                    Definitions[name] = info = ReadInfo(zip);
                }
                if ((string)info["nome"]! != name || (int)info["pontos"]! != parent.faceInfo.pointSize ||
                        Mathf.Abs((float)info["escala"]! - parent.faceInfo.scale) > 0.001f ||
                        (string)info["modo"]! != parent.atlasRenderMode.ToString() ||
                        (int)info["padding"]! != parent.atlasPadding ||
                        (string)info["shader"]! != parent.material.shader.name ||
                        (string)info["filtro"]! != parent.atlasTexture.filterMode.ToString())
                    throw new InvalidDataException("Perfil de renderização diferente do inventário");
                if (!ByProfile.TryGetValue(key, out TMP_FontAsset supplement) || supplement == null)
                {
                    using var resource = Open(name + ".aqua");
                    using var zip = new ZipArchive(resource, ZipArchiveMode.Read);
                    supplement = Load(parent, info, ReadEntry(zip, "atlas.alfa"));
                    ByProfile[key] = supplement;
                    Replacements[key] = info["substituir"]!.Values<uint>().ToArray();
                }
                var pair = new Pair { Parent = parent, Supplement = supplement, Replaced = Replacements[key],
                    CreatedList = parent.fallbackFontAssetTable == null };
                if (parent.fallbackFontAssetTable == null) parent.fallbackFontAssetTable = new List<TMP_FontAsset>();
                parent.fallbackFontAssetTable.Remove(supplement);
                parent.fallbackFontAssetTable.Insert(0, supplement);
                Pairs.Add(parent, pair);
                parent.ReadFontAssetDefinition();
                foreach (uint cp in pair.Replaced) parent.characterLookupTable[cp] = supplement.characterLookupTable[cp];
            }
            catch (Exception e)
            {
                Rejected.Add(parent);
                Plugin.Log?.LogWarning("[PTBR] Tipografia de " + name + ". " + e.Message);
            }
        }

        internal static void Refresh() => SetActive(LocaleIdentity.IsActive());

        internal static void RestoreOverrides(TMP_FontAsset parent)
        {
            if (Pairs.TryGetValue(parent, out Pair pair))
                foreach (uint cp in pair.Replaced) parent.characterLookupTable[cp] = pair.Supplement.characterLookupTable[cp];
        }

        internal static void SetActive(bool active)
        {
            if (!active && Pairs.Count == 0)
            {
                LegacyTypography.Refresh(false);
                return;
            }
            var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (!active)
            {
                var own = new HashSet<TMP_FontAsset>(Pairs.Values.Select(p => p.Supplement));
                Pair[] attached = Pairs.Values.ToArray();
                Pairs.Clear();
                foreach (Pair pair in attached)
                {
                    if (pair.Parent == null) continue;
                    pair.Parent.fallbackFontAssetTable?.Remove(pair.Supplement);
                    if (pair.CreatedList && pair.Parent.fallbackFontAssetTable?.Count == 0)
                        pair.Parent.fallbackFontAssetTable = null;
                    pair.Parent.ReadFontAssetDefinition();
                }
                foreach (var font in all)
                    if (font != null && font.material != null && !own.Contains(font) && font.characterLookupTable.Values.Any(c => c.textAsset is TMP_FontAsset owner && own.Contains(owner)))
                        font.ReadFontAssetDefinition();
            }
            else
            {
                foreach (var destroyed in Pairs.Keys.Where(k => k == null).ToArray()) Pairs.Remove(destroyed);
                Rejected.RemoveWhere(font => font == null);
                foreach (var font in all) Attach(font);
            }
            foreach (var label in Resources.FindObjectsOfTypeAll<TMP_Text>())
                if (label != null && label.gameObject.scene.IsValid())
                {
                    label.havePropertiesChanged = true;
                    label.SetAllDirty();
                }
            LegacyTypography.Refresh(active);
        }
    }
}
