using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace SkySpaceAgency.AppUI.Localisation
{
    /// <summary>
    /// English to another language, at the view (pure, tested in EditMode). The English string is the key.
    /// An entry with {0}, {1}... is a template for a text carrying values: what it captures is translated
    /// again when it is itself a known text, else kept as it is. {#0} captures a whole number only (for
    /// short patterns such as durations, "{#0}d {#1}h", that must not catch other texts); {=0} captures a
    /// known text only (for loose patterns such as "{=0} in {1}"). A text that matches nothing is tried
    /// line by line, then by its " · " segments, then sentence by sentence; what stays unknown is shown in
    /// English. An all-caps text is also looked up without its case (the view upper-cases titles).
    /// Results are kept in a bounded cache: a label rewritten every frame costs one dictionary lookup.
    /// </summary>
    public sealed class Translator
    {
        public const int CacheCapacity = 4096;
        const int MaxDepth = 4;

        sealed class Template
        {
            public Regex Pattern;
            public string Anchor;      // the longest literal part: a text without it cannot match
            public string Target;
            public int Weight;         // literal characters: the most specific template is tried first
            public int Order;
            public string[] Known;      // captures that must be known texts ({=0})
            public string Source;
        }

        static readonly Regex Placeholder = new Regex(@"\{([#=]?)(\d+)\}", RegexOptions.CultureInvariant);
        static readonly Regex Sentences = new Regex(@"(?<=\.) (?=[A-ZÀ-Ý])", RegexOptions.CultureInvariant);
        static readonly Regex Stamp = new Regex(@"^(\d\d:\d\d:\d\d  )(.+)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);
        static readonly string[] Middots = { " · " };
        static readonly string[] Comma = { ", " };
        // A value followed by a full stop stays inside its sentence, so that "drops {0}." does not swallow
        // the sentences after it.
        const string InSentence = @">(?:(?!\. [A-ZÀ-Ý]).)*?)";

        readonly Dictionary<string, string> _exact = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> _upper = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly List<Template> _templates = new List<Template>();
        readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly List<string> _duplicates = new List<string>();

        public Translator(IEnumerable<KeyValuePair<string, string>> entries)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in entries)
            {
                if (string.IsNullOrEmpty(e.Key) || e.Value == null) continue;
                if (!seen.Add(e.Key)) { _duplicates.Add(e.Key); continue; }
                if (Placeholder.IsMatch(e.Key)) _templates.Add(Compile(e.Key, e.Value, _templates.Count));
                else _exact[e.Key] = e.Value;
            }
            foreach (var e in _exact)
            {
                string key = e.Key.ToUpperInvariant();
                if (!_upper.ContainsKey(key)) _upper[key] = e.Value.ToUpperInvariant();
            }
            _templates.Sort((a, b) => a.Weight != b.Weight ? b.Weight.CompareTo(a.Weight) : a.Order.CompareTo(b.Order));
        }

        /// <summary>Keys given twice (the first one wins).</summary>
        public IReadOnlyList<string> Duplicates => _duplicates;
        public int Count => _exact.Count + _templates.Count;
        public int TemplateCount => _templates.Count;
        public int Cached => _cache.Count;
        /// <summary>Texts that were not served by the cache (tests).</summary>
        public int Computed { get; private set; }

        /// <summary>The translation, or the English text (whole or in part) where there is none.</summary>
        public string Translate(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            if (_exact.TryGetValue(english, out var hit)) return hit;
            if (_cache.TryGetValue(english, out hit)) return hit;
            Computed++;
            string result = Core(english, 0, null);
            if (_cache.Count >= CacheCapacity) _cache.Clear();
            _cache[english] = result;
            return result;
        }

        /// <summary>
        /// The parts of a text that have no translation (empty when it is fully covered), the words a
        /// template captured included: those may be free values (names), which the caller knows.
        /// </summary>
        public List<string> Misses(string english)
        {
            var misses = new List<string>();
            if (!string.IsNullOrEmpty(english)) Core(english, 0, misses);
            return misses;
        }

        // Two letters in a row, or a day or year of the game's calendar ("12d", "2y", "D3"): anything
        // else (numbers, units) has nothing to translate.
        static bool HasWord(string s)
        {
            for (int i = 1; i < s.Length; i++)
            {
                char c = s[i], before = s[i - 1];
                if (char.IsLetter(c) && char.IsLetter(before)) return true;
                if ((c == 'd' || c == 'y') && char.IsDigit(before)) return true;
                if (before == 'D' && char.IsDigit(c)) return true;
            }
            return false;
        }

        string Core(string s, int depth, List<string> misses)
        {
            if (_exact.TryGetValue(s, out var hit)) return hit;
            if (!HasWord(s)) return s;

            // Surrounding spaces are part of the composition, not of the text.
            int from = 0, to = s.Length;
            while (from < to && char.IsWhiteSpace(s[from])) from++;
            while (to > from && char.IsWhiteSpace(s[to - 1])) to--;
            if (from > 0 || to < s.Length)
                return s.Substring(0, from) + Core(s.Substring(from, to - from), depth, misses) + s.Substring(to);

            if (_upper.TryGetValue(s, out hit)) return hit;
            // A known text that a composition ended with a full stop.
            if (s[s.Length - 1] == '.' && _exact.TryGetValue(s.Substring(0, s.Length - 1), out hit)) return hit + ".";

            if (s.IndexOf('\n') >= 0)
            {
                var lines = s.Split('\n');
                for (int i = 0; i < lines.Length; i++) lines[i] = Core(lines[i], depth, misses);
                return string.Join("\n", lines);
            }

            var stamp = Stamp.Match(s);
            if (stamp.Success) return stamp.Groups[1].Value + Core(stamp.Groups[2].Value, depth, misses);

            // Several sentences: a template over the whole text, or the sentences one by one, whichever
            // leaves the least in English (a greedy "Refused: {0}" must not swallow known sentences).
            var sentences = Sentences.Split(s);
            var whole = sentences.Length > 1 ? new List<string>() : misses;
            string byTemplate = depth < MaxDepth && TryTemplate(s, depth, whole, out hit) ? hit : null;
            if (sentences.Length > 1)
            {
                var apart = new List<string>();
                string joined = Join(sentences, depth, apart);
                if (byTemplate != null && Length(whole) <= Length(apart))
                {
                    misses?.AddRange(whole);
                    return byTemplate;
                }
                misses?.AddRange(apart);
                return joined;
            }
            if (byTemplate != null) return byTemplate;

            if (s.IndexOf(Middots[0], StringComparison.Ordinal) >= 0)
            {
                var parts = s.Split(Middots, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Core(parts[i], depth, misses);
                return string.Join(Middots[0], parts);
            }

            if (TryList(s, out hit)) return hit;

            misses?.Add(s);
            return s;
        }

        static int Length(List<string> parts)
        {
            int n = 0;
            foreach (var part in parts) n += part.Length;
            return n;
        }

        string Join(string[] sentences, int depth, List<string> misses)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < sentences.Length; i++)
            {
                if (i > 0) builder.Append(' ');
                builder.Append(Core(sentences[i], depth, misses));
            }
            return builder.ToString();
        }

        // "plane change, phasing burn": a list of known words, translated only when every item is one.
        bool TryList(string s, out string result)
        {
            result = null;
            if (s.IndexOf(Comma[0], StringComparison.Ordinal) < 0) return false;
            var items = s.Split(Comma, StringSplitOptions.None);
            for (int i = 0; i < items.Length; i++)
                if (!_exact.TryGetValue(items[i], out items[i])) return false;
            result = string.Join(Comma[0], items);
            return true;
        }

        bool TryTemplate(string s, int depth, List<string> misses, out string result)
        {
            foreach (var t in _templates)
            {
                if (t.Anchor.Length > 0 && s.IndexOf(t.Anchor, StringComparison.Ordinal) < 0) continue;
                var m = t.Pattern.Match(s);
                if (!m.Success || !AllKnown(t, m)) continue;
                result = Placeholder.Replace(t.Target, p =>
                {
                    var g = m.Groups["p" + p.Groups[2].Value];
                    return g.Success ? Core(g.Value, depth + 1, misses) : p.Value;
                });
                return true;
            }
            result = null;
            return false;
        }

        bool AllKnown(Template t, Match m)
        {
            foreach (var name in t.Known)
                if (!_exact.ContainsKey(m.Groups[name].Value)) return false;
            return true;
        }

        static Template Compile(string source, string target, int order)
        {
            var pattern = new StringBuilder("^");
            string anchor = "";
            var known = new List<string>();
            int weight = 0, at = 0;
            foreach (Match p in Placeholder.Matches(source))
            {
                Literal(source.Substring(at, p.Index - at));
                at = p.Index + p.Length;
                bool endsSentence = at < source.Length && source[at] == '.';
                pattern.Append("(?<p").Append(p.Groups[2].Value)
                    .Append(p.Groups[1].Value == "#" ? @">-?\d+)" : endsSentence ? InSentence : ">.*?)");
                if (p.Groups[1].Value == "=") known.Add("p" + p.Groups[2].Value);
            }
            Literal(source.Substring(at));
            pattern.Append('$');
            return new Template
            {
                Pattern = new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline),
                Anchor = anchor, Target = target, Weight = weight, Order = order, Source = source, Known = known.ToArray(),
            };

            void Literal(string text)
            {
                pattern.Append(Regex.Escape(text));
                weight += text.Length;
                if (text.Length > anchor.Length) anchor = text;
            }
        }
    }
}
