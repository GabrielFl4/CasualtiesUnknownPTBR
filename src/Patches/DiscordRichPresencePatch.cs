using System;
using System.Collections.Generic;
using System.Reflection;
using CasualtiesUnknownPTBR.Audit;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Welcome;
using DiscordRPC;
using HarmonyLib;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Quando o RPCManager termina, traduzo só Details e State.
    /// O Discord ainda precisa dos IDs originais.
    /// </summary>
    [HarmonyPatch(typeof(RPCManager), nameof(RPCManager.GetCurrentRichPresence))]
    internal static class DiscordRichPresencePatch
    {
        private static readonly FieldInfo? RefreshTimer =
            AccessTools.Field(typeof(RPCManager), "timer");

        private static readonly IReadOnlyDictionary<string, string> StatusIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["In cardiac arrest"] = "discord.status.cardiacArrest",
                ["On death's door"] = "discord.status.deathsDoor",
                ["Dying"] = "discord.status.dying",
                ["Ecstatic"] = "discord.mood.ecstatic",
                ["Overjoyed"] = "discord.mood.overjoyed",
                ["Happy"] = "discord.mood.happy",
                ["Excited"] = "discord.mood.excited",
                ["Satisfied"] = "discord.mood.satisfied",
                ["Steady"] = "discord.mood.steady",
                ["Uneasy"] = "discord.mood.uneasy",
                ["Scared"] = "discord.mood.scared",
                ["Depressed"] = "discord.mood.depressed",
                ["Miserable"] = "discord.mood.miserable",
                ["Suicidal"] = "discord.mood.suicidal",
            };

        [HarmonyPostfix]
        private static void LocalizePresence(ref RichPresence __result)
        {
            if (__result == null)
            {
                return;
            }

            string beforeDetails = __result.Details ?? string.Empty;
            string beforeState = __result.State ?? string.Empty;
            if (WelcomeConfiguration.ShouldTranslateRichPresence())
            {
                __result.Details = LocalizeDetails(beforeDetails);
                __result.State = LocalizeState(beforeState);
            }

            DiscordPresenceDiagnostics.LogRpcManager(
                beforeDetails,
                beforeState,
                __result.Details ?? string.Empty,
                __result.State ?? string.Empty);
        }

        internal static void RefreshPresence()
        {
            try
            {
                foreach (RPCManager manager in Resources.FindObjectsOfTypeAll<RPCManager>())
                {
                    if (manager != null)
                    {
                        RefreshTimer?.SetValue(manager, -1f);
                    }
                }
                if (Plugin.OptionalIntegrationsEnabled) QolDiscordRichPresencePatch.RefreshPresence();
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Could not request a Discord presence refresh. " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static string LocalizeDetails(string details)
        {
            if (string.Equals(details, "Preparing for an expedition", StringComparison.Ordinal))
            {
                return ExternalLocalization.Get("discord.details.preparing", details);
            }
            if (string.Equals(details, "In the labs", StringComparison.Ordinal))
            {
                return ExternalLocalization.Get("discord.details.labs", details);
            }
            if (string.Equals(details, "Deceased", StringComparison.Ordinal))
            {
                return ExternalLocalization.Get("discord.details.deceased", details);
            }
            if (details == "At the deciding moment")
                return ExternalLocalization.Get("discord.details.decidingMoment", details);
            foreach (var phase in new[] { (Prefix: "Exploring layer ", Id: "discord.details.exploringLayer"),
                                         (Prefix: "Ascending layer ", Id: "discord.details.ascendingLayer") })
                if (details != null && details.StartsWith(phase.Prefix, StringComparison.Ordinal))
                    return ExternalLocalization.Format(phase.Id, phase.Prefix + "{0}", details.Substring(phase.Prefix.Length));

            const string layerPrefix = "Descending layer ";
            if (details != null && details.StartsWith(layerPrefix, StringComparison.Ordinal))
            {
                return ExternalLocalization.Format(
                    "discord.details.descendingLayer",
                    "Descending layer {0}",
                    details.Substring(layerPrefix.Length));
            }

            return details ?? string.Empty;
        }

        private static string LocalizeState(string state)
        {
            if (string.IsNullOrEmpty(state))
            {
                return state ?? string.Empty;
            }

            foreach (KeyValuePair<string, string> status in StatusIds)
            {
                if (string.Equals(state, status.Key, StringComparison.Ordinal))
                {
                    return ExternalLocalization.Get(status.Value, state);
                }

                string prefix = status.Key + " (";
                if (state.StartsWith(prefix, StringComparison.Ordinal) && state.EndsWith(")", StringComparison.Ordinal))
                {
                    string suffix = state.Substring(prefix.Length, state.Length - prefix.Length - 1);
                    string translatedStatus = ExternalLocalization.Get(status.Value, status.Key);
                    if (suffix.EndsWith(" mood", StringComparison.Ordinal))
                    {
                        string mood = suffix.Substring(0, suffix.Length - " mood".Length);
                        return ExternalLocalization.Format(
                            "discord.state.withMood",
                            "{0} ({1} mood)",
                            translatedStatus,
                            mood);
                    }

                    return ExternalLocalization.Format(
                        "discord.state.withDepth",
                        "{0} ({1})",
                        translatedStatus,
                        suffix);
                }
            }

            return state;
        }
    }
}
