using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CasualtiesUnknownPTBR.Adapters;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Aplico os arquivos na ordem em que foram registrados.
    /// Se um adaptador falhar, continuo com o próximo.
    /// </summary>
    internal sealed class TranslationRegistry
    {
        private readonly List<RegisteredTranslationPack> _packs = new List<RegisteredTranslationPack>();

        public int Count => _packs.Count;

        internal bool Contains(string guid) => _packs.Exists(pack => string.Equals(
            pack.Document.TargetGuid, guid, StringComparison.OrdinalIgnoreCase));

        public void Add(TranslationPackDocument document, string sourcePath)
        {
            _packs.Add(new RegisteredTranslationPack(document, sourcePath));
        }

        /// <summary>
        /// O retorno conta entradas traduzidas. O parâmetro de saída conta arquivos aplicados.
        /// </summary>
        public int Apply(
            IReadOnlyDictionary<string, ITranslationAdapter> adapters,
            ModDetector modDetector,
            ManualLogSource logger,
            out int appliedPackCount,
            string? targetGuid = null)
        {
            int translatedEntries = 0;
            appliedPackCount = 0;

            foreach (RegisteredTranslationPack pack in _packs)
            {
                if (targetGuid != null && !string.Equals(
                    pack.Document.TargetGuid, targetGuid, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!modDetector.IsLoaded(pack.Document.TargetGuid))
                {
                    logger.LogInfo(
                        $"[PTBR] Skipped {System.IO.Path.GetFileName(pack.SourcePath)}. " +
                        $"Target mod {pack.Document.TargetGuid} is not loaded.");
                    continue;
                }

                if (!adapters.TryGetValue(pack.Document.Adapter, out ITranslationAdapter adapter))
                {
                    logger.LogWarning(
                        $"[PTBR] Adapter '{pack.Document.Adapter}' is unavailable for {pack.SourcePath}");
                    continue;
                }

                try
                {
                    translatedEntries += adapter.Apply(pack.Document);
                    appliedPackCount++;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        $"[PTBR] Could not apply {pack.SourcePath}. " +
                        $"{exception.GetType().Name}: {exception.Message}");
                }
            }

            return translatedEntries;
        }
    }

    /// <summary>
    /// Guardo o caminho junto do conteúdo pra identificar o arquivo se o adaptador falhar.
    /// </summary>
    internal sealed class RegisteredTranslationPack
    {
        public RegisteredTranslationPack(TranslationPackDocument document, string sourcePath)
        {
            Document = document;
            SourcePath = sourcePath;
        }

        public TranslationPackDocument Document { get; }

        public string SourcePath { get; }
    }
}
