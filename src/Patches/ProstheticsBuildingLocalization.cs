using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    // Updates the labels on neuromod_box and augment_box after CUCoreLib runs.
    internal static partial class ProstheticsLocalizationPatch
    {
        // Saves each building's original text for switching back to English.
        private sealed class BuildingSnapshot
        {
            internal BuildingEntity Building = null!;
            internal string Name = string.Empty;
            internal string Description = string.Empty;
        }

        private static readonly List<BuildingSnapshot> NativeBuildings = new List<BuildingSnapshot>();

        private static bool IsNativeBuilding(string id) => id == "neuromod_box" || id == "augment_box";

        // CUCoreLib's PreserveRegisteredBuildingLocale overwrites Start's translation with English.
        // Fix the instance here because network snapshots use the shared definition.
        [HarmonyAfter("net.cucorelib")]
        private static void NativeBuildingStartPostfix(BuildingEntity __instance)
        {
            if (!Modules.TryGetValue("NativeLocale", out ModuleState state) ||
                __instance is null || !IsNativeBuilding(__instance.id)) return;

            NativeBuildings.RemoveAll(snapshot => snapshot.Building == null);
            BuildingSnapshot? existing = NativeBuildings.Find(snapshot => ReferenceEquals(snapshot.Building, __instance));
            if (existing == null)
            {
                existing = new BuildingSnapshot
                {
                    Building = __instance, Name = __instance.fullName, Description = __instance.description,
                };
                NativeBuildings.Add(existing);
            }
            state.ReapplyNative();
            ApplyNativeBuildingText(__instance, LocaleIdentity.IsActive(), existing.Name, existing.Description);
        }

        internal static void ApplyNativeBuildingText(BuildingEntity building, bool active,
            string originalName, string originalDescription)
        {
            if (!IsNativeBuilding(building.id)) return;
            building.fullName = ResolveNativeText(active, building.id, originalName, Locale.currentLang?.buildings);
            if (!building.skipDescriptionSet)
                building.description = ResolveNativeText(active, building.id + "dsc", originalDescription,
                    Locale.currentLang?.buildings);
        }

        private static void ApplyNativeBuildings()
        {
            NativeBuildings.RemoveAll(snapshot => snapshot.Building == null);
            foreach (BuildingSnapshot snapshot in NativeBuildings)
                ApplyNativeBuildingText(snapshot.Building, LocaleIdentity.IsActive(), snapshot.Name, snapshot.Description);
        }

        private static void ClearNativeBuildings()
        {
            foreach (BuildingSnapshot snapshot in NativeBuildings)
                if (snapshot.Building != null)
                    ApplyNativeBuildingText(snapshot.Building, false, snapshot.Name, snapshot.Description);
            NativeBuildings.Clear();
        }
    }
}
