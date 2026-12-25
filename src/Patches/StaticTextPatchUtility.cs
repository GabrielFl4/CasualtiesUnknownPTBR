using CasualtiesUnknownPTBR.Core;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Quando falta uma referência direta, procuro o texto pelo caminho na cena. Se uma atualização
    /// mudar esse caminho, aviso uma vez.
    /// </summary>
    internal static class StaticTextPatchUtility
    {
        private static readonly System.Collections.Generic.HashSet<string> MissingPaths =
            new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

        public static void Set(Transform root, string path, string id)
        {
            if (!LocaleIdentity.IsActive() || root == null)
            {
                return;
            }

            Transform? child = root.Find(path);
            TMP_Text? label = child == null ? null : child.GetComponent<TMP_Text>();
            if (label == null)
            {
                if (MissingPaths.Add(path))
                {
                    Plugin.Log?.LogWarning(
                        $"[PTBR] Serialized menu text was not found at '{path}'");
                }
                return;
            }

            label.text = ExternalLocalization.Get(id, label.text);
        }
    }
}
