using System;
using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Ao registrar o comando, traduzo a ajuda e os nomes dos argumentos. O nome do comando fica como veio.
    /// </summary>
    [HarmonyPatch]
    internal static class ConsoleLocalizationPatch
    {
        private static readonly Dictionary<Command, CommandMetadata> OriginalMetadata =
            new Dictionary<Command, CommandMetadata>();
        private static string? _originalInputPlaceholder;

        internal static (string Description, (string, string)[] Arguments)? OriginalFor(Command command)
            => OriginalMetadata.TryGetValue(command, out CommandMetadata value)
                ? (value.Description, value.Arguments) : ((string, (string, string)[])?)null;

        [HarmonyPatch(typeof(ConsoleScript), "Start")]
        [HarmonyPostfix]
        private static void LocalizeInputPlaceholder(ConsoleScript __instance)
        {
            ApplyInputPlaceholder(__instance);
        }

        internal static void RefreshForCurrentLocale()
        {
            ApplyInputPlaceholder(ConsoleScript.instance);
            ApplyCommandMetadata();
        }

        private static void ApplyInputPlaceholder(ConsoleScript? instance)
        {
            if (instance?.input == null)
            {
                return;
            }

            TMP_Text? placeholder = instance.input.placeholder as TMP_Text;
            if (placeholder != null)
            {
                _originalInputPlaceholder ??= placeholder.text;
                placeholder.text = ExternalLocalization.Get(
                    "console.input.placeholder",
                    _originalInputPlaceholder);
            }
        }

        [HarmonyPatch(typeof(ConsoleScript), nameof(ConsoleScript.RegisterAllCommands))]
        [HarmonyPostfix]
        private static void LocalizeCommandMetadata()
        {
            ApplyCommandMetadata();
        }

        private static void ApplyCommandMetadata()
        {
            if (ConsoleScript.Commands == null)
            {
                return;
            }

            foreach (Command command in ConsoleScript.Commands)
            {
                if (command == null || string.IsNullOrWhiteSpace(command.name))
                {
                    continue;
                }

                if (Plugin.OptionalIntegrationsEnabled && KrokMpPresentationPatch.OwnsCommand(command)) continue;

                if (!OriginalMetadata.TryGetValue(command, out CommandMetadata original))
                {
                    original = CommandMetadata.Capture(command);
                    OriginalMetadata.Add(command, original);
                }

                string root = "console.command." + command.name.ToLowerInvariant();
                command.description = ExternalLocalization.Get(
                    root + ".description",
                    original.Description);

                if (command.argDescription == null ||
                    command.argDescription.Length != original.Arguments.Length)
                {
                    continue;
                }

                for (int index = 0; index < command.argDescription.Length; index++)
                {
                    (string label, string description) = original.Arguments[index];
                    command.argDescription[index] = (
                        Plugin.OptionalIntegrationsEnabled && KrokMpPresentationPatch.PreserveConsoleArgumentLabels ? label :
                            ExternalLocalization.Get(root + $".argument.{index}.label", label),
                        ExternalLocalization.Get(root + $".argument.{index}.description", description));
                }
            }
        }

        // Guardo a descrição e os argumentos originais pra
        // restaurar a ajuda quando o jogador sair do Aqua.
        private sealed class CommandMetadata
        {
            private CommandMetadata(
                string description,
                (string Label, string Description)[] arguments)
            {
                Description = description;
                Arguments = arguments;
            }

            public string Description { get; }

            public (string Label, string Description)[] Arguments { get; }

            public static CommandMetadata Capture(Command command)
            {
                if (command.argDescription == null)
                {
                    return new CommandMetadata(command.description ?? string.Empty, Array.Empty<(string, string)>());
                }

                var arguments = new (string Label, string Description)[command.argDescription.Length];
                for (int index = 0; index < arguments.Length; index++)
                {
                    arguments[index] = command.argDescription[index];
                }
                return new CommandMetadata(command.description ?? string.Empty, arguments);
            }
        }

        [HarmonyPatch(typeof(ConsoleScript), "TryExecuteCommand")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeExecutionErrors(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["<color=orange>Invalid command \""] = "console.error.invalidCommandPrefix",
                    ["<color=orange>Command \""] = "console.error.commandFailedPrefix",
                    ["\" failed: "] = "console.error.commandFailedReason",
                });
        }

        [HarmonyPatch(typeof(ConsoleScript), nameof(ConsoleScript.HandleDescriptionText))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeAutocompleteErrors(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["<color=orange>Invalid command \""] = "console.error.invalidCommandPrefix",
                });
        }

        [HarmonyPatch(typeof(ConsoleScript), "CheckArgumentCount")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeArgumentError(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["Expected at least {0} argument{1}, but got {2}."] = "console.error.argumentCount",
                });
        }

        [HarmonyPatch(typeof(ConsoleScript), "CheckForWorld")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeMissingWorld(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["No world is loaded. Try starting a game?"] = "console.error.noWorld",
                });
        }
    }
}
