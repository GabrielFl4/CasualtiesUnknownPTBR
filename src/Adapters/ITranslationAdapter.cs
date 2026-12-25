using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Adapters
{
    /// <summary>
    /// Cada adaptador aplica um formato de tradução. O Id precisa bater com o campo adapter do arquivo.
    /// </summary>
    internal interface ITranslationAdapter
    {
        string Id { get; }

        /// <summary>Retorna o número de entradas gravadas.</summary>
        int Apply(TranslationPackDocument document);
    }
}
