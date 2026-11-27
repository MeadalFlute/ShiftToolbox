using System;
using System.Text;
using System.Collections.Generic;

namespace ShiftToolbox
{
    internal static class SettingsRowLayout
    {
        internal const float Indent = 16, Padding = 4, Gap = 2;
        internal static PanelBounds Bounds(float width, float top, float height, int depth)
            => new PanelBounds(Padding + depth * Indent, top, Math.Max(1, width - 2 * Padding - depth * Indent), height);
        internal static float GuideX(int level) => Padding + (level + .5f) * Indent;
        internal static float TextHeight(float measured, float minimum) => Math.Max(minimum, (float)Math.Ceiling(measured) + 4);
    }

    internal static class SettingsSearch
    {
        internal static bool Matches(string query, params string[] labels)
            => MatchesPrepared(Prepare(query), labels);

        internal static string[] Prepare(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return Array.Empty<string>();
            var words = new List<string>();
            foreach (string word in query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                string normalized = Normalize(word);
                if (normalized.Length > 0) words.Add(normalized);
            }
            return words.ToArray();
        }

        internal static bool MatchesPrepared(string[] words, params string[] labels)
        {
            if (words.Length == 0) return true;
            string haystack = Normalize(string.Join(" ", labels));
            foreach (string needle in words)
            {
                int index = 0;
                foreach (char c in haystack)
                    if (c == needle[index] && ++index == needle.Length) break;
                if (index != needle.Length) return false;
            }
            return true;
        }

        private static string Normalize(string value)
        {
            var text = new StringBuilder(value.Length);
            foreach (char c in value)
                if (char.IsLetterOrDigit(c)) text.Append(char.ToLowerInvariant(c));
            return text.ToString();
        }
    }
}
