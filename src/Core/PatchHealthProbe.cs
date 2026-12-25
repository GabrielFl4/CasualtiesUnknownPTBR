using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Só considero o patch ativo se o GetPatchInfo listar o ID do Aqua naquele método.</summary>
    internal static class PatchHealthProbe
    {
        public static PatchHealthEntry LocaleLoad(string harmonyId)
        {
            return Inspect(
                "LocaleLoadPatch",
                AccessTools.Method(typeof(Locale), nameof(Locale.LoadLanguage), Type.EmptyTypes),
                harmonyId);
        }

        public static PatchHealthEntry TalkerGrammar(string harmonyId)
        {
            return Inspect(
                "TalkerLimbGrammarPatch",
                AccessTools.Method(
                    typeof(Talker),
                    nameof(Talker.Talk),
                    new[] { typeof(List<string>), typeof(Limb), typeof(bool), typeof(bool) }),
                harmonyId);
        }

        public static PatchHealthEntry LocaleOrdering(string harmonyId)
        {
            return Inspect(
                "LocaleOrderingPatch",
                AccessTools.Method(typeof(Locale), nameof(Locale.GetAllLanguages), Type.EmptyTypes),
                harmonyId);
        }

        public static PatchHealthEntry EndingReport(string harmonyId)
        {
            return Inspect(
                "EndingReportFontPatch",
                AccessTools.Method(typeof(PlayerCamera), nameof(PlayerCamera.EndSequence), new[] { typeof(int) }),
                harmonyId);
        }

        public static PatchHealthEntry Discord(string harmonyId)
        {
            return Inspect(
                "DiscordRichPresencePatch",
                AccessTools.Method(typeof(RPCManager), nameof(RPCManager.GetCurrentRichPresence), Type.EmptyTypes),
                harmonyId);
        }

        /// <summary>
        /// Um método pode receber vários patches. Aqui conto os métodos que têm pelo menos um deles.
        /// </summary>
        public static IReadOnlyList<PatchHealthEntry> BaseGameExternal(string harmonyId)
        {
            return new[]
            {
                Inspect("MainMenu", AccessTools.Method(typeof(PreRunScript), "Start"), harmonyId),
                Inspect("HUD", AccessTools.Method(typeof(PlayerCamera), "Start"), harmonyId),
                Inspect("Pause", AccessTools.Method(typeof(PauseHandler), "Start"), harmonyId),
                Inspect("ItemCustomizer", AccessTools.Method(typeof(PlayerCamera), nameof(PlayerCamera.OpenItemCustomizer)), harmonyId),
                Inspect("WoundView", AccessTools.Method(typeof(WoundView), "Awake"), harmonyId),
                Inspect(
                    "Console",
                    AccessTools.Method(typeof(ConsoleScript), nameof(ConsoleScript.RegisterAllCommands)),
                    harmonyId),
                Inspect(
                    "Terminal",
                    AccessTools.Method(typeof(TerminalScript), nameof(TerminalScript.OnUse)),
                    harmonyId),
                Inspect(
                    "Save",
                    AccessTools.Method(typeof(SaveSystem), nameof(SaveSystem.TryLoadGame)),
                    harmonyId),
            };
        }

        public static PatchHealthEntry Inspect(string name, MethodBase? target, string harmonyId)
        {
            if (target == null)
            {
                return new PatchHealthEntry(name, "<unresolved target>", false, string.Empty);
            }

            HarmonyLib.Patches? info = Harmony.GetPatchInfo(target);
            string owners = info == null ? string.Empty : string.Join(", ", info.Owners);
            bool active = info != null && info.Owners.Contains(harmonyId);
            return new PatchHealthEntry(name, Describe(target), active, owners);
        }

        /// <summary>
        /// Cada módulo tem um ID completo. Conferir só o prefixo
        /// também aceitaria o patch de um módulo vizinho.
        /// </summary>
        public static PatchHealthEntry InspectOptionalModule(
            string name,
            MethodBase? target,
            string moduleOwner)
        {
            return Inspect(name, target, moduleOwner);
        }

        private static string Describe(MethodBase target)
        {
            string arguments = string.Join(", ", target.GetParameters().Select(item => item.ParameterType.Name));
            return $"{target.DeclaringType?.FullName}.{target.Name}({arguments})";
        }
    }

    /// <summary>
    /// Guardo o método e os IDs que o Harmony encontrou pra mostrar no log quem aplicou o patch.
    /// </summary>
    internal readonly struct PatchHealthEntry
    {
        public PatchHealthEntry(string name, string target, bool active, string owners)
        {
            Name = name;
            Target = target;
            Active = active;
            Owners = owners;
        }

        public string Name { get; }

        public string Target { get; }

        public bool Active { get; }

        public string Owners { get; }
    }
}
