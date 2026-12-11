using System.Collections.Generic;
using System.Text;

namespace FrozenJourney
{
    /// <summary>
    /// Arabic contextual shaping + minimal bidirectional reordering for TextMeshPro (which renders left-to-right
    /// and does not join Arabic letters). Converts logical Unicode text to visual order using Arabic
    /// Presentation Forms-B, with lam-alef ligatures, harakat kept on their base letter, mirrored brackets,
    /// and Latin/digit runs kept left-to-right. Written for this project (no third-party code).
    /// </summary>
    public static class ArabicShaper
    {
        // isolated, final, initial, medial (0 = form does not exist)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { 'ء', new[] { 'ﺀ', '\0', '\0', '\0' } },
            { 'آ', new[] { 'ﺁ', 'ﺂ', '\0', '\0' } },
            { 'أ', new[] { 'ﺃ', 'ﺄ', '\0', '\0' } },
            { 'ؤ', new[] { 'ﺅ', 'ﺆ', '\0', '\0' } },
            { 'إ', new[] { 'ﺇ', 'ﺈ', '\0', '\0' } },
            { 'ئ', new[] { 'ﺉ', 'ﺊ', 'ﺋ', 'ﺌ' } },
            { 'ا', new[] { 'ﺍ', 'ﺎ', '\0', '\0' } },
            { 'ب', new[] { 'ﺏ', 'ﺐ', 'ﺑ', 'ﺒ' } },
            { 'ة', new[] { 'ﺓ', 'ﺔ', '\0', '\0' } },
            { 'ت', new[] { 'ﺕ', 'ﺖ', 'ﺗ', 'ﺘ' } },
            { 'ث', new[] { 'ﺙ', 'ﺚ', 'ﺛ', 'ﺜ' } },
            { 'ج', new[] { 'ﺝ', 'ﺞ', 'ﺟ', 'ﺠ' } },
            { 'ح', new[] { 'ﺡ', 'ﺢ', 'ﺣ', 'ﺤ' } },
            { 'خ', new[] { 'ﺥ', 'ﺦ', 'ﺧ', 'ﺨ' } },
            { 'د', new[] { 'ﺩ', 'ﺪ', '\0', '\0' } },
            { 'ذ', new[] { 'ﺫ', 'ﺬ', '\0', '\0' } },
            { 'ر', new[] { 'ﺭ', 'ﺮ', '\0', '\0' } },
            { 'ز', new[] { 'ﺯ', 'ﺰ', '\0', '\0' } },
            { 'س', new[] { 'ﺱ', 'ﺲ', 'ﺳ', 'ﺴ' } },
            { 'ش', new[] { 'ﺵ', 'ﺶ', 'ﺷ', 'ﺸ' } },
            { 'ص', new[] { 'ﺹ', 'ﺺ', 'ﺻ', 'ﺼ' } },
            { 'ض', new[] { 'ﺽ', 'ﺾ', 'ﺿ', 'ﻀ' } },
            { 'ط', new[] { 'ﻁ', 'ﻂ', 'ﻃ', 'ﻄ' } },
            { 'ظ', new[] { 'ﻅ', 'ﻆ', 'ﻇ', 'ﻈ' } },
            { 'ع', new[] { 'ﻉ', 'ﻊ', 'ﻋ', 'ﻌ' } },
            { 'غ', new[] { 'ﻍ', 'ﻎ', 'ﻏ', 'ﻐ' } },
            { 'ف', new[] { 'ﻑ', 'ﻒ', 'ﻓ', 'ﻔ' } },
            { 'ق', new[] { 'ﻕ', 'ﻖ', 'ﻗ', 'ﻘ' } },
            { 'ك', new[] { 'ﻙ', 'ﻚ', 'ﻛ', 'ﻜ' } },
            { 'ل', new[] { 'ﻝ', 'ﻞ', 'ﻟ', 'ﻠ' } },
            { 'م', new[] { 'ﻡ', 'ﻢ', 'ﻣ', 'ﻤ' } },
            { 'ن', new[] { 'ﻥ', 'ﻦ', 'ﻧ', 'ﻨ' } },
            { 'ه', new[] { 'ﻩ', 'ﻪ', 'ﻫ', 'ﻬ' } },
            { 'و', new[] { 'ﻭ', 'ﻮ', '\0', '\0' } },
            { 'ى', new[] { 'ﻯ', 'ﻰ', '\0', '\0' } },
            { 'ي', new[] { 'ﻱ', 'ﻲ', 'ﻳ', 'ﻴ' } },
            { 'پ', new[] { 'ﭖ', 'ﭗ', 'ﭘ', 'ﭙ' } },
            { 'چ', new[] { 'ﭺ', 'ﭻ', 'ﭼ', 'ﭽ' } },
            { 'ژ', new[] { 'ﮊ', 'ﮋ', '\0', '\0' } },
            { 'ک', new[] { 'ﮎ', 'ﮏ', 'ﮐ', 'ﮑ' } },
            { 'گ', new[] { 'ﮒ', 'ﮓ', 'ﮔ', 'ﮕ' } },
            { 'ی', new[] { 'ﯼ', 'ﯽ', 'ﯾ', 'ﯿ' } },
        };

        const char Tatweel = 'ـ';

