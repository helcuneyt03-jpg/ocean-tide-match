// Copied from BOUNCY (the same developer's shipped game), Scripts/Localization/ArabicShaper.cs, 2026-12-06.
using System.Collections.Generic;
using System.Text;

namespace Tide.View
{
    /// <summary>
    /// Converts logical-order Arabic text into visual-order text with contextual presentation forms,
    /// so it renders correctly with Unity's legacy UI Text (which has no shaping or RTL support).
    /// Handles: joining forms, lam-alef ligatures, RTL reordering while keeping numbers/Latin runs LTR,
    /// bracket mirroring, and multi-line text (each line shaped independently).
    /// </summary>
    public static class ArabicShaper
    {
        // isolated, final, initial, medial (0 = form does not exist → right-joining letter)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { 'ء', new[] { 'ﺀ', 'ﺀ', '\0', '\0' } },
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
            { 'ـ', new[] { 'ـ', 'ـ', 'ـ', 'ـ' } },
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
        };

        // lam + (alef variant) → isolated, final
        static readonly Dictionary<char, char[]> LamAlef = new Dictionary<char, char[]>
        {
            { 'آ', new[] { 'ﻵ', 'ﻶ' } },
            { 'أ', new[] { 'ﻷ', 'ﻸ' } },
            { 'إ', new[] { 'ﻹ', 'ﻺ' } },
            { 'ا', new[] { 'ﻻ', 'ﻼ' } },
        };

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c >= '؀' && c <= 'ۿ') return true;
            return false;
        }

        static bool IsHaraka(char c) => c >= 'ً' && c <= 'ْ';
        static bool IsLetter(char c) => Forms.ContainsKey(c);
        static bool JoinsNext(char c) => Forms.TryGetValue(c, out var f) && f[2] != '\0';
        // Hamza (ء) joins neither side, so the letter before it takes its final (or isolated) form.
        static bool JoinsPrev(char c) => IsLetter(c) && c != 'ء';

        /// <summary>Full pipeline: shape + reorder for display. Safe to call on non-Arabic text (returns it unchanged).</summary>
        public static string Shape(string logical)
        {
            if (!ContainsArabic(logical)) return logical;
            var lines = logical.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = Reorder(ApplyForms(lines[i]));
            return string.Join("\n", lines);
        }

        /// <summary>Replaces letters with their contextual presentation forms (still in logical order).</summary>
        public static string ApplyForms(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!IsLetter(c)) { sb.Append(c); continue; }

                char prev = PrevLetter(s, i);
                bool connectsPrev = prev != '\0' && JoinsNext(prev) && JoinsPrev(c);

                // Lam-alef ligature
                if (c == 'ل')
                {
                    int ni = NextLetterIndex(s, i);
                    if (ni >= 0 && LamAlef.TryGetValue(s[ni], out var lig))
                    {
                        sb.Append(connectsPrev ? lig[1] : lig[0]);
                        for (int k = i + 1; k < ni; k++) sb.Append(s[k]); // keep harakat in between
                        i = ni;
                        continue;
                    }
                }

                int nextIdx = NextLetterIndex(s, i);
                bool connectsNext = JoinsNext(c) && nextIdx >= 0 && JoinsPrev(s[nextIdx]);
                var forms = Forms[c];
                char outC;
                if (connectsPrev && connectsNext) outC = forms[3];
                else if (connectsPrev) outC = forms[1];
                else if (connectsNext) outC = forms[2];
                else outC = '\0';
                // A letter that stands alone is written as itself. The game fonts (Lalezar, Cairo) have no
                // isolated presentation forms (FExx); without a shaping engine the base letter already draws
                // the isolated shape, while an isolated form would be borrowed from another font.
                sb.Append(outC == '\0' ? c : outC);
            }
            return sb.ToString();
        }

        static char PrevLetter(string s, int i)
        {
            for (int k = i - 1; k >= 0; k--)
            {
                if (IsHaraka(s[k])) continue;
                return IsLetter(s[k]) ? s[k] : '\0';
            }
            return '\0';
        }

        static int NextLetterIndex(string s, int i)
        {
            for (int k = i + 1; k < s.Length; k++)
            {
                if (IsHaraka(s[k])) continue;
                return IsLetter(s[k]) ? k : -1;
            }
            return -1;
        }

        static bool IsStrongLtr(char c) => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= 'À' && c <= 'ɏ');

        static bool IsLtrJoiner(char c) => c == '.' || c == ',' || c == ':' || c == '%' || c == '/' || c == '-' || c == '+' || c == '×';

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')'; case ')': return '(';
                case '[': return ']'; case ']': return '[';
                case '{': return '}'; case '}': return '{';
                case '<': return '>'; case '>': return '<';
                case '«': return '»'; case '»': return '«';
                default: return c;
            }
        }

        /// <summary>Simplified bidi for an RTL paragraph: reverse run order; reverse chars inside RTL runs only.</summary>
        public static string Reorder(string s)
        {
            var runs = new List<(bool ltr, string text)>();
            int i = 0;
            while (i < s.Length)
            {
                bool ltr = IsStrongLtr(s[i]) || (IsLtrJoiner(s[i]) && i + 1 < s.Length && IsStrongLtr(s[i + 1]) && (s[i] == '+' || s[i] == '-'));
                int start = i;
                if (ltr)
                {
                    i++;
                    while (i < s.Length)
                    {
                        if (IsStrongLtr(s[i])) { i++; continue; }
                        // keep "1.5", "10:30", "50%", "A B" style runs together
                        if ((IsLtrJoiner(s[i]) || s[i] == ' ') && i + 1 < s.Length && IsStrongLtr(s[i + 1])) { i++; continue; }
                        if (s[i] == '%') { i++; continue; }
                        break;
                    }
                }
                else
                {
                    i++;
                    while (i < s.Length && !IsStrongLtr(s[i]) &&
                           !((s[i] == '+' || s[i] == '-') && i + 1 < s.Length && IsStrongLtr(s[i + 1]))) i++;
                }
                runs.Add((ltr, s.Substring(start, i - start)));
            }

            var sb = new StringBuilder(s.Length);
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                var run = runs[r];
                if (run.ltr) sb.Append(run.text);
                else for (int k = run.text.Length - 1; k >= 0; k--) sb.Append(Mirror(run.text[k]));
            }
            return sb.ToString();
        }
    }
}
