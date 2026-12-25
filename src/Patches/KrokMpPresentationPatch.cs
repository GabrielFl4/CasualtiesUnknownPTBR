using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using CasualtiesUnknownPTBR.Core;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    // Keeps the original KrokMP messages around so changing languages can update an open menu or chat.
    internal static partial class KrokMpPresentationPatch
    {
        // Keeps the controls and reflected members for one
        // module together so it can be removed on its own.
        private sealed class Module
        {
            internal readonly ProducerUiBindings Ui = new ProducerUiBindings();
            internal readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
            internal readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();
        }
        private static readonly Dictionary<string, Module> Modules = new Dictionary<string, Module>();
        private static readonly ConditionalWeakTable<object, KrokMpText.Expression> ChatMessages = new ConditionalWeakTable<object, KrokMpText.Expression>();
        private static readonly List<WeakReference> ChatContainers = new List<WeakReference>();
        private static readonly ConditionalWeakTable<object, Dictionary<string, KrokMpText.Expression>> PromptFields = new ConditionalWeakTable<object, Dictionary<string, KrokMpText.Expression>>();
        private static readonly Dictionary<Command, (string Description, (string, string)[] Args)> Commands =
            new Dictionary<Command, (string, (string, string)[])>();
        private static readonly ConditionalWeakTable<string, KrokMpText.Expression> ConsoleLines = new ConditionalWeakTable<string, KrokMpText.Expression>();
        private static readonly List<WeakReference> Consoles = new List<WeakReference>();
        private static readonly Dictionary<object, Dictionary<string, string?>> ControlOriginals = new Dictionary<object, Dictionary<string, string?>>();
        private static string? _windowOriginal;
        private static string? _bugTemplateOriginal;
        internal static bool PreserveConsoleArgumentLabels => Modules.ContainsKey("ConsoleMetadata");
        internal static bool HasModules => Modules.Count != 0;
        internal static bool OwnsCommand(Command command) => PreserveConsoleArgumentLabels && Commands.ContainsKey(command) &&
            KrokMpLocalizationData.Texts.Any(item => item.Id == "mods.KrokMP.console.command." + command.name + ".description");

        internal static void ProbeModule(string module, CompatibilityProbe probe)
        {
            void Field(string typeName, string name, Type? expected = null)
            {
                FieldInfo? field = probe.Type(typeName)?.GetField(name, All);
                probe.Require(field != null, typeName + "." + name);
                if (expected != null) probe.Require(field?.FieldType == expected, typeName + "." + name + " field type");
            }
            if (module == "LocalizationApi")
                Field("KrokoshaCasualtiesMP.Lang", "EN", typeof(Dictionary<string, string>));
            if (module == "MenuUi")
            {
                Field("KrokoshaCasualtiesMP.KrokoshaMainmenuBackground", "MP_LINK_BUTTON", typeof(GameObject));
                Field("KrokoshaCasualtiesMP.KrokoshaMainmenuBackground", "mpmenu_button", typeof(GameObject));
                probe.Require(probe.Type("KrokoshaCasualtiesMP.UIMainMenu")?.GetMethod("IsOpen", All, null, Type.EmptyTypes, null)?.ReturnType == typeof(bool), "UIMainMenu.IsOpen()");
                Field("KrokoshaCasualtiesMP_DISABLED_STATE.KrokoshaCasualtiesMP_DISABLED_BUTTON_HANDLER", "MP_LINK_BUTTON", typeof(GameObject));
                Field("KrokoshaCasualtiesMP_DISABLED_STATE.KrokoshaCasualtiesMP_DISABLED_BUTTON_HANDLER", "ON_CLICK_WILL_ENABLE_THE_MOD", typeof(bool));
            }
            if (module == "ConnectionUi") Field("KrokoshaCasualtiesMP.KrokoshaScavMultiplayer", "multiplayer_status_message", typeof(string));
            if (module == "ChatUi")
            {
                Field("KrokoshaCasualtiesMP.Chat", "CHAT_LOG");
                foreach (string name in new[] { "msg", "tag", "name" }) Field("KrokoshaCasualtiesMP.Chat+ChatMsgContainer", name, typeof(string));
                Type? container = probe.Type("KrokoshaCasualtiesMP.Chat+ChatMsgContainer");
                probe.Require(container?.GetMethod("Compile", All, null, Type.EmptyTypes, null) != null, "ChatMsgContainer.Compile()");
                Type? queue = probe.Type("KrokoshaCasualtiesMP.Chat")?.GetField("CHAT_LOG", All)?.FieldType;
                probe.Require(queue?.GetMethod("JustGiveTheQueue", All, null, Type.EmptyTypes, null) != null, "CHAT_LOG.JustGiveTheQueue()");
            }
            if (module == "PromptsUi")
            {
                foreach (string name in new[] { "name", "text" }) Field("KrokoshaCasualtiesMP.UIChoicePrompt+Prompt", name, typeof(string));
                Field("KrokoshaCasualtiesMP.UIChoicePrompt+Prompt", "choices");
                Field("KrokoshaCasualtiesMP.UIChoicePrompt+Prompt+PromptChoice", "text", typeof(string));
            }
            if (module == "ConsoleDisplay")
            {
                probe.Require(typeof(ConsoleScript).GetField("logs", All)?.FieldType == typeof(List<string>), "ConsoleScript.logs original history");
                probe.Require(typeof(ConsoleScript).GetField("logText", All)?.FieldType == typeof(TextMeshProUGUI), "ConsoleScript.logText presentation");
            }
            if (module == "RulesUi")
            {
                Type? rules = probe.Type("KrokoshaCasualtiesMP.KrokoshaMultiplayerGameRules");
                foreach (var text in KrokMpLocalizationData.Texts.Where(item => item.Scope == "rules"))
                    probe.Require(rules?.GetField(text.English, All) != null, "KrokoshaMultiplayerGameRules." + text.English);
            }
            if (module == "OtherUi")
            {
                Field("KrokoshaCasualtiesMP.BugReporter", "user_bugreport_message", typeof(string));
                Field("KrokoshaCasualtiesMP.win32windowtitlechanger", "hwnd", typeof(IntPtr));
                Field("KrokoshaCasualtiesMP.win32windowtitlechanger", "changed_the_title", typeof(bool));
            }
        }
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        internal static void ConfigureModule(string module, Assembly assembly)
        {
            if (Modules.ContainsKey(module)) return;
            var state = new Module();
            void F(string key, string type, string name) => state.Fields[key] = assembly.GetType(type, true)!.GetField(name, All)!;
            void M(string key, string type, string name, Type[] args) => state.Methods[key] = assembly.GetType(type, true)!.GetMethod(name, All, null, args, null)!;
            if (module == "LocalizationApi") F("EN", "KrokoshaCasualtiesMP.Lang", "EN");
            if (module == "MenuUi")
            {
                F("menuLink", "KrokoshaCasualtiesMP.KrokoshaMainmenuBackground", "MP_LINK_BUTTON");
                F("menuButton", "KrokoshaCasualtiesMP.KrokoshaMainmenuBackground", "mpmenu_button");
                M("isOpen", "KrokoshaCasualtiesMP.UIMainMenu", "IsOpen", Type.EmptyTypes);
                F("disabledLink", "KrokoshaCasualtiesMP_DISABLED_STATE.KrokoshaCasualtiesMP_DISABLED_BUTTON_HANDLER", "MP_LINK_BUTTON");
                F("willEnable", "KrokoshaCasualtiesMP_DISABLED_STATE.KrokoshaCasualtiesMP_DISABLED_BUTTON_HANDLER", "ON_CLICK_WILL_ENABLE_THE_MOD");
            }
            if (module == "ChatUi")
            {
                F("queue", "KrokoshaCasualtiesMP.Chat", "CHAT_LOG");
                F("msg", "KrokoshaCasualtiesMP.Chat+ChatMsgContainer", "msg");
                M("compile", "KrokoshaCasualtiesMP.Chat+ChatMsgContainer", "Compile", Type.EmptyTypes);
                M("log", "KrokoshaCasualtiesMP.Chat", "LogMessage", new[] { typeof(string), typeof(string), typeof(bool).MakeByRefType() });
                state.Methods["queueItems"] = state.Fields["queue"].FieldType.GetMethod("JustGiveTheQueue", All)!;
            }
            if (module == "PromptsUi")
            {
                foreach (string name in new[] { "name", "text", "choices" }) F(name, "KrokoshaCasualtiesMP.UIChoicePrompt+Prompt", name);
                F("choiceText", "KrokoshaCasualtiesMP.UIChoicePrompt+Prompt+PromptChoice", "text");
                M("show", "KrokoshaCasualtiesMP.UIChoicePrompt", "ShowPrompt", new[] { assembly.GetType("KrokoshaCasualtiesMP.UIChoicePrompt+Prompt", true)! });
            }
            if (module == "ConsoleDisplay")
            {
                state.Fields["logs"] = typeof(ConsoleScript).GetField("logs", All)!;
                state.Methods["log"] = typeof(ConsoleScript).GetMethod("LogToConsole", All)!;
            }
            if (module == "OtherUi")
            {
                M("title", "KrokoshaCasualtiesMP.win32windowtitlechanger", "SetTitle", new[] { typeof(string) });
                F("windowHandle", "KrokoshaCasualtiesMP.win32windowtitlechanger", "hwnd");
                F("windowChanged", "KrokoshaCasualtiesMP.win32windowtitlechanger", "changed_the_title");
                F("bugTemplate", "KrokoshaCasualtiesMP.BugReporter", "user_bugreport_message");
                string original = (string)state.Fields["bugTemplate"].GetValue(null);
                var template = KrokMpLocalizationData.Texts.Single(item => item.Scope == "bugTemplate");
                _bugTemplateOriginal = original == template.English ? original : null;
            }
            Modules.Add(module, state);
        }
        internal static void ActivateModule(string module)
        {
            if (module == "LocalizationApi") RefreshControls();
            if (module == "MenuUi") SeedMainMenu();
            if (module == "ConsoleMetadata") AfterCommandRegistration();
            if (module == "OtherUi") SeedWindowTitle();
        }
        internal static void ClearModule(string module)
        {
            if (!Modules.TryGetValue(module, out Module state)) return;
            state.Ui.Clear();
            if (module == "LocalizationApi") RestoreControls();
            if (module == "ConsoleMetadata") { ApplyCommands(false); Commands.Clear(); }
            if (module == "ConsoleDisplay") foreach (WeakReference weak in Consoles)
                if (weak.Target is ConsoleScript console && console != null) RenderConsole(console, false);
            if (module == "OtherUi" && _windowOriginal != null)
            {
                string original = _windowOriginal; _windowOriginal = null;
                // The patch is already gone, so this call restores the original title.
                state.Methods["title"].Invoke(null, new object[] { original });
            }
            Modules.Remove(module);
        }
        internal static void RefreshForCurrentLocale()
        {
            bool active = LocaleIdentity.IsActive();
            RefreshControls();
            foreach (Module module in Modules.Values) module.Ui.Refresh(active);
            ApplyCommands(active);
            if (Modules.TryGetValue("ChatUi", out Module chat))
            {
                ChatContainers.RemoveAll(weak => !weak.IsAlive);
                foreach (WeakReference weak in ChatContainers) if (weak.Target is object container)
                    chat.Methods["compile"].Invoke(container, null);
            }
            if (Modules.ContainsKey("ConsoleDisplay"))
            {
                Consoles.RemoveAll(weak => !(weak.Target is ConsoleScript console) || console == null);
                foreach (WeakReference weak in Consoles) RenderConsole((ConsoleScript)weak.Target, active);
            }
            if (_windowOriginal != null && Modules.TryGetValue("OtherUi", out Module other))
                other.Methods["title"].Invoke(null, new object[] { _windowOriginal });
        }
        private static void RefreshControls()
        {
            if (!Modules.TryGetValue("LocalizationApi", out Module state) || Locale.currentLang?.other == null) return;
            var other = Locale.currentLang.other;
            if (!ControlOriginals.TryGetValue(other, out var originals))
            {
                ControlOriginals.Clear(); originals = new Dictionary<string, string?>(); ControlOriginals[other] = originals;
                foreach (string key in ((Dictionary<string, string>)state.Fields["EN"].GetValue(null)).Keys.Where(key => key.StartsWith("gameset", StringComparison.Ordinal)))
                    originals[key] = other.TryGetValue(key, out string value) ? value : null;
            }
            foreach (var item in originals)
            {
                if (LocaleIdentity.IsActive()) other[item.Key] = KrokMpLocalizationPatch.Current(item.Key);
                else if (item.Value == null) other.Remove(item.Key);
                else other[item.Key] = item.Value;
            }
        }
        private static void RestoreControls()
        {
            foreach (var saved in ControlOriginals)
                if (saved.Key is Dictionary<string, string> other)
                    foreach (var item in saved.Value)
                        if (item.Value == null) other.Remove(item.Key); else other[item.Key] = item.Value;
            ControlOriginals.Clear();
        }
        private static string Source(MethodBase method) => method.DeclaringType!.FullName + "::" + method.Name;
        private static Module? ForProducer(string producer) => KrokMpLocalizationData.Targets
            .Where(target => target.TypeName + "::" + target.MethodName == producer)
            .Select(target => Modules.TryGetValue(target.ModuleId, out Module state) ? state : null).FirstOrDefault(state => state != null);
        private static string Scope(string source) =>
            source.Contains("ABOUTMENU_FULL_CREDITS") ? "credits" : source.Contains("_PickGameWindowTitle") ? "window" :
            source.EndsWith("::_GUI_RenderMainGUI", StringComparison.Ordinal) ? "hud" :
            source.Contains("::_PerformActionOn") ? "console" :
            source.Contains("RPCManager_GetCurrentRichPresence") ? "rpc" : source.StartsWith("KrokoshaCasualtiesMP.Con+", StringComparison.Ordinal) || source.StartsWith("KrokoshaCasualtiesMP.Con::", StringComparison.Ordinal) ? "console" :
            source.Contains("UIMainMenu") || source.Contains("UIServerBrowser") || source.Contains("GUILayout_DropdownMenu") || source.Contains("KrokoshaMainmenuBackground") ? "menu" : "local";
        // The credits are fixed. The same words elsewhere could be a player's name or a device name.
        private static string Render(string value, string source) => KrokMpText.Display(value,
            source.Contains("ABOUTMENU_FULL_CREDITS") ? "credits" : "", LocaleIdentity.IsActive());
        private static void SetText(TMP_Text text, string original, string producer)
        {
            Module? state = ForProducer(producer);
            if (state == null) { text.text = original; return; }
            var expression = KrokMpText.Capture(original, "");
            state.Ui.SetText(text, original, (active, _) => expression.Render(active), producer);
        }
        private static void SetTooltipName(UITooltip tip, string original, string producer) => SetTip(tip, original, producer, false);
        private static void SetTooltipDescription(UITooltip tip, string original, string producer) => SetTip(tip, original, producer, true);
        private static void SetTip(UITooltip tip, string original, string producer, bool description)
        {
            Module? state = ForProducer(producer);
            if (state == null) { if (description) tip.tipDesc = original; else tip.tipName = original; return; }
            var expression = KrokMpText.Capture(original, "");
            state.Ui.SetTooltip(tip, description, original, (active, _) => expression.Render(active));
        }
        private static void Alert(PlayerCamera camera, string original, bool important, string source)
        {
            camera.DoAlert(original, important);
            Module? state = ForProducer(source);
            if (state == null || camera.alertText == null) return;
            KrokMpText.Expression expression = KrokMpText.Capture(original, "");
            state.Ui.SetText(camera.alertText, original, (active, _) =>
                KrokMpText.SystemDisplay(expression.Render(active), active), source);
        }
        private static string Status(string original)
        {
            if (!Modules.ContainsKey("ConnectionUi")) return original;
            bool active = LocaleIdentity.IsActive();
            if (KrokMpText.HasExpression(original)) return KrokMpText.Display(original, "", active);
            // Translate the reason separately only when we know where the connection message ends and
            // the reason starts.
            foreach (string prefix in new[] { "Connection Rejected: ", "Disconnected: ", "STEAM: Kicked: ", "Steam: Connection closed: " })
                if (original.StartsWith(prefix, StringComparison.Ordinal))
                {
                    string reason = original.Substring(prefix.Length);
                    string rendered = KrokMpText.Project("reason", reason, active);
                    rendered = KrokMpText.Project("system", rendered, active);
                    return KrokMpText.Project("status", prefix + rendered, active);
                }
            return KrokMpText.Project("status", KrokMpText.SystemDisplay(original, active), active);
        }
        private static string RuleName(MemberInfo member) => KrokMpText.Literal(member.Name, "mods.KrokMP.rule.label." + member.Name);
        private static void SeedMainMenu()
        {
            if (!Modules.TryGetValue("MenuUi", out Module state)) return;
            void Bind(GameObject? go, string key, bool label, string producer)
            {
                if (go == null) return;
                bool nullable = false; string text = KrokMpText.Native(ref key, ref nullable);
                if (label) { TMP_Text tmp = go.GetComponentInChildren<TMP_Text>(true); if (tmp != null) SetText(tmp, text, producer); }
                else { UITooltip tip = go.GetComponent<UITooltip>(); if (tip != null) SetTip(tip, text, producer, false); }
            }
            Bind(state.Fields["menuLink"].GetValue(null) as GameObject, "mainmenu_mp_button_tooltip", false, "KrokoshaCasualtiesMP.KrokoshaMainmenuBackground::CreateBackground");
            Bind(state.Fields["menuButton"].GetValue(null) as GameObject,
                (bool)state.Methods["isOpen"].Invoke(null, null) ? "mainmenu_mainbutton_close" : "mainmenu_mainbutton",
                true, "KrokoshaCasualtiesMP.UIMainMenu::SetOpen");
            // The button can outlive KrokMP's singleton. Look it up on the controller that owns it.
            Type disabledType = state.Fields["disabledLink"].DeclaringType!;
            foreach (UnityEngine.Object controller in Resources.FindObjectsOfTypeAll(disabledType))
                Bind(state.Fields["disabledLink"].GetValue(controller) as GameObject,
                    (bool)state.Fields["willEnable"].GetValue(null) ? "mainmenu_mp_button_tooltip_lastresort_enable_mod" : "mainmenu_mp_button_tooltip_lastresort_disable_mod",
                    false, disabledType.FullName + "::DoTheNormalButton");
            // Awake can create VersionWarning before Aqua starts listening.
            if (PreRunScript.instance != null && state.Fields["menuLink"].GetValue(null) is GameObject link && link != null)
            {
                Transform warning = PreRunScript.instance.transform.Find("VersionWarning");
                if (warning != null)
                    for (int index = 0; index < Math.Min(2, warning.childCount); index++)
                    {
                        TMP_Text label = warning.GetChild(index).GetComponent<TMP_Text>();
                        var entry = KrokMpLocalizationData.Texts.Single(item => item.Id == "mods.KrokMP.menu.warning." + (index == 0 ? "title" : "description"));
                        if (label != null && label.text == entry.English)
                            SetText(label, KrokMpText.Literal(label.text, entry.Id), "KrokoshaCasualtiesMP.KrokoshaMainmenuBackground::CreateBackground");
                    }
            }
        }
        private static void CaptureChatContainer(object __instance) => ChatContainers.Add(new WeakReference(__instance));
        private static void CaptureChatLog(string __0, string __1)
        {
            // A player can type the exact same line as the server. Only tag messages from the system.
            if (!Modules.TryGetValue("ChatUi", out Module state) || !KrokMpText.HasExpression(__1)) return;
            var queue = (IEnumerable)state.Methods["queueItems"].Invoke(state.Fields["queue"].GetValue(null), null);
            object? last = queue.Cast<object>().LastOrDefault();
            if (last != null) { ChatMessages.Remove(last); ChatMessages.Add(last, KrokMpText.Capture(__1, "")); }
        }
        private static string ReadChat(object container)
        {
            string original = (string)Modules["ChatUi"].Fields["msg"].GetValue(container);
            return ChatMessages.TryGetValue(container, out KrokMpText.Expression expression) ? expression.Render(LocaleIdentity.IsActive()) : original;
        }
        private static void ChatLog(string name, string original, ref bool rich, string source)
        {
            if (!Modules.TryGetValue("ChatUi", out Module state)) return;
            bool eligible = name == "*SYSTEM*" || name == "*SERVER*" || source.Contains("Client_ChatMessageReceive") || source.Contains("Server_ChatAnnouncement");
            string tagged = original;
            if (eligible)
            {
                bool local = source.Contains("CheckForCommandInMessageInput") || source.Contains("SendChatMessage");
                var expression = KrokMpText.Capture(original, local ? "chatLocal" : "");
                tagged = KrokMpText.Tag(original, active => local ? expression.Render(active) : KrokMpText.SystemDisplay(expression.Render(active), active));
            }
            state.Methods["log"].Invoke(null, new object[] { name, tagged, rich });
        }
        private static void ShowPrompt(object prompt, string source)
        {
            Module state = Modules["PromptsUi"];
            string title = (string)state.Fields["name"].GetValue(prompt);
            bool builtInVote = new[] { "Vote Kick", "Vote Mute VC", "Vote Mute TC" }.Contains(title);
            var fields = new Dictionary<string, KrokMpText.Expression>();
            foreach (string name in new[] { "name", "text" })
            {
                string original = (string)state.Fields[name].GetValue(prompt);
                fields[name] = KrokMpText.Capture(original, builtInVote ? "vote" : "");
            }
            PromptFields.Remove(prompt); PromptFields.Add(prompt, fields);
            if (state.Fields["choices"].GetValue(prompt) is IEnumerable choices)
                foreach (object choice in choices)
                {
                    string original = (string)state.Fields["choiceText"].GetValue(choice);
                    PromptFields.Remove(choice); PromptFields.Add(choice, new Dictionary<string, KrokMpText.Expression> { ["choiceText"] = KrokMpText.Capture(original, "") });
                }
            state.Methods["show"].Invoke(null, new[] { prompt });
        }
        private static string ReadPromptName(object prompt) => ReadPrompt(prompt, "name");
        private static string ReadPromptText(object prompt) => ReadPrompt(prompt, "text");
        private static string ReadChoiceText(object prompt) => ReadPrompt(prompt, "choiceText");
        private static string ReadPrompt(object prompt, string field) => PromptFields.TryGetValue(prompt, out var fields) && fields.TryGetValue(field, out var expression)
            ? expression.Render(LocaleIdentity.IsActive()) : (string)Modules["PromptsUi"].Fields[field].GetValue(prompt);
        private static void PresentWindowTitle(ref string __0)
        {
            if (!KrokMpText.HasExpression(__0)) { _windowOriginal = null; return; }
            _windowOriginal = __0;
            __0 = KrokMpText.Display(__0, "window", LocaleIdentity.IsActive());
        }
        internal static string CaptureKnownWindowTitle(string original)
        {
            // Keep the game and mod names intact when rebuilding the title.
            string[] bases = { "Casualties: Unknown", "Casualties Unknown", "Casualties: Multiple", "Casualties: Together", "Casualties: Many", "Casualties: Manyplayer", "Casualties: Multiplayer", "Casualties: Market Pliers", "Casualties: Multi-Pliers", "Casualties: Some", "Casualties: Some Amount", "Casualties: Co-op" };
            string[] preservedSuffixes = { "Multiplayer", "Manyplayer" };
            foreach (string title in bases.OrderByDescending(value => value.Length))
            {
                if (original == title) return KrokMpText.Tag(original, active => KrokMpText.Project("window", title, active));
                if (!original.StartsWith(title + ": ", StringComparison.Ordinal)) continue;
                string suffix = original.Substring(title.Length + 2);
                if (!preservedSuffixes.Contains(suffix) && !KrokMpLocalizationData.Texts.Any(item => item.Scope == "window" && item.English == suffix)) continue;
                return KrokMpText.Tag(original, active => KrokMpText.Project("window", title, active) + ": " + KrokMpText.Project("window", suffix, active));
            }
            return original;
        }
        private static void SeedWindowTitle()
        {
            if (_windowOriginal != null || !Modules.TryGetValue("OtherUi", out Module state) ||
                !System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows) ||
                !(bool)state.Fields["windowChanged"].GetValue(null)) return;
            // Only read the title if KrokMP still has the handle for this window.
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            {
                IntPtr handle = (IntPtr)state.Fields["windowHandle"].GetValue(null);
                if (handle == IntPtr.Zero || process.MainWindowHandle != handle) return;
                string title = CaptureKnownWindowTitle(process.MainWindowTitle);
                if (KrokMpText.HasExpression(title)) state.Methods["title"].Invoke(null, new object[] { title });
            }
        }
        private static string ReadBugTemplate(string original)
            => ReferenceEquals(original, _bugTemplateOriginal)
                ? KrokMpText.Literal(original, "mods.KrokMP.bugreport.template") : original;
        private static string ReadLoadError(string original)
        {
            // Only the first line is the version warning. The rest is the original exception.
            int newline = original.IndexOf('\n');
            return KrokMpText.Tag(original, active => newline < 0 ? original :
                KrokMpText.Project("loadError", original.Substring(0, newline + 1), active) + original.Substring(newline + 1));
        }
        private static void FinishRichPresence(ref DiscordRPC.RichPresence __2)
        {
            if (__2 == null) return;
            __2.Details = KrokMpText.Display(__2.Details, "", LocaleIdentity.IsActive());
            __2.State = KrokMpText.Display(__2.State, "", LocaleIdentity.IsActive());
        }
    }
}
