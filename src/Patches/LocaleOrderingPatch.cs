using System;
using System.Collections.Generic;
using HarmonyLib;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    // Ponho o Aqua no topo quando ele está disponível e mantenho a ordem dos outros idiomas.
    [HarmonyPatch(typeof(Locale), nameof(Locale.GetAllLanguages))]
    internal static class LocaleOrderingPatch
    {
        [HarmonyPostfix]
        private static void PutAquaFirst(List<MiniLang> __result)
        {
            if (__result == null)
            {
                return;
            }

            ValidateEntries(__result, UnityEngine.Application.dataPath, UnityEngine.Application.version,
                LocaleStartup.RecoveredAqua);
        }

        internal static void ValidateEntries(List<MiniLang> __result, string dataPath, string gameVersion,
            bool recoveredAqua = false)
        {
            NativeLanguageRead english = NativeLanguageSchema.Read(dataPath, "EN");
            foreach (MiniLang language in __result)
            {
                if (language == null) continue;
                if (language.reference == "error")
                {
                    // O jogo perdeu o nome do arquivo. Não dá para atribuir o erro a um idioma.
                    if (recoveredAqua && language.name == "<color=\"red\">Invalid!")
                    {
                        language.name = "Idioma indisponível";
                        language.description = "Não foi possível ler o arquivo deste idioma. O jogo abriu em inglês.";
                    }
                    continue;
                }
                NativeLanguageRead read = string.Equals(language.reference, "EN", StringComparison.OrdinalIgnoreCase)
                    ? english : NativeLanguageSchema.Read(dataPath, language.reference, english);
                if (read.Ready)
                {
                    if (string.Equals(language.reference, LocaleIdentity.Id, StringComparison.OrdinalIgnoreCase) &&
                        read.Language!.version != gameVersion)
                        language.name = read.Language.name + " (" + language.reference + ")";
                    continue;
                }
                language.name = ExternalLocalization.Get("locale.invalid.name", "<color=\"red\">Invalid!");
                if (string.Equals(language.reference, LocaleIdentity.Id, StringComparison.OrdinalIgnoreCase))
                {
                    language.name = "Português Brasileiro (indisponível)";
                    language.description = read.Status == NativeLanguageStatus.IncompatibleSchema
                        ? "O arquivo em português está incompleto para esta versão do jogo."
                        : "Não foi possível ler o arquivo da tradução em português.";
                    Plugin.Log?.LogWarning("[PTBR][Locale] " + read.Status + " " + read.Detail);
                }
                else language.description = read.Status + "\n" + read.Detail;
                language.reference = "error";
            }

            int aquaIndex = __result.FindIndex(
                language => language != null &&
                    string.Equals(language.reference, LocaleIdentity.Id, StringComparison.OrdinalIgnoreCase));
            if (aquaIndex <= 0)
            {
                return;
            }

            MiniLang aqua = __result[aquaIndex];
            __result.RemoveAt(aquaIndex);
            __result.Insert(0, aqua);
        }
    }
}
