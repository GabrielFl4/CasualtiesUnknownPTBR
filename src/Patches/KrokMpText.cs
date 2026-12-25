using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Keeps the translation key through Concat and Format. KrokMP still gets the original string
    /// until we draw it.
    /// </summary>
    internal static class KrokMpText
    {
        // Renders the same message in either language without running the command again.
        internal sealed class Expression
        {
            internal Expression(Func<bool, string> render) { Render = render; }
            internal Func<bool, string> Render { get; }
        }
        private static readonly ConditionalWeakTable<string, Expression> Expressions = new ConditionalWeakTable<string, Expression>();
        internal static bool HasExpression(string value) => value != null && Expressions.TryGetValue(value, out _);
        private static readonly Dictionary<string, ProducerTextRule[]> Rules = KrokMpLocalizationData.Texts
            .GroupBy(item => item.Scope).ToDictionary(group => group.Key,
                group => group.Select(item => new ProducerTextRule(item.Id, item.English, item.English.Contains("{0")))
                    .OrderBy(rule => rule.Formatted).ThenByDescending(rule => rule.English.Length).ToArray());

        internal static string Tag(string original, Func<bool, string> render)
        {
            if (original == null) return null!;
            // A player can type the same text as an interned string. Tag a separate copy.
            string copy = new string(original.ToCharArray());
            if (copy.Length != 0) Expressions.Add(copy, new Expression(render));
            return copy;
        }
        internal static Expression Capture(string original, string scope)
            => original != null && Expressions.TryGetValue(original, out Expression expression) ? expression :
                new Expression(active => Project(scope, original!, active));

        internal static string Native(ref string key, ref bool allowNull)
        {
            string savedKey = key;
            bool nullable = allowNull;
            string original = LocaleIdentity.IsActive() ? KrokMpLocalizationPatch.English(key)! : KrokMpLocalizationPatch.Current(key, allowNull);
            if (original == null) return nullable ? null! : KrokMpLocalizationPatch.Current(key, allowNull);
            return Tag(original, active => active ? KrokMpLocalizationPatch.Current(savedKey, nullable) :
                LocaleIdentity.IsActive() ? KrokMpLocalizationPatch.English(savedKey)! : KrokMpLocalizationPatch.Current(savedKey, nullable));
        }
        internal static void NativeMessage(ref string message)
        {
            if (message == null || !message.StartsWith("T$\r", StringComparison.Ordinal)) return;
            string key = message.Substring(3); bool allow = false;
            message = Native(ref key, ref allow);
        }
        internal static string Literal(string original, string id)
            => Tag(original, active => active ? ExternalLocalization.Get(id, original) : original);
        internal static string Display(string value, string scope, bool active)
            => value != null && Expressions.TryGetValue(value, out Expression expression) ? expression.Render(active) : Project(scope, value!, active);

        internal static string Constructed(string original, string scope)
            => HasExpression(original) ? original : Tag(original, active => Project(scope, original, active));

        internal static string Project(string scope, string original, bool active)
        {
            if (scope == "console" && active)
            {
                string error = Project("consoleError", original, true);
                if (error != original) return error;
            }
            if (!active || original == null || !Rules.TryGetValue(scope, out ProducerTextRule[] rules)) return original!;
            foreach (ProducerTextRule rule in rules)
                if (rule.Matches(original)) return rule.Render(true, original, ExternalLocalization.Get);
            return original;
        }

        private static readonly string[] PlainNativeAnnouncements =
            { "plr_finished_layer", "host_continue_run_announcement", "all_started_drillpod", "plr_started_drillpod" };
        internal static string SystemDisplay(string original, bool active)
        {
            if (!active || original == null) return original!;
            // KrokMP 4.0.1 sends these four keys as plain English.
            foreach (string key in PlainNativeAnnouncements)
            {
                string? english = KrokMpLocalizationPatch.English(key);
                if (string.IsNullOrEmpty(english)) continue;
                var rule = new ProducerTextRule("mods.KrokMP." + key, english!, english!.Contains("{0"));
                if (rule.Matches(original)) return rule.Render(true, original, (_, __) => KrokMpLocalizationPatch.Current(key));
            }
            // The protocol uses the English directions. Translate them here, in the alert.
            foreach (string vertical in new[] { "Top", "Bottom", "" })
                foreach (string horizontal in new[] { "Right", "Left", "" })
                {
                    string direction = vertical + " " + horizontal;
                    string suffix = " is on your " + direction;
                    if ((vertical.Length + horizontal.Length) == 0 || !original.EndsWith(suffix, StringComparison.Ordinal)) continue;
                    string name = original.Substring(0, original.Length - suffix.Length);
                    string outside = "You're outside play area!\n";
                    bool isOutside = name.StartsWith(outside, StringComparison.Ordinal);
                    if (isOutside) name = name.Substring(outside.Length);
                    string id = "mods.KrokMP.battleRoyale." + (isOutside ? "outsideDirection" : "direction");
                    string en = (isOutside ? outside : "") + "{0} is on your {1}";
                    return string.Format(CultureInfo.CurrentCulture, ExternalLocalization.Get(id, en), name,
                        Project("direction", vertical, true) + " " + Project("direction", horizontal, true));
                }
            return Project("local", Project("system", original, true), true);
        }

        internal static string Concat(string a, string b) => Join(new[] { a, b });
        internal static string Concat(string a, string b, string c) => Join(new[] { a, b, c });
        internal static string Concat(string a, string b, string c, string d) => Join(new[] { a, b, c, d });
        internal static string Concat(string[] values) => Join(values);
        private static string Join(string[] values)
        {
            string original = string.Concat(values);
            if (!values.Any(value => value != null && Expressions.TryGetValue(value, out _))) return original;
            Expression[] parts = values.Select(value => Capture(value ?? string.Empty, "")).ToArray();
            return Tag(original, active => string.Concat(parts.Select(part => part.Render(active))));
        }
        internal static string Format(string format, object a) => FormatValues(format, new[] { a });
        internal static string Format(string format, object a, object b) => FormatValues(format, new[] { a, b });
        internal static string Format(string format, object a, object b, object c) => FormatValues(format, new[] { a, b, c });
        internal static string Format(string format, object[] args) => FormatValues(format, args);
        private static string FormatValues(string format, object[] args)
        {
            string original = string.Format(CultureInfo.CurrentCulture, format, args);
            Expressions.TryGetValue(format, out Expression expression);
            if (expression == null && !args.Any(arg => arg is string text && HasExpression(text))) return original;
            var holes = Regex.Matches(format, @"(?<!\{)\{([0-9]+)(?:,[^:{}]+)?(?::([^{}]*))?\}").Cast<Match>().ToArray();
            var frozen = args.Select((arg, index) => new FrozenArgument(arg,
                holes.Where(hole => int.Parse(hole.Groups[1].Value) == index)
                    .Select(hole => hole.Groups[2].Value).Distinct())).ToArray();
            return Tag(original, active => string.Format(CultureInfo.CurrentCulture,
                expression?.Render(active) ?? format, frozen.Select(value => value.ForLocale(active)).ToArray()));
        }
        // Save each formatted value now. Only tagged arguments can change language later.
        private sealed class FrozenArgument : IFormattable
        {
            private readonly Dictionary<string, string> _values;
            private readonly Expression? _expression;
            internal FrozenArgument(object value, IEnumerable<string> formats)
            {
                if (value is string text) Expressions.TryGetValue(text, out _expression);
                _values = formats.Concat(new[] { "" }).Distinct().ToDictionary(spec => spec,
                    spec => value is IFormattable formattable ? formattable.ToString(spec.Length == 0 ? null : spec, CultureInfo.CurrentCulture) : value?.ToString() ?? "");
            }
            internal object ForLocale(bool active) => _expression != null ? (object)_expression.Render(active) : this;
            public string ToString(string? format, IFormatProvider? provider) => _values.TryGetValue(format ?? "", out string value) ? value : _values[""];
            public override string ToString() => _values[""];
        }
        internal static MethodInfo? CompositionWrapper(MethodInfo method)
        {
            if (method.DeclaringType != typeof(string) || (method.Name != "Concat" && method.Name != "Format")) return null;
            return typeof(KrokMpText).GetMethod(method.Name, BindingFlags.NonPublic | BindingFlags.Static, null,
                method.GetParameters().Select(parameter => parameter.ParameterType).ToArray(), null);
        }
    }
}
