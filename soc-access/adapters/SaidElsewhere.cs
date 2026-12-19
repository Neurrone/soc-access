using System;
using System.Collections.Generic;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// What a control's own readout already gives of the tooltip it carries, in words of its own,
    /// so the readout can leave it out of the tooltip (<see cref="Tooltip.WithSaidElsewhere"/>). The
    /// review buffer keeps the whole tooltip.
    ///
    /// Declared by the control that composed the readout, because only it knows: "Hunters, 1 / 50"
    /// has said the "Hunter" title and the "Troop Size: 1" row, and no comparison of the two texts
    /// could tell that from a coincidence.
    /// </summary>
    public sealed class SaidElsewhere
    {
        /// <summary>The tooltip's title, its first line, is the thing the readout names.</summary>
        public bool Title;

        /// <summary>The game's own headings of rows the readout gives
        /// (<see cref="DetailsTextUtility.RowPrefix"/>).</summary>
        public IList<string> Rows;

        /// <summary>Whole lines the readout gives, in the game's words.</summary>
        public IList<string> Lines;

        /// <summary><paramref name="lines"/> without what <paramref name="said"/> names.</summary>
        public static IReadOnlyList<string> Without(IReadOnlyList<string> lines, SaidElsewhere said)
        {
            if (lines == null || said == null)
            {
                return lines;
            }

            List<string> kept = new List<string>(lines.Count);
            bool titlePassed = false;
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                bool isTitle = !titlePassed;
                titlePassed = true;
                if ((isTitle && said.Title)
                    || DetailsTextUtility.IsRowUnder(line, said.Rows)
                    || IsOneOf(line, said.Lines))
                {
                    continue;
                }

                kept.Add(line);
            }

            return kept;
        }

        private static bool IsOneOf(string line, IList<string> lines)
        {
            string clean = SpokenLines.Clean(line);
            for (int i = 0; lines != null && i < lines.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i])
                    && string.Equals(clean, SpokenLines.Clean(lines[i]), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