        public static bool IsArabicLetter(char c) => Forms.ContainsKey(c) || c == Tatweel;
        public static bool IsHaraka(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool IsArabicBlock(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');
        static bool IsLamAlefTarget(char c) => c == 'آ' || c == 'أ' || c == 'إ' || c == 'ا';

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (var c in s) if (IsArabicBlock(c)) return true;
            return false;
        }

        static bool CanJoinNext(char c)
        {
            if (c == Tatweel) return true;
            return Forms.TryGetValue(c, out var f) && f[2] != '\0';
        }

        static bool CanJoinPrev(char c)
        {
            if (c == Tatweel) return true;
            return Forms.TryGetValue(c, out var f) && f[1] != '\0';
        }

        /// <summary>Step 1: replace letters with contextual presentation forms (still logical order).</summary>
        public static string ShapeLogical(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            int n = s.Length;
            for (int i = 0; i < n; i++)
            {
                char c = s[i];
                if (!Forms.ContainsKey(c)) { sb.Append(c); continue; }

                int prev = i - 1;
                while (prev >= 0 && IsHaraka(s[prev])) prev--;
                int next = i + 1;
                while (next < n && IsHaraka(s[next])) next++;

                bool joinPrev = prev >= 0 && IsArabicLetter(s[prev]) && CanJoinNext(s[prev]) && CanJoinPrev(c);

                // Lam + Alef ligature
                if (c == 'ل' && next < n && IsLamAlefTarget(s[next]))
                {
                    char lig;
                    switch (s[next])
                    {
                        case 'آ': lig = joinPrev ? 'ﻶ' : 'ﻵ'; break;
                        case 'أ': lig = joinPrev ? 'ﻸ' : 'ﻷ'; break;
                        case 'إ': lig = joinPrev ? 'ﻺ' : 'ﻹ'; break;
                        default: lig = joinPrev ? 'ﻼ' : 'ﻻ'; break;
                    }
                    sb.Append(lig);
                    // keep harakat that sat between lam and alef
                    for (int k = i + 1; k < next; k++) sb.Append(s[k]);
                    i = next;
                    continue;
                }

                bool joinNext = next < n && IsArabicLetter(s[next]) && CanJoinNext(c) && CanJoinPrev(s[next]);
                var f = Forms[c];
                char outc;
                if (joinPrev && joinNext) outc = f[3];
                else if (joinPrev) outc = f[1];
                else if (joinNext) outc = f[2];
                else outc = f[0];
                if (outc == '\0') outc = f[0];
                sb.Append(outc);
            }
            return sb.ToString();
        }

        enum Dir { R, L, N }

        static Dir Classify(char c)
        {
            if (IsArabicBlock(c)) return Dir.R;
            if (char.IsLetterOrDigit(c)) return Dir.L;
            return Dir.N;
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }

        /// <summary>
        /// Full conversion of one line: shape, then reorder to visual (left-to-right) order for an RTL paragraph.
        /// Do not pass text containing line breaks; use <see cref="TextDisplay"/> for wrapping.
        /// </summary>
        public static string ToVisual(string logical)
        {
            if (string.IsNullOrEmpty(logical) || !ContainsArabic(logical)) return logical;
            string shaped = ShapeLogical(logical);
            int n = shaped.Length;

            // Resolve directions; harakat inherit their base letter.
            var dirs = new Dir[n];
            for (int i = 0; i < n; i++) dirs[i] = IsHaraka(shaped[i]) ? Dir.R : Classify(shaped[i]);
            // Neutrals between two L become L (e.g. "v1.0 – Game"), number separators like "1,234" too.
            for (int i = 0; i < n; i++)
            {
                if (dirs[i] != Dir.N) continue;
                int a = i - 1; while (a >= 0 && dirs[a] == Dir.N) a--;
                int b = i + 1; while (b < n && dirs[b] == Dir.N) b++;
                bool leftL = a >= 0 && dirs[a] == Dir.L;
                bool rightL = b < n && dirs[b] == Dir.L;
                dirs[i] = (leftL && rightL) ? Dir.L : Dir.R;
            }

            // Build runs.
            var runs = new List<(bool rtl, int start, int len)>();
            int s0 = 0;
            for (int i = 1; i <= n; i++)
            {
                if (i == n || (dirs[i] == Dir.L) != (dirs[s0] == Dir.L))
                {
                    runs.Add((dirs[s0] != Dir.L, s0, i - s0));
                    s0 = i;
                }
            }

            var sb = new StringBuilder(n);
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                var run = runs[r];
                if (!run.rtl)
                {
                    sb.Append(shaped, run.start, run.len);
                    continue;
                }
                // Reverse by cluster (base + following harakat), mirroring brackets.
                int end = run.start + run.len;
                var clusters = new List<string>();
                int k = run.start;
                while (k < end)
                {
                    int j = k + 1;
                    while (j < end && IsHaraka(shaped[j])) j++;
                    string cl = shaped.Substring(k, j - k);
                    if (cl.Length == 1) cl = Mirror(cl[0]).ToString();
                    clusters.Add(cl);
                    k = j;
                }
                for (int c = clusters.Count - 1; c >= 0; c--) sb.Append(clusters[c]);
            }
            return sb.ToString();
        }

        /// <summary>Removes optional diacritics (harakat). Used if a font cannot position them well.</summary>
        public static string StripHarakat(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            foreach (var c in s) if (!IsHaraka(c)) sb.Append(c);
            return sb.ToString();
        }
    }
}
