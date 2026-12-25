using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Adjusts KrokMP 4.0.1's IMGUI layout with local style copies. KrokMP still owns the controls,
    /// input and packets.
    /// </summary>
    internal static partial class KrokMpLayoutPatch
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private static FieldInfo? _tab, _renderer, _settingsTab, _scale, _panelWidth;
        private static FieldInfo? _activeId, _counter, _activeOptions, _activeRect;
        private static bool _enabled;
        [ThreadStatic] private static Frame? _frame;
        private static readonly Dictionary<string, Vector2> Scrolls = new Dictionary<string, Vector2>();

        // A nested panel inherits the scroll area's content width. Restore the parent frame even if
        // drawing throws.
        internal sealed class Frame
        {
            internal Frame? Parent;
            internal string Method = "";
            internal float Width, Height, Scale;
            internal bool OwnScroll, Closed;
            internal readonly Stack<float> ScrollWidths = new Stack<float>();
        }
        internal static void Configure(Assembly assembly)
        {
            Type menu = assembly.GetType("KrokoshaCasualtiesMP.UIMainMenu", true)!;
            _tab = menu.GetField("current_tab", All);
            _renderer = assembly.GetType("KrokoshaCasualtiesMP.UIMainMenu+MenuTab", true)!.GetField("gui_func", All);
            _settingsTab = menu.GetField("cur_settings_tab", All);
            _panelWidth = menu.GetField("PANEL_SIZE_X", All);
            _scale = assembly.GetType("KrokoshaCasualtiesMP.UIBullshit", true)!.GetField("uiScale", All);
            Type dropdown = assembly.GetType("KrokoshaCasualtiesMP.GUILayout_DropdownMenu", true)!;
            _activeId = dropdown.GetField("activeID", All);
            _counter = dropdown.GetField("id_counter", All);
            _activeOptions = dropdown.GetField("activeOptions", All);
            _activeRect = dropdown.GetField("activeRect", All);
            _enabled = true;
        }
        internal static void Clear()
        {
            _enabled = false;
            _frame = null;
            Scrolls.Clear();
            _tab = _renderer = _settingsTab = _scale = _panelWidth = null;
            _activeId = _counter = _activeOptions = _activeRect = null;
        }
        private static float Scale => _scale?.GetValue(null) is float value ? Math.Max(.1f, value) : 1;
        private static bool IsScoped => _enabled && _frame != null;
        // This build of HarmonyX has no indirect bool opcodes for __args, including out bool
        // initialization.
        // Pass only the Rect by value. We don't need to write any arguments back.
        internal static void Enter(MethodBase __originalMethod, out Frame? __state)
            => EnterFrame(__originalMethod, null, out __state);
        internal static void EnterRect0(MethodBase __originalMethod, Rect __0, out Frame? __state)
            => EnterFrame(__originalMethod, __0, out __state);
        internal static void EnterRect1(MethodBase __originalMethod, Rect __1, out Frame? __state)
            => EnterFrame(__originalMethod, __1, out __state);
        internal static void EnterRect2(MethodBase __originalMethod, Rect __2, out Frame? __state)
            => EnterFrame(__originalMethod, __2, out __state);
        private static void EnterFrame(MethodBase methodInfo, Rect? rect, out Frame? __state)
        {
            __state = null;
            if (!_enabled) return;
            string method = methodInfo.Name;
            // Other menus use these helpers too. Only change them inside a KrokMP panel we're drawing.
            if (_frame == null && (methodInfo.DeclaringType?.Name == "GUILayout_DropdownMenu" ||
                method == "_GUI_BiggerLabel" || method == "_GUI_FocusableButton" || method == "DoPlayerInteractionMenuButton")) return;
            float scale = Scale;
            float width = rect?.width ?? _frame?.Width ?? 1100 * scale;
            if (_frame != null) width = Math.Min(width, _frame.Width);
            if (method == "_GUI_DrawSideMenuWithPlayerList") width = (float)_panelWidth!.GetValue(null) * scale - 16 * scale;
            var frame = new Frame { Parent = _frame, Method = method, Scale = scale,
                Width = Math.Max(1, width), Height = rect?.height ?? _frame?.Height ?? 500 * scale };
            _frame = __state = frame;
            if (method == "_GUI__DirectConnect")
            {
                // Krok doesn't scroll this panel. Wrapped labels can push the connection buttons below
                // the bottom edge.
                Scrolls.TryGetValue(method, out Vector2 scroll);
                Scrolls[method] = GUILayout.BeginScrollView(scroll, GUILayout.Width(frame.Width), GUILayout.Height(frame.Height));
                frame.Width = Math.Max(1, frame.Width - 24 * scale);
                GUILayout.BeginVertical(GUILayout.Width(frame.Width));
                frame.OwnScroll = true;
            }
        }
        internal static void Exit(Frame? __state)
        {
            if (__state == null || __state.Closed) return;
            __state.Closed = true;
            try
            {
                if (__state.OwnScroll) { GUILayout.EndVertical(); GUILayout.EndScrollView(); }
            }
            finally { _frame = __state.Parent; }
        }
        internal static Exception? Finish(Exception? __exception, Frame? __state)
        {
            Exit(__state);
            return __exception;
        }
        private static string Display(string text) => KrokMpText.Display(text, "", LocaleIdentity.IsActive());
        private static bool PlaceholderVisible(string source)
        {
            if (source == "_GUI_DrawMPMainMenu")
            {
                object? tab = _tab!.GetValue(null);
                return KrokMpLayoutPolicy.ShowPlaceholder(tab != null, tab != null && _renderer!.GetValue(tab) != null);
            }
            return source != "_GUI_RenderSettingsMenu" || _settingsTab!.GetValue(null) == null;
        }

        // Count margins in the cell width or right-aligned labels lose their first letters.
        // Width overrides the old minimum. CalcHeight can still grow the row.
        private static GUIStyle Style(GUIStyle original, bool wrap, TextAnchor? alignment = null)
        {
            var style = new GUIStyle(original) { wordWrap = wrap, clipping = TextClipping.Clip,
                fixedWidth = 0, fixedHeight = 0, stretchWidth = false, stretchHeight = false };
            int gap = Math.Max(1, (int)Math.Ceiling(2 * (_frame?.Scale ?? Scale)));
            style.margin = new RectOffset(gap, gap, gap, gap);
            if (alignment.HasValue) style.alignment = alignment.Value;
            return style;
        }
        private static GUILayoutOption[] Size(string text, GUIStyle style, float budget, float minHeight = 0)
        {
            float width = Math.Max(1, budget - style.margin.horizontal);
            float height = KrokMpLayoutPolicy.RowHeight(style.CalcHeight(new GUIContent(text), width), minHeight, 0);
            return new[] { GUILayout.Width(width), GUILayout.Height(height), GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false) };
        }
        private static float Budget(string source, string kind, int site)
            => KrokMpLayoutPolicy.CellBudget(_frame!.Width, _frame.Scale, source, kind, site);
        private static void LayoutLabel(string text, GUILayoutOption[] options, string source, int site)
            => LayoutLabel(text, GUI.skin.label, options, source, site);
        private static void LayoutLabel(string text, GUIStyle original, GUILayoutOption[] options, string source, int site)
        {
            string shown = Display(text);
            if (!IsScoped) { GUILayout.Label(shown, original, options); return; }
            // Krok's else follows a try/catch. Check the state here too in case Harmony rebuilds the
            // exception blocks.
            if ((source == "_GUI_DrawMPMainMenu" || source == "_GUI_RenderSettingsMenu") && !PlaceholderVisible(source)) return;
            var style = Style(original, true, TextAnchor.MiddleLeft);
            float width = Budget(source, "Label", site);
            if (source == "_GUI__PlrListDrawPlr")
            {
                // Krok already reserved room for the avatar, tags and ping.
                // Clip the name inside what's left.
                style.wordWrap = false;
                GUILayout.Label(shown, style, options); return;
            }
            GUILayout.Label(shown, style, Size(shown, style, width));
        }
        private static void LayoutLabel(GUIContent content, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped) { GUILayout.Label(content, options); return; }
            var style = Style(GUI.skin.label, true);
            float w = Budget(source, "Label", site);
            if (source == "_GUI_BiggerLabel" && _frame!.Parent?.Method == "_GUI__DirectConnect") w *= .64f;
            var shown = new GUIContent(content) { text = Display(content.text) };
            GUILayout.Label(shown, style, Size(shown.text, style, w));
        }
        private static bool LayoutButton(string text, GUILayoutOption[] options, string source, int site)
            => LayoutButton(text, GUI.skin.button, options, source, site);
        private static bool LayoutButton(string text, GUIStyle original, GUILayoutOption[] options, string source, int site)
        {
            string shown = Display(text);
            if (!IsScoped) return GUILayout.Button(shown, original, options);
            var style = Style(original, true, TextAnchor.MiddleCenter);
            // Use the server browser key so editing its
            // translation doesn't change which button shrinks.
            if (source == "_GUI_DrawMPMainMenu" && shown == KrokMpLocalizationPatch.Current("mmtb_serverbrowser"))
            {
                int size = style.fontSize > 0 ? style.fontSize : (style.font ?? GUI.skin.font).fontSize;
                style.fontSize = Math.Max(1, (int)Math.Round(size * .9f));
            }
            if (source == "_GUI_DrawMPMainMenu" || source.Contains("<_GUI_RenderSettingsMenu>"))
                return GUILayout.Button(shown, style, options);
            return GUILayout.Button(shown, style, Size(shown, style, Budget(source, "Button", site), 30 * _frame!.Scale));
        }
        private static bool LayoutToggle(bool value, string text, GUILayoutOption[] options, string source, int site)
        {
            string shown = Display(text);
            if (!IsScoped) return GUILayout.Toggle(value, shown, options);
            var style = Style(GUI.skin.toggle, true, TextAnchor.MiddleLeft);
            return GUILayout.Toggle(value, shown, style, Size(shown, style, Budget(source, "Toggle", site), 28 * _frame!.Scale));
        }
        private static float LayoutHorizontalSlider(float value, float left, float right, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped) return GUILayout.HorizontalSlider(value, left, right, options);
            float w = Math.Max(1, Budget(source, "HorizontalSlider", site) - GUI.skin.horizontalSlider.margin.horizontal);
            return GUILayout.HorizontalSlider(value, left, right, GUILayout.Width(w), GUILayout.ExpandWidth(false));
        }
        private static string LayoutTextField(string value, GUILayoutOption[] options, string source, int site)
            => LayoutTextField(value, -1, options, source, site);
        private static string LayoutTextField(string value, int max, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped) return GUILayout.TextField(value, max, options);
            var style = Style(GUI.skin.textField, false);
            return GUILayout.TextField(value, max, style, Size("Ag", style, Budget(source, "TextField", site), 28 * _frame!.Scale));
        }
        private static string LayoutPasswordField(string value, char mask, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped) return GUILayout.PasswordField(value, mask, options);
            var style = Style(GUI.skin.textField, false);
            return GUILayout.PasswordField(value, mask, style, Size("Ag", style, Budget(source, "PasswordField", site), 28 * _frame!.Scale));
        }
        private static string LayoutTextArea(string text, GUILayoutOption[] options, string source, int site)
        {
            string shown = Display(text);
            string edited;
            if (!IsScoped) edited = GUILayout.TextArea(shown, options);
            else
            {
                var style = Style(GUI.skin.textArea, true, TextAnchor.UpperLeft);
                edited = GUILayout.TextArea(shown, style, Size(shown, style, Budget(source, "TextArea", site), 100 * _frame!.Scale));
            }
            // After the first edit the report belongs to the player.
            // Switching languages must leave it alone.
            return edited == shown ? text : new string(edited.ToCharArray());
        }
        private static void LayoutBeginHorizontal(GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped || source == "_GUI_RenderSettingsMenu" || source == "_GUI_DrawMPMainMenu" || source == "_GUI__PlrListDrawPlr")
                GUILayout.BeginHorizontal(options);
            else GUILayout.BeginHorizontal(GUILayout.MinWidth(0), GUILayout.MaxWidth(_frame!.Width));
        }
        private static void LayoutBeginVertical(GUILayoutOption[] options, string source, int site)
        {
            if (IsScoped && source == "_GUI_RenderSettingsMenu" && site == 1)
                GUILayout.BeginVertical(GUILayout.Width(_frame!.Width), GUILayout.ExpandWidth(false));
            else GUILayout.BeginVertical(options);
        }
        private static Vector2 LayoutBeginScrollView(Vector2 scroll, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped) return GUILayout.BeginScrollView(scroll, options);
            var frame = _frame!;
            frame.ScrollWidths.Push(frame.Width);
            float width = source == "_GUI_RenderSettingsMenu" ? frame.Width * .70f - 8 * frame.Scale : frame.Width;
            var sized = new List<GUILayoutOption> { GUILayout.Width(Math.Max(1, width)), GUILayout.ExpandHeight(true) };
            if (source == "_GUI_RenderSettingsMenu") sized.Add(GUILayout.Height(KrokMpLayoutPolicy.ViewportHeight(frame.Height, 82 * frame.Scale)));
            Vector2 result = GUILayout.BeginScrollView(scroll, sized.ToArray());
            frame.Width = Math.Max(1, width - 24 * frame.Scale);
            return result;
        }
        private static void LayoutEndScrollView(string source, int site)
        {
            GUILayout.EndScrollView();
            if (IsScoped && _frame!.ScrollWidths.Count > 0) _frame.Width = _frame.ScrollWidths.Pop();
        }
        private static void LayoutSpace(float value, string source, int site)
        {
            // The microphone list used the old label width as its indent.
            // Line it up with the device button.
            if (IsScoped && source == "_GUI___SettingsVOIP")
                value = new KrokMpLayoutPolicy.Columns(Math.Max(1, _frame!.Width - 8 * _frame.Scale), _frame.Scale).ControlX;
            if (IsScoped && source == "_GUI___DirectConnect_DoColorPickerThingy")
                value = Math.Max(1, _frame!.Width - 8 * _frame.Scale) * .08f;
            GUILayout.Space(value);
        }
        private static Rect UtilityGetRect(GUIContent content, GUIStyle original, GUILayoutOption[] options, string source, int site)
        {
            if (!IsScoped || source != "_GUI___SettingsVOIP") return GUILayoutUtility.GetRect(content, original, options);
            // Krok measures the waveform with a dummy string.
            // Its minimum width can push the whole row off screen.
            var style = Style(original, false);
            float budget = Math.Max(1, _frame!.Width - 8 * _frame.Scale) * .48f;
            return GUILayoutUtility.GetRect(content, style, Size("Ag", style, budget, 30 * _frame.Scale));
        }
        private static void GuiLabel(Rect rect, string text, string source, int site)
        {
            if (!IsScoped) { GUI.Label(rect, Display(text)); return; }
            if (source == "_GUI_DrawMPMainMenu")
            {
                // The color error starts beside the input and spans ten times its width. Clamp it
                // after converting to GUI coordinates.
                var style = Style(GUI.skin.label, true, TextAnchor.UpperLeft);
                string shown = Display(text);
                rect.width = Math.Min(340 * _frame!.Scale, Screen.width - 16 * _frame.Scale);
                rect.height = style.CalcHeight(new GUIContent(shown), rect.width);
                rect.x = Math.Max(0, Math.Min(rect.x, Screen.width - rect.width));
                rect.y = Math.Max(0, Math.Min(rect.y, Screen.height - rect.height));
                GUI.Label(rect, shown, style);
                return;
            }
            GUI.Label(rect, Display(text), Style(GUI.skin.label, false));
        }
        private static bool GuiButton(Rect rect, string text, string source, int site)
            => GuiButton(rect, text, GUI.skin.button, source, site);
        private static bool GuiButton(Rect rect, string text, GUIStyle original, string source, int site)
            => GUI.Button(rect, Display(text), IsScoped ? Style(original, true, TextAnchor.MiddleCenter) : original);
        private static bool GuiButton(Rect rect, GUIContent content, string source, int site)
        {
            var shown = new GUIContent(content) { text = Display(content.text) };
            return GUI.Button(rect, shown, IsScoped ? Style(GUI.skin.button, false, TextAnchor.MiddleLeft) : GUI.skin.button);
        }
        internal static void BeforeDropdown(ref GUILayoutOption[] __2)
        {
            if (!IsScoped) return;
            string parent = _frame!.Parent?.Method ?? "";
            float w = Math.Max(1, _frame.Width - 8 * _frame.Scale);
            float width = parent == "_GUI___ConnectionSecondPanel_ContentRender_RenderRulesList" ? w * .47f :
                parent == "_GUI___DirectConnect_DoSteamInfoo" ? w * .66f :
                w - new KrokMpLayoutPolicy.Columns(w, _frame.Scale).ControlX;
            __2 = new[] { GUILayout.Width(Math.Max(1, width - GUI.skin.button.margin.horizontal)), GUILayout.ExpandWidth(false) };
        }
        internal static void AfterDropdown(string[] __1)
        {
            if (!IsScoped || !Equals(_activeId!.GetValue(null), _counter!.GetValue(null))) return;
            // Resize the open menu with its translated options. Keep clickedNumToReturn so the pending
            // click still selects the same item.
            _activeOptions!.SetValue(null, __1);
            if (Event.current.type == EventType.Repaint) _activeRect!.SetValue(null, GUIUtility.GUIToScreenRect(GUILayoutUtility.GetLastRect()));
        }
        private static GUIStyle InteractionStyle(GUIStyle original) => Style(original, true, TextAnchor.MiddleCenter);
        private static float PopupWidth(float original) => _enabled ? KrokMpLayoutPolicy.PopupCellWidth(Scale, Screen.width) / Scale : original;
        private static float PopupHeight(float original) => _enabled ? KrokMpLayoutPolicy.PopupCellHeight(Scale) / Scale : original;
    }
}
