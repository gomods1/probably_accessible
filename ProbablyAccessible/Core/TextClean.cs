using System.Linq;
using System.Text.RegularExpressions;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Single cleanup pipeline for every spoken string (base section 14): TextMeshPro rich text tags, sprite tags,
    /// Febucci TextAnimator tags and actions, line breaks and runs of spaces.
    /// </summary>
    internal static class TextClean
    {
        private static readonly Regex Sprite = new Regex("<sprite[^>]*>", RegexOptions.IgnoreCase);
        // The game's credits icon (GeneralHelper.CreditIcon): a sighted player reads it as the word.
        private static readonly Regex CreditSprite = new Regex("\\s*<sprite\\s+name\\s*=\\s*\"?c\"?(?:\\s[^>]*)?>", RegexOptions.IgnoreCase);
        /// <summary>The credits word in the form the number just before the icon needs (Polish, Russian).</summary>
        private static string CreditWord(string match, string text, int at)
        {
            int i = at - 1;
            while (i >= 0 && char.IsWhiteSpace(text[i])) i--;
            int end = i;
            while (i >= 0 && (char.IsDigit(text[i]) || text[i] == ',' || text[i] == '.' || text[i] == '\u00a0')) i--;
            if (end < 0 || i == end) return Loc.T("credits_word");
            string digits = new string(text.Substring(i + 1, end - i).Where(char.IsDigit).ToArray());
            return long.TryParse(digits, out long n) ? Loc.Form("credits_word", n) : Loc.T("credits_word");
        }

        private static readonly Regex Br = new Regex("<br\\s*/?>", RegexOptions.IgnoreCase);
        private static readonly Regex Tags = new Regex("</?[a-zA-Z][^<>]*>|</>");
        /// <summary>TextAnimator action and event tags: {waitfor=1}, &lt;?eventName&gt;.</summary>
        private static readonly Regex AnimTags = new Regex("\\{/?[a-zA-Z#][^{}]*\\}|<\\?[^>]*>");
        private static readonly Regex Spaces = new Regex("[ \\t\\u00A0\\u200B]+");
        // A period that starts a number (".22 SR") keeps its space.
        private static readonly Regex SpaceBeforePunct = new Regex(@" +([,;:!?%)]|\.(?![0-9]))");
        private static readonly Regex Ellipsis = new Regex("\\.{3,}");
        private static readonly Regex Newlines = new Regex("\\s*\\n\\s*");
        private static readonly Regex Action = new Regex(@"(^|[.!?…。！？]\s*)\*([^*\n]{1,40})\*", RegexOptions.Multiline);
        private static readonly Regex ItalicAction = new Regex(@"([.!?…。！？]\s*)<i>([^<*\n]{1,40})</i>\s*$");
        private static readonly Regex Stressed = new Regex(@"\*([^*\n]{1,40})\*");

        /// <summary>Clean for speech: newlines become sentence breaks.</summary>
        public static string Clean(string s)
        {
            s = Strip(s);
            if (string.IsNullOrEmpty(s)) return s;
            s = Newlines.Replace(s, ". ");
            s = s.Replace("..", ".").Replace(":.", ":").Replace("!.", "!").Replace("?.", "?").Replace(",.", ",");
            return s.Trim();
        }

        /// <summary>Remove markup but keep line breaks (for splitting a block into buffer lines).</summary>
        public static string Strip(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Replace("\\n", "\n").Replace("\r", "");
            s = Br.Replace(s, "\n");
            s = CreditSprite.Replace(s, m => " " + CreditWord(m.Groups[0].Value, s, m.Index) + " ");
            s = Sprite.Replace(s, " ");
            s = ItalicAction.Replace(s, "$1($2)"); // "See you soon! <i>wink</i>": some actions have italics only
            s = Tags.Replace(s, "");
            s = AnimTags.Replace(s, "");
            // Stage directions ("What do you think? *twirls*") stand on their own: in brackets. Inside a sentence the
            // asterisks only stress a word ("the *stairs*!").
            s = Action.Replace(s, "$1($2)");
            s = Stressed.Replace(s, "$1");
            s = Ellipsis.Replace(s, "\u2026"); // one character, so that the punctuation clean-up leaves "Lou: ...Where" alone
            s = s.Replace('\u00A0', ' ').Replace("\u200B", "");
            s = Spaces.Replace(s, " ");
            s = SpaceBeforePunct.Replace(s, "$1");
            s = s.Replace("::", ":"); // a localized label ending in a colon, joined by the game with another ("Last Scan::")
            return s.Trim();
        }

        /// <summary>Split a block of text into non-empty cleaned lines.</summary>
        public static System.Collections.Generic.List<string> Lines(string s)
        {
            var list = new System.Collections.Generic.List<string>();
            s = Strip(s);
            if (string.IsNullOrEmpty(s)) return list;
            foreach (var raw in s.Split('\n'))
            {
                string l = Unbullet(raw);
                if (l.Length > 0 && !IsDecoration(l)) list.Add(l);
            }
            return list;
        }

        /// <summary>Drop a line's bullet, but not the minus sign of a number ("-9 Ergonomics").</summary>
        public static string Unbullet(string raw)
        {
            string l = (raw ?? "").Trim();
            while (l.Length > 0 && (l[0] == '-' || l[0] == '•' || l[0] == '*' || l[0] == '·'))
            {
                if (l[0] == '-' && l.Length > 1 && (char.IsDigit(l[1]) || l[1] == '.' && l.Length > 2 && char.IsDigit(l[2]))) break;
                l = l.Substring(1).TrimStart();
            }
            return l;
        }

        private static bool IsDecoration(string l)
        {
            foreach (char c in l)
                if (char.IsLetterOrDigit(c)) return false;
            return true;
        }
    }
}
