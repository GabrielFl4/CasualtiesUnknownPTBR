using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Matches a complete line from a known method and keeps its variable parts intact.</summary>
    internal sealed class ProducerTextRule
    {
        private static readonly Regex Placeholder = new Regex(@"\{([0-9]+)(?:[^{}]*)\}");
        private readonly Regex? _pattern;
        private readonly int[] _indices;

        internal ProducerTextRule(string id, string english, bool formatted = false)
        {
            Id = id;
            English = english;
            string display = formatted ? english.Replace("{{", "{").Replace("}}", "}") : english;
            Match[] holes = formatted ? Placeholder.Matches(display).Cast<Match>().ToArray() : Array.Empty<Match>();
            _indices = holes.Select(match => int.Parse(match.Groups[1].Value)).Distinct().ToArray();
            if (holes.Length == 0) return;
            var pattern = new StringBuilder("\\A");
            var seen = new HashSet<int>();
            int start = 0;
            foreach (Match hole in holes)
            {
                int index = int.Parse(hole.Groups[1].Value);
                pattern.Append(Regex.Escape(display.Substring(start, hole.Index - start)));
                pattern.Append(seen.Add(index) ? "(?<arg" + index + ">.*?)" : @"\k<arg" + index + ">");
                start = hole.Index + hole.Length;
            }
            pattern.Append(Regex.Escape(display.Substring(start))).Append("\\z");
            _pattern = new Regex(pattern.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }

        internal string Id { get; }
        internal string English { get; }
        internal bool Formatted => _pattern != null;
        internal bool Matches(string original) => _pattern == null ? original == English : _pattern.IsMatch(original);

        internal string Render(bool active, string original, Func<string, string, string> lookup)
        {
            if (!active) return original;
            if (_pattern == null) return original == English ? lookup(Id, English) : original;
            Match match = _pattern.Match(original);
            if (!match.Success) return original;
            // The game already formatted the values.
            // A nickname with braces isn't another format string.
            return Placeholder.Replace(lookup(Id, English).Replace("{{", "{").Replace("}}", "}"), hole =>
            {
                int index = int.Parse(hole.Groups[1].Value);
                return _indices.Contains(index) ? match.Groups["arg" + index].Value : hole.Value;
            });
        }
    }

    /// <summary>If another script changed the label, don't put our old text back over it.</summary>
    internal sealed class ProducerTextState
    {
        internal ProducerTextState(string original, Func<bool, string, string> render)
        { Original = original; Last = original; _render = render; }
        private readonly Func<bool, string, string> _render;
        internal string Original { get; }
        internal string Last { get; private set; }
        internal string Apply(bool active) => Last = _render(active, Original);
        internal bool Owns(string current) => current == Last;
    }
}
