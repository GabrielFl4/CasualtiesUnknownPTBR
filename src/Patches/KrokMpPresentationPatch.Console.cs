using System;
using System.Collections.Generic;
using System.Linq;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    // Keeps KrokMP's console help and log lines readable after a language switch.
    internal static partial class KrokMpPresentationPatch
    {
        private static void BeforeCommandRegistration()
        {
            // KrokMP checks whether Item1 starts with "player" or "position" when parsing a command.
            ConsoleLocalizationPatch.RefreshForCurrentLocale();
        }
        private static void CaptureCommand(Command __result)
        {
            if (__result == null || !Modules.ContainsKey("ConsoleMetadata")) return;
            RememberCommand(__result);
            ApplyCommands(LocaleIdentity.IsActive());
        }
        private static void RememberCommand(Command command)
        {
            if (Commands.ContainsKey(command)) return;
            var arguments = command.argDescription?.ToArray() ?? Array.Empty<(string, string)>();
            var core = ConsoleLocalizationPatch.OriginalFor(command);
            if (core.HasValue)
                for (int i = 0; i < Math.Min(arguments.Length, core.Value.Arguments.Length); i++)
                    arguments[i] = core.Value.Arguments[i];
            Commands.Add(command, (core?.Description ?? command.description, arguments));
        }
        private static void AfterCommandRegistration()
        {
            if (!Modules.ContainsKey("ConsoleMetadata") || ConsoleScript.Commands == null) return;
            var declared = new HashSet<string>(KrokMpLocalizationData.Texts.Where(item => item.Scope == "metadata")
                .Select(item => item.Id.Substring("mods.KrokMP.console.command.".Length).Replace(".description", "")), StringComparer.Ordinal);
            declared.UnionWith(new[] { "tp", "kill", "setbodyfield", "setlimbfield", "heal", "addliquid", "addxp", "resetskills" });
            foreach (Command command in ConsoleScript.Commands)
            {
                if (!declared.Contains(command.name)) continue;
                // KrokMP can replace the arguments without replacing the command.
                if (Commands.TryGetValue(command, out var saved) && command.argDescription != null && saved.Args.Length != command.argDescription.Length)
                    Commands.Remove(command);
                RememberCommand(command);
            }
            ApplyCommands(LocaleIdentity.IsActive());
        }
        private static void ApplyCommands(bool active)
        {
            foreach (var entry in Commands)
            {
                Command command = entry.Key;
                var snapshot = entry.Value;
                string id = "mods.KrokMP.console.command." + command.name + ".description";
                var text = KrokMpLocalizationData.Texts.FirstOrDefault(item => item.Id == id);
                if (text != null && snapshot.Description == text.English)
                    command.description = active ? ExternalLocalization.Get(id, snapshot.Description) : snapshot.Description;
                if (command.argDescription == null || command.argDescription.Length != snapshot.Args.Length) continue;
                for (int i = 0; i < snapshot.Args.Length; i++)
                {
                    var argument = snapshot.Args[i];
                    var core = ConsoleLocalizationPatch.OriginalFor(command);
                    string description = core.HasValue && i < core.Value.Arguments.Length && active
                        ? ExternalLocalization.Get("console.command." + command.name.ToLowerInvariant() + ".argument." + i + ".description", argument.Item2)
                        : KrokMpText.Project("argument", argument.Item2, active);
                    command.argDescription[i] = (argument.Item1, description);
                }
            }
        }
        private static void ConsoleLog(ConsoleScript console, string original, string source)
        {
            // KrokMP can forward this line to remote admins. Let it read the original before
            // translating the local copy.
            var expression = KrokMpText.Capture(original, "console");
            string tagged = KrokMpText.Tag(original, active =>
                KrokMpText.Project("consoleError", expression.Render(active), active));
            Modules["ConsoleDisplay"].Methods["log"].Invoke(console, new object[] { tagged });
        }
        private static void BeforeConsoleLog(string __0, out (string Original, KrokMpText.Expression? Expression) __state)
            => __state = (__0, KrokMpText.HasExpression(__0) ? KrokMpText.Capture(__0, "") : null);
        private static void AfterConsoleLog(ConsoleScript __instance, (string Original, KrokMpText.Expression? Expression) __state)
        {
            if (!Modules.TryGetValue("ConsoleDisplay", out Module state) || __state.Expression == null) return;
            var logs = (List<string>)state.Fields["logs"].GetValue(__instance);
            if (logs.Count == 0) return;
            string last = logs[logs.Count - 1];
            if (!last.EndsWith(__state.Original, StringComparison.Ordinal)) return;
            string prefix = last.Substring(0, last.Length - __state.Original.Length);
            var expression = __state.Expression;
            ConsoleLines.Remove(last); ConsoleLines.Add(last, new KrokMpText.Expression(active => prefix + expression.Render(active)));
            if (!Consoles.Any(weak => ReferenceEquals(weak.Target, __instance))) Consoles.Add(new WeakReference(__instance));
            RenderConsole(__instance, LocaleIdentity.IsActive());
        }
        private static void RefreshConsoleScreen(ConsoleScript __instance) => RenderConsole(__instance, LocaleIdentity.IsActive());
        private static void RenderConsole(ConsoleScript console, bool active)
        {
            if (!Modules.TryGetValue("ConsoleDisplay", out Module state) || console == null || console.logText == null) return;
            var logs = (List<string>)state.Fields["logs"].GetValue(console);
            if (!logs.Any(line => ConsoleLines.TryGetValue(line, out _))) return;
            console.logText.text = string.Join("\n", logs.Select(line => ConsoleLines.TryGetValue(line, out var expression) ? expression.Render(active) : line));
        }
    }
}
