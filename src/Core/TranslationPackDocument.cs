using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>O GUID indica qual mod recebe os textos. O adaptador diz como aplicar cada seção.</summary>
    internal sealed class TranslationPackDocument
    {
        [JsonProperty("schemaVersion")]
        public int SchemaVersion { get; set; }

        [JsonProperty("targetGuid")]
        public string TargetGuid { get; set; } = string.Empty;

        [JsonProperty("adapter")]
        public string Adapter { get; set; } = string.Empty;

        [JsonProperty("translations")]
        public TranslationSections Translations { get; set; } = new TranslationSections();
    }

    /// <summary>Os nomes das seções precisam bater com os campos de Language.</summary>
    internal sealed class TranslationSections
    {
        [JsonProperty("main")]
        public Dictionary<string, string> Main { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        [JsonProperty("buildings")]
        public Dictionary<string, string> Buildings { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        [JsonProperty("moodles")]
        public Dictionary<string, string> Moodles { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        [JsonProperty("other")]
        public Dictionary<string, string> Other { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        // O índice é o charType do jogo. Os arquivos antigos podem vir sem as falas.
        [JsonProperty("character", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, List<string>>[]? Character { get; set; }
    }
}
