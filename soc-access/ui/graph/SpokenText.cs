using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.UI.Graph
{
    /// <summary>
    /// "Has the player already been told this?" - the one comparison every surface that drops a
    /// repeat asks.
    ///
    /// A readout, a tooltip's sections, a review buffer's head and the tooltip-kind rule each decide
    /// whether a line they are about to add is one the reading already carries, and they have to agree
    /// about it: a line one of them calls a repeat and another calls new is said once on one surface
    /// and twice on the next. The rule is trimmed, case-insensitive, whole-line - two lines are the
    /// same line when nothing but spacing and capitals separates them, and a heading that ADDS a word
    /// is a different line and still reads.
    ///
    /// Blank is never the same as anything, including another blank: a surface with nothing to say has
    /// not said this line, it has said nothing.
    /// </summary>
    public static class SpokenText
    {
        /// <summary>Whether these two are the same spoken line.</summary>
        public static bool SameLine(string left, string right)
        {
            return !TextUtil.IsBlank(left)
                && !TextUtil.IsBlank(right)
                && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Whether <paramref name="text"/> says <paramref name="phrase"/> as a whole phrase of its own:
        /// case-insensitive, and with no letter or digit run on at either end, so "18 Hunters" says
        /// "Hunters" and "Hunterslodge" does not. A phrase with no letter in it is never said this
        /// way - a bare number turns up inside a position or a count by coincidence.
        ///
        /// In a language written without spaces a name sits against the words beside it and is not
        /// found, which leaves the line in: the safe way to be wrong.
        /// </summary>
        public static bool ContainsPhrase(string text, string phrase)
        {
            if (TextUtil.IsBlank(text) || TextUtil.IsBlank(phrase))
            {
                return false;
            }

            string needle = phrase.Trim();
            if (!HasLetter(needle))
            {
                return false;
            }

            int at = text.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            while (at >= 0)
            {
                int end = at + needle.Length;
                if ((at == 0 || !char.IsLetterOrDigit(text[at - 1]))
                    && (end == text.Length || !char.IsLetterOrDigit(text[end])))
                {
                    return true;
                }

                at = text.IndexOf(needle, at + 1, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        [ModOwned("a constant list nobody writes")]
        private static readonly char[] TitleBreaks = { '(', ')', '[', ']', ',', '\uFF08', '\uFF09', '\uFF0C', '\u3001' };

        /// <summary>
        /// A tooltip title cut where the game itself set its words apart - brackets and commas, in
        /// their full-width forms too - so "Cairn (visited)" is "Cairn" and "visited". A title
        /// counts as said when every piece is (<see cref="ContainsPhrase"/>), which is how a label
        /// that read "Cairn, visited" has said it. A title the game did not cut is one piece.
        /// </summary>
        public static IList<string> TitlePieces(string title)
        {
            List<string> pieces = new List<string>();
            if (TextUtil.IsBlank(title))
            {
                return pieces;
            }

            foreach (string piece in title.Split(TitleBreaks))
            {
                if (!TextUtil.IsBlank(piece))
                {
                    pieces.Add(piece.Trim());
                }
            }

            return pieces;
        }

        private static bool HasLetter(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsLetter(text[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether any of <paramref name="lines"/> is the same spoken line as
        /// <paramref name="line"/>.</summary>
        public static bool Mentions(IList<string> lines, string line)
        {
            return Mentions(lines, lines == null ? 0 : lines.Count, line);
        }

        /// <summary>The same question asked of the FIRST <paramref name="upTo"/> of them - for a
        /// caller comparing against the part of a reading that was settled before this one, rather
        /// than against the whole of it.</summary>
        public static bool Mentions(IList<string> lines, int upTo, string line)
        {
            for (int i = 0; lines != null && i < upTo && i < lines.Count; i++)
            {
                if (SameLine(lines[i], line))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
