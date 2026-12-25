using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Adapters
{
    /// <summary>
    /// O CUCoreLib 1.0.3 lê os mesmos dicionários de Language. Posso traduzir as chaves dele sem
    /// referenciar a DLL.
    /// </summary>
    internal sealed class NativeLocaleAdapter : ITranslationAdapter
    {
        public string Id => "native-locale";

        /// <summary>Em caso de conflito, vale o último arquivo na ordem alfabética.</summary>
        public int Apply(TranslationPackDocument document)
        {
            Language language = Locale.currentLang;
            TranslationSections sections = document.Translations ?? new TranslationSections();

            int applied = 0;
            applied += Merge(language.main, sections.Main);
            applied += Merge(language.buildings, sections.Buildings);
            applied += Merge(language.moodles, sections.Moodles);
            applied += Merge(language.other, sections.Other);
            applied += MergeCharacter(language.character, sections.Character);
            return applied;
        }

        private static int MergeCharacter(
            Dictionary<string, List<string>>[]? destination,
            Dictionary<string, List<string>>[]? source)
        {
            if (destination == null || source == null) return 0;
            int applied = 0;
            for (int character = 0; character < source.Length && character < destination.Length; character++)
            {
                if (source[character] == null || destination[character] == null) continue;
                foreach (KeyValuePair<string, List<string>> entry in source[character])
                {
                    if (string.IsNullOrWhiteSpace(entry.Key) || entry.Value == null ||
                        entry.Value.Count == 0 || entry.Value.Exists(line => line == null)) continue;
                    destination[character][entry.Key] = new List<string>(entry.Value);
                    applied += entry.Value.Count;
                }
            }
            return applied;
        }

        private static int Merge(
            IDictionary<string, string> destination,
            IDictionary<string, string>? source)
        {
            if (source == null)
            {
                return 0;
            }

            int applied = 0;
            foreach (KeyValuePair<string, string> entry in source)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || entry.Value == null)
                {
                    continue;
                }

                destination[entry.Key] = entry.Value;
                applied++;
            }

            return applied;
        }
    }
}
