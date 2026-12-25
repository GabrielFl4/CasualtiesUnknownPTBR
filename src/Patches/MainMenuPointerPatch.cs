using System;
using System.Linq;
using CasualtiesUnknownPTBR.Welcome;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    // Bloqueio os cliques nos botões que ficam atrás das janelas do Aqua.
    [HarmonyPatch(typeof(AdaptiveButton), "overlayActive", MethodType.Getter)]
    internal static class MainMenuPointerPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void BlockCoveredButton(ref bool __result)
        {
            // Se o jogo ou outro mod já bloqueou o botão, o bloqueio continua valendo.
            __result |= MenuPointerShield.BlocksUnderlyingInput();
        }

        internal static void InstallOptionalTargets()
        {
            if (!Plugin.OptionalIntegrationsEnabled) return;
            // O botão do QoL lê o mouse por conta própria e ignora o bloqueio do AdaptiveButton.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    Type? type = assembly.GetType("QoL_Unknown.QoLMenuButton", false);
                    if (type == null) continue;
                    var getter = AccessTools.DeclaredPropertyGetter(type, "overlayActive");
                    if (getter == null || getter.IsStatic || getter.ReturnType != typeof(bool) ||
                        getter.GetParameters().Length != 0)
                    {
                        Plugin.Log?.LogWarning("[PTBR][UI] QoL menu pointer guard target is unavailable.");
                        continue;
                    }
                    var postfix = AccessTools.Method(typeof(MainMenuPointerPatch), nameof(BlockCoveredButton));
                    if (Harmony.GetPatchInfo(getter)?.Postfixes.Any(
                        patch => patch.owner == Plugin.PluginGuid && patch.PatchMethod == postfix) == true)
                    {
                        continue;
                    }
                    new Harmony(Plugin.PluginGuid).Patch(getter,
                        postfix: new HarmonyMethod(postfix) { priority = Priority.Last });
                }
                catch (Exception exception)
                {
                    Plugin.Log?.LogWarning("[PTBR][UI] Could not guard the QoL menu button: " + exception);
                }
            }
        }
    }
}
