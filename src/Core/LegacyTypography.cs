using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Core
{
    // Refaço a Perfect DOS VGA 437 a partir da fonte do jogo e guardo a original de cada campo pra
    // troca de idioma.
    internal static class LegacyTypography
    {
        private static readonly Dictionary<Text, Font> Originals = new Dictionary<Text, Font>();
        private static Font? repaired;
        private static Font? nativeSource;
        private static bool failed;

        private static string Digest(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        internal static Font Load()
        {
            if (repaired != null) return repaired;
            using var resource = FamilyTypography.Open("PerfectDOSVGA437.aqdos");
            using var zip = new ZipArchive(resource, ZipArchiveMode.Read);
            var meta = FamilyTypography.ReadInfo(zip);
            string hash = (string)meta["final"]!;
            using var file = File.OpenRead(Path.Combine(Application.dataPath, "resources.assets"));
            file.Position = (long)meta["offset"]!;
            using var input = new BinaryReader(file);
            byte[] original = input.ReadBytes((int)meta["tamanho"]!);
            if (Digest(original) != (string)meta["original"]!) throw new InvalidDataException("Edição de Perfect DOS desconhecida");
            using var patch = new BinaryReader(zip.GetEntry("diferencas.bin")!.Open());
            using var output = new MemoryStream();
            long read = 0, length = zip.GetEntry("diferencas.bin")!.Length;
            while (read < length)
            {
                int offset = patch.ReadInt32(), count = patch.ReadInt32();
                read += 8;
                if (offset >= 0) output.Write(original, offset, count);
                else
                {
                    output.Write(patch.ReadBytes(count), 0, count);
                    read += count;
                }
            }
            byte[] data = output.ToArray();
            if (Digest(data) != hash) throw new InvalidDataException("Falha ao recuperar a fonte DOS");
            var bundle = AssetBundle.LoadFromMemory(data);
            if (bundle == null) throw new InvalidDataException("Falha ao abrir o recurso DOS");
            Font font;
            try
            {
                font = bundle.LoadAsset<Font>("assets/aqua-dos.ttf");
                if (font == null || !font.dynamic) throw new InvalidDataException("Importação da fonte DOS");
                font.name = "Aqua Perfect DOS VGA 437";
                UnityEngine.Object.DontDestroyOnLoad(font);
            }
            finally { bundle.Unload(false); }
            repaired = font;
            return font;
        }

        internal static void Apply(Text label)
        {
            if (failed || label == null || !label.gameObject.scene.IsValid() || label.font == null) return;
            if (label.font == repaired && nativeSource != null)
            {
                if (!Originals.ContainsKey(label)) Originals.Add(label, nativeSource);
                return;
            }
            if (label.font.name != "PerfectDOSVGA437") return;
            try
            {
                Font font = Load();
                nativeSource = label.font;
                Originals[label] = label.font;
                label.font = font;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log?.LogWarning("[PTBR] Fonte da interface legada. " + e.Message);
            }
        }

        internal static void Refresh(bool active)
        {
            if (active)
            {
                foreach (var label in Resources.FindObjectsOfTypeAll<Text>())
                    if (label != null && label.gameObject.scene.IsValid()) Apply(label);
                return;
            }
            foreach (var pair in Originals)
                if (pair.Key != null && pair.Key.font == repaired) pair.Key.font = pair.Value;
            Originals.Clear();
        }
    }
}
