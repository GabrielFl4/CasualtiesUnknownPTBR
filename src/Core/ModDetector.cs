using System;
using BepInEx.Bootstrap;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Consulto o Chainloader na hora de aplicar o arquivo. No Awake do Aqua ainda pode faltar o mod
    /// que vai usar a tradução.
    /// </summary>
    internal sealed class ModDetector
    {
        /// <summary>
        /// Comparo os GUIDs sem diferenciar maiúsculas,
        /// mesmo se o dicionário do BepInEx fizer essa distinção.
        /// </summary>
        public bool IsLoaded(string guid)
        {
            foreach (string loadedGuid in Chainloader.PluginInfos.Keys)
            {
                if (string.Equals(loadedGuid, guid, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
