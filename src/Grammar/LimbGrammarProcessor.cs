using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Logging;

namespace CasualtiesUnknownPTBR.Grammar
{
    /// <summary>
    /// Expando as macros de membro antes do sorteio da fala. Se uma estiver errada, deixo o trecho
    /// visível no jogo.
    /// </summary>
    internal static class LimbGrammarProcessor
    {
        private static readonly CultureInfo PortugueseBrazil = CultureInfo.GetCultureInfo("pt-BR");
        private static readonly HashSet<string> LoggedWarnings = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// A lista pertence a Language. Se eu editar o original,
        /// a próxima pata pode herdar o gênero do braço.
        /// </summary>
        public static List<string> ProcessLines(
            List<string> lines,
            Limb limb,
            ManualLogSource? logger)
        {
            if (lines.Count == 0)
            {
                return lines;
            }

            bool containsMacro = false;
            foreach (string line in lines)
            {
                if (line != null && line.IndexOf("{{", StringComparison.Ordinal) >= 0)
                {
                    containsMacro = true;
                    break;
                }
            }

            if (!containsMacro)
            {
                return lines;
            }

            if (!LimbGrammarMetadata.TryGetGender(limb, out string localeKey, out LimbGender gender))
            {
                WarnOnce(
                    logger,
                    $"PT-BR macros were left unchanged because limb '{localeKey}' has no gender metadata");
                return lines;
            }

            string limbName = (limb.shortName ?? string.Empty).Trim().ToLower(PortugueseBrazil);
            if (limbName.Length == 0)
            {
                WarnOnce(
                    logger,
                    $"PT-BR macros were left unchanged because limb '{localeKey}' has no translated shortName");
                return lines;
            }

            List<string>? processed = null;
            for (int index = 0; index < lines.Count; index++)
            {
                string original = lines[index] ?? string.Empty;
                if (original.IndexOf("{{", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                string expanded = ProcessText(original, limbName, gender, out string? error);
                if (error != null)
                {
                    WarnOnce(logger, $"Invalid PT-BR macro in '{original}'. {error}");
                }

                if (!string.Equals(expanded, original, StringComparison.Ordinal))
                {
                    processed ??= new List<string>(lines);
                    processed[index] = expanded;
                }
            }

            return processed ?? lines;
        }

        /// <summary>
        /// As macros não aceitam outras macros por dentro.
        /// Um erro numa delas não impede a leitura das próximas.
        /// </summary>
        internal static string ProcessText(
            string input,
            string limbName,
            LimbGender gender,
            out string? error)
        {
            error = null;
            int cursor = 0;
            var output = new StringBuilder(input.Length + 16);

            while (cursor < input.Length)
            {
                int open = input.IndexOf("{{", cursor, StringComparison.Ordinal);
                if (open < 0)
                {
                    output.Append(input, cursor, input.Length - cursor);
                    break;
                }

                output.Append(input, cursor, open - cursor);
                int close = input.IndexOf("}}", open + 2, StringComparison.Ordinal);
                if (close < 0)
                {
                    output.Append(input, open, input.Length - open);
                    error ??= "Macro is missing closing '}}'";
                    break;
                }

                string token = input.Substring(open, close + 2 - open);
                string body = input.Substring(open + 2, close - open - 2);
                if (body.IndexOf("{{", StringComparison.Ordinal) >= 0)
                {
                    output.Append(token);
                    error ??= "Nested macros are not supported";
                }
                else if (TryExpand(body, limbName, gender, out string replacement, out string reason))
                {
                    output.Append(replacement);
                }
                else
                {
                    output.Append(token);
                    error ??= reason;
                }

                cursor = close + 2;
            }

            return output.ToString();
        }

        private static bool TryExpand(
            string body,
            string limbName,
            LimbGender gender,
            out string replacement,
            out string reason)
        {
            replacement = string.Empty;
            reason = string.Empty;

            if (body.StartsWith("g:", StringComparison.Ordinal))
            {
                string variants = body.Substring(2);
                int separator = variants.IndexOf('|');
                if (separator <= 0 || separator != variants.LastIndexOf('|') || separator == variants.Length - 1)
                {
                    reason = $"'{{{{{body}}}}}' requires exactly two non-empty variants separated by '|'";
                    return false;
                }

                replacement = gender == LimbGender.Masculine
                    ? variants.Substring(0, separator)
                    : variants.Substring(separator + 1);
                return true;
            }

            string[] parts = body.Split(':');
            if (parts.Length == 0 || !string.Equals(parts[0], "limb", StringComparison.Ordinal))
            {
                reason = $"Unknown command '{{{{{body}}}}}'";
                return false;
            }

            bool capitalize = parts.Length > 1 && string.Equals(parts[parts.Length - 1], "cap", StringComparison.Ordinal);
            int commandLength = capitalize ? parts.Length - 1 : parts.Length;
            if (commandLength < 1 || commandLength > 2 || parts.Length > 3)
            {
                reason = $"Unknown limb format '{{{{{body}}}}}'";
                return false;
            }

            string form = commandLength == 1 ? string.Empty : parts[1];
            if (commandLength == 2 && form.Length == 0)
            {
                reason = $"Empty limb form in '{{{{{body}}}}}'";
                return false;
            }
            string article;
            switch (form)
            {
                case "":
                    replacement = limbName;
                    break;
                case "poss":
                    article = gender == LimbGender.Masculine ? "meu" : "minha";
                    replacement = article + " " + limbName;
                    break;
                case "art":
                    article = gender == LimbGender.Masculine ? "o" : "a";
                    replacement = article + " " + limbName;
                    break;
                case "em":
                    article = gender == LimbGender.Masculine ? "no" : "na";
                    replacement = article + " " + limbName;
                    break;
                case "de":
                    article = gender == LimbGender.Masculine ? "do" : "da";
                    replacement = article + " " + limbName;
                    break;
                case "a":
                    article = gender == LimbGender.Masculine ? "ao" : "à";
                    replacement = article + " " + limbName;
                    break;
                default:
                    reason = $"Unknown limb form '{form}'";
                    return false;
            }

            if (capitalize)
            {
                replacement = Capitalize(replacement);
            }

            return true;
        }

        private static string Capitalize(string value)
        {
            return value.Length == 0
                ? value
                : char.ToUpper(value[0], PortugueseBrazil) + value.Substring(1);
        }

        private static void WarnOnce(ManualLogSource? logger, string message)
        {
            if (logger == null)
            {
                return;
            }

            lock (LoggedWarnings)
            {
                if (LoggedWarnings.Add(message))
                {
                    logger.LogWarning("[PTBR] " + message);
                }
            }
        }
    }
}
