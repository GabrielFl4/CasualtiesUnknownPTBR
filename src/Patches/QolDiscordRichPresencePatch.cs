using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Welcome;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Traduzo só Details e State depois que o QoL monta a presença do Discord. Os IDs das imagens e
    /// os horários continuam os mesmos.
    /// </summary>
    internal static class QolDiscordRichPresencePatch
    {
        private static readonly Dictionary<string, string> ExactStatusIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Cardiac arrest. No pulse detected."] = "discord.qol.state.cardiacArrest",
                ["RUNNING FROM AN ELDER THORNBACK!!"] = "discord.qol.state.elderThornback",
                ["Chipless. Status unknown."] = "discord.qol.state.chipless",
                [" .. Hollow .. "] = "discord.qol.state.hollow",
            };
        private static readonly Dictionary<string, string> DescriptorIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["brain|Minor"] = "discord.qol.value.brain.minor",
                ["brain|Moderate"] = "discord.qol.value.brain.moderate",
                ["brain|Severe"] = "discord.qol.value.brain.severe",
                ["sickness|a bit"] = "discord.qol.value.sickness.aBit",
                ["sickness|very"] = "discord.qol.value.sickness.very",
                ["sickness|extremely"] = "discord.qol.value.sickness.extremely",
                ["infection|mildly"] = "discord.qol.value.infection.mildly",
                ["infection|badly"] = "discord.qol.value.infection.badly",
                ["infection|severely"] = "discord.qol.value.infection.severely",
                ["mood|content"] = "discord.qol.value.mood.content",
                ["mood|happy"] = "discord.qol.value.mood.happy",
                ["mood|ecstatic"] = "discord.qol.value.mood.ecstatic",
                ["fullness| and satisfied."] = "discord.qol.value.fullness.satisfied",
                ["fullness| and well-fed."] = "discord.qol.value.fullness.wellFed",
                ["hunger|Feeling peckish"] = "discord.qol.value.hunger.peckish",
                ["hunger|Feeling hungry"] = "discord.qol.value.hunger.hungry",
                ["hunger|Near-starving"] = "discord.qol.value.hunger.nearStarving",
                ["thirst|Feeling a bit thirsty"] = "discord.qol.value.thirst.aBit",
                ["thirst|Feeling very thirsty"] = "discord.qol.value.thirst.very",
                ["thirst|Parched of water!"] = "discord.qol.value.thirst.parched",
            };

        private static FieldInfo? _managerInstance;
        private static MethodInfo? _updatePresence;
        private static FieldInfo? _inWorld;
        private static FieldInfo? _isTutorial;
        private static FieldInfo? _alive;
        private static FieldInfo? _depth;
        private static FieldInfo? _layerName;
        private static FieldInfo? _tutorialCourse;
        private static FieldInfo? _details;
        private static FieldInfo? _state;

        internal static void Configure(
            Type managerType,
            Type contextType,
            Type previewType,
            MethodInfo updatePresence)
        {
            _managerInstance = RequireField(managerType, "<Instance>k__BackingField");
            _updatePresence = updatePresence;
            _inWorld = RequireField(contextType, "InWorld");
            _isTutorial = RequireField(contextType, "IsTutorial");
            _alive = RequireField(contextType, "Alive");
            _depth = RequireField(contextType, "Depth");
            _layerName = RequireField(contextType, "LayerName");
            _tutorialCourse = RequireField(contextType, "TutorialCourse");
            _details = RequireField(previewType, "Details");
            _state = RequireField(previewType, "State");
        }

        internal static void ClearConfiguration()
        {
            _managerInstance = null;
            _updatePresence = null;
            _inWorld = null;
            _isTutorial = null;
            _alive = null;
            _depth = null;
            _layerName = null;
            _tutorialCourse = null;
            _details = null;
            _state = null;
        }

        /// <summary>Sem isso, o Discord pode levar mais cinco segundos pra mostrar o novo idioma.</summary>
        internal static void RefreshPresence()
        {
            try
            {
                object? instance = _managerInstance?.GetValue(null);
                if (instance != null)
                {
                    _updatePresence?.Invoke(instance, null);
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    $"[PTBR] Could not refresh QoL Discord presence after the locale changed. {exception.Message}");
            }
        }

        // No Render do QoL, __0 é o contexto e __result já traz a prévia pronta.
        private static void LocalizeRenderedPresence(object __0, object __result)
        {
            if (!WelcomeConfiguration.ShouldTranslateRichPresence() ||
                __0 == null || __result == null ||
                _details == null || _state == null)
            {
                return;
            }

            bool inWorld = Read<bool>(_inWorld, __0);
            bool tutorial = Read<bool>(_isTutorial, __0);
            bool alive = Read<bool>(_alive, __0);
            int depth = Read<int>(_depth, __0);
            string layer = Read<string>(_layerName, __0) ?? string.Empty;
            string tutorialCourse = Read<string>(_tutorialCourse, __0) ?? string.Empty;

            string details;
            string state;
            if (!inWorld)
            {
                details = ExternalLocalization.Get(
                    "discord.qol.details.mainMenu",
                    "In the Main Menu");
                state = ExternalLocalization.Get(
                    "discord.qol.state.preparing",
                    "Preparing to descend...");
            }
            else if (tutorial)
            {
                details = alive
                    ? ExternalLocalization.Get("discord.qol.details.tutorial", "Tutorial")
                    : ExternalLocalization.Get(
                        "discord.qol.details.deceasedTutorial",
                        "Deceased (Tutorial)");
                state = alive
                    ? LocalizeTutorial(tutorialCourse)
                    : ExternalLocalization.Get(
                        "discord.qol.state.diedTutorial",
                        "Died in tutorial");
            }
            else
            {
                details = alive
                    ? ExternalLocalization.Format(
                        "discord.qol.details.descending",
                        "Descending the {0} ({1}m)",
                        layer,
                        depth)
                    : ExternalLocalization.Format(
                        "discord.qol.details.deceasedLayer",
                        "Deceased ({0})",
                        layer);
                string renderedState = _state.GetValue(__result) as string ?? string.Empty;
                state = LocalizeStatus(renderedState);
            }

            _details.SetValue(__result, details);
            _state.SetValue(__result, state);
        }

        private static string LocalizeTutorial(string value)
        {
            var ids = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["In the sandbox"] = "discord.qol.tutorial.sandbox",
                ["Currently attempting the crafting course"] = "discord.qol.tutorial.crafting",
                ["Currently attempting the first aid course"] = "discord.qol.tutorial.firstAid",
                ["Currently attempting the basics course"] = "discord.qol.tutorial.basics",
                ["Being tranquilized.! "] = "discord.qol.tutorial.tranquilized",
                ["Being tranquilized.! ".Trim()] = "discord.qol.tutorial.tranquilized",
                ["In the tutorial"] = "discord.qol.tutorial.generic",
            };
            return ids.TryGetValue(value, out string id)
                ? ExternalLocalization.Get(id, value)
                : value;
        }

        private static string LocalizeStatus(string value)
        {
            if (ExactStatusIds.TryGetValue(value, out string exactId))
            {
                return ExternalLocalization.Get(exactId, value);
            }

            if (TryFormat(value, @"^Comatose! ([\d.,-]+)% brain health\.$",
                "discord.qol.state.comatose", "Comatose! {0}% brain health.", out string translated) ||
                TryFormat(value, @"^Fibrillation crisis! ([\d.,-]+)% severity\.$",
                "discord.qol.state.fibrillationCrisis", "Fibrillation crisis! {0}% severity.", out translated) ||
                TryFormat(value, @"^Fibrillation worsening\.\.\. \(([\d.,-]+)% severity\)\.$",
                "discord.qol.state.fibrillationWorsening", "Fibrillation worsening... ({0}% severity).", out translated) ||
                TryFormat(value, @"^Experiencing a stroke\. \(([\d.,-]+)% severity\)\.$",
                "discord.qol.state.stroke", "Experiencing a stroke. ({0}% severity).", out translated) ||
                TryFormat(value, @"^Cardiac Arrest!! ([\d.,-]+)% brain health\.$",
                "discord.qol.state.cardiacArrestBrain", "Cardiac Arrest!! {0}% brain health.", out translated) ||
                TryFormat(value, @"^Profound hypotension! ([\d.,-]+) mmHg\.$",
                "discord.qol.state.profoundHypotension", "Profound hypotension! {0} mmHg.", out translated) ||
                TryFormat(value, @"^Hypotensive! ([\d.,-]+) mmHg\.$",
                "discord.qol.state.hypotensive", "Hypotensive! {0} mmHg.", out translated) ||
                TryFormat(value, @"^Hypertensive crisis! ([\d.,-]+) mmHg\.$",
                "discord.qol.state.hypertensiveCrisis", "Hypertensive crisis! {0} mmHg.", out translated) ||
                TryFormat(value, @"^Severe hypertension! ([\d.,-]+) mmHg\.$",
                "discord.qol.state.severeHypertension", "Severe hypertension! {0} mmHg.", out translated) ||
                TryFormat(value, @"^Bleeding Out!! ([\d.,-]+)L/m bleed rate\.$",
                "discord.qol.state.bleedingOut", "Bleeding Out!! {0}L/m bleed rate.", out translated) ||
                TryFormat(value, @"^Drowning!! ([\d.,-]+)% oxygen remaining\.$",
                "discord.qol.state.drowning", "Drowning!! {0}% oxygen remaining.", out translated) ||
                TryFormat(value, @"^Lung failure! ([\d.,-]+) thorax health\.$",
                "discord.qol.state.lungFailure", "Lung failure! {0} thorax health.", out translated) ||
                TryFormat(value, @"^Hypovolemic! ([\d.,-]+)L blood amount\.$",
                "discord.qol.state.hypovolemic", "Hypovolemic! {0}L blood amount.", out translated) ||
                TryFormat(value, @"^In septic shock! ([\d.,-]+)% severity\.$",
                "discord.qol.state.septicShock", "In septic shock! {0}% severity.", out translated) ||
                TryFormat(value, @"^Irradiated! ([\d.,-]+)% severity\.$",
                "discord.qol.state.irradiated", "Irradiated! {0}% severity.", out translated) ||
                TryFormat(value, @"^Hypothermic! ([\d.,-]+)C body temp\.$",
                "discord.qol.state.hypothermic", "Hypothermic! {0}C body temp.", out translated) ||
                TryFormat(value, @"^Heatstroke! ([\d.,-]+)C body temp\.$",
                "discord.qol.state.heatstroke", "Heatstroke! {0}C body temp.", out translated) ||
                TryFormat(value, @"^Starving! ([\d.,-]+)% fullness\.$",
                "discord.qol.state.starving", "Starving! {0}% fullness.", out translated) ||
                TryFormat(value, @"^Dessicated! ([\d.,-]+)% thirst\.$",
                "discord.qol.state.desiccated", "Dessicated! {0}% thirst.", out translated) ||
                TryFormat(value, @"^In shock from ([\d.,-]+)% pain!$",
                "discord.qol.state.painShock", "In shock from {0}% pain!", out translated) ||
                TryFormat(value, @"^Treating ([\d.,-]+)L/m of bleeding\.\.\.$",
                "discord.qol.state.treatingBleeding", "Treating {0}L/m of bleeding...", out translated) ||
                TryFormat(value, @"^Taking a nap\.\.\. ([\d.,-]+)% energy\.\.$",
                "discord.qol.state.nap", "Taking a nap... {0}% energy..", out translated) ||
                TryFormat(value, @"^In ([\d.,-]+)% pain\. Ouch!$",
                "discord.qol.state.pain", "In {0}% pain. Ouch!", out translated) ||
                TryFormat(value, @"^([\d.,-]+)% exhausted\.\.\. phew\.\.$",
                "discord.qol.state.exhausted", "{0}% exhausted... phew..", out translated) ||
                TryFormat(value, @"^Feeling down\.\.\. \(([\d.,-]+) happiness\)$",
                "discord.qol.state.feelingDown", "Feeling down... ({0} happiness)", out translated) ||
                TryFormat(value, @"^Died at ([\d.,-]+)m$",
                "discord.qol.state.diedAtDepth", "Died at {0}m", out translated))
            {
                return translated;
            }

            Match match = Regex.Match(value, @"^Healing a (.+) fracture\.\.\.$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.healingFracture",
                    "Healing a {0} fracture...",
                    LocalizeLimb(match.Groups[1].Value));
            }
            match = Regex.Match(value, @"^Removing shrapnel from the (.+)\.\.\.$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.removingShrapnel",
                    "Removing shrapnel from the {0}...",
                    LocalizeLimb(match.Groups[1].Value));
            }
            match = Regex.Match(value, @"^Tending a (.+) dislocation\.\.\.$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.tendingDislocation",
                    "Tending a {0} dislocation...",
                    LocalizeLimb(match.Groups[1].Value));
            }
            match = Regex.Match(value, @"^(Minor|Moderate|Severe) brain damage! \(([\d.,-]+)% brain health\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.brainDamage",
                    "{0} brain damage! ({1}% brain health)",
                    TranslateDescriptor("brain", match.Groups[1].Value),
                    match.Groups[2].Value);
            }
            match = Regex.Match(value, @"^Feeling (a bit|very|extremely) sick\. \(([\d.,-]+)% sickness\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.sick",
                    "Feeling {0} sick. ({1}% sickness)",
                    TranslateDescriptor("sickness", match.Groups[1].Value),
                    match.Groups[2].Value);
            }
            match = Regex.Match(value, @"^(.+?) (mildly|badly|severely) infected! \(([\d.,-]+)% infection\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.infection",
                    "{0} {1} infected! ({2}% infection)",
                    TranslateSubject(match.Groups[1].Value),
                    TranslateDescriptor("infection", match.Groups[2].Value),
                    match.Groups[3].Value);
            }
            match = Regex.Match(value, @"^Feeling (content|happy|ecstatic)( and satisfied\.| and well-fed\.|\.) \(([\d.,-]+) happiness\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.happiness",
                    "Feeling {0}{1} ({2} happiness)",
                    TranslateDescriptor("mood", match.Groups[1].Value),
                    TranslateDescriptor("fullness", match.Groups[2].Value),
                    match.Groups[3].Value);
            }
            match = Regex.Match(value, @"^(Feeling peckish|Feeling hungry|Near-starving)\.\. \(([\d.,-]+) hunger\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.hunger",
                    "{0}.. ({1} hunger)",
                    TranslateDescriptor("hunger", match.Groups[1].Value),
                    match.Groups[2].Value);
            }
            match = Regex.Match(value, @"^(Feeling a bit thirsty|Feeling very thirsty|Parched of water!)\.\. \(([\d.,-]+) thirst\)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "discord.qol.state.thirst",
                    "{0}.. ({1} thirst)",
                    TranslateDescriptor("thirst", match.Groups[1].Value),
                    match.Groups[2].Value);
            }

            return value;
        }

        private static bool TryFormat(
            string value,
            string pattern,
            string id,
            string fallback,
            out string translated)
        {
            Match match = Regex.Match(value, pattern);
            if (!match.Success)
            {
                translated = string.Empty;
                return false;
            }

            var args = new object[match.Groups.Count - 1];
            for (int index = 1; index < match.Groups.Count; index++)
            {
                args[index - 1] = match.Groups[index].Value;
            }
            translated = ExternalLocalization.Format(id, fallback, args);
            return true;
        }

        private static string LocalizeLimb(string english)
        {
            var keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["head"] = "HeadShort",
                ["thorax"] = "UpTorsoShort",
                ["abdomen"] = "DownTorsoShort",
                ["upper right arm"] = "UpArmFShort",
                ["right forearm"] = "DownArmFShort",
                ["right hand"] = "HandFShort",
                ["upper left arm"] = "UpArmBShort",
                ["left forearm"] = "DownArmBShort",
                ["left hand"] = "HandBShort",
                ["right thigh"] = "ThighFShort",
                ["right shins"] = "CrusFShort",
                ["right foot"] = "FootFShort",
                ["left thigh"] = "ThighBShort",
                ["left shins"] = "CrusBShort",
                ["left foot"] = "FootBShort",
            };
            return keys.TryGetValue(english, out string key)
                ? Locale.GetOther(key)
                : english;
        }

        private static string TranslateSubject(string value)
        {
            if (string.Equals(value, "A limb is", StringComparison.Ordinal))
            {
                return ExternalLocalization.Get("discord.qol.value.oneLimb", value);
            }

            Match count = Regex.Match(value, @"^([\d.,-]+) limbs are$");
            return count.Success
                ? ExternalLocalization.Format(
                    "discord.qol.value.multipleLimbs",
                    "{0} limbs are",
                    count.Groups[1].Value)
                : value;
        }

        private static string TranslateDescriptor(string family, string value)
        {
            if (family == "fullness" && value == ".")
            {
                return value;
            }

            return DescriptorIds.TryGetValue(family + "|" + value, out string id)
                ? ExternalLocalization.Get(id, value)
                : value;
        }

        private static T Read<T>(FieldInfo? field, object instance)
        {
            object? value = field?.GetValue(instance);
            return value is T typed ? typed : default!;
        }

        private static FieldInfo RequireField(Type type, string name)
        {
            return type.GetField(
                name,
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ??
                throw new MissingFieldException(type.FullName, name);
        }
    }
}
