using System.Collections.Generic;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess.Scanner
{
    public static class ScannerSpeechUtility
    {
        public static string FormatDirections(IReadOnlyList<ScannerDirectionStep> directions)
        {
            return FormatDirections(directions, ModSettings.ScannerUsesLongDirections);
        }

        public static string FormatDirections(IReadOnlyList<ScannerDirectionStep> directions, bool useLongForm)
        {
            if (directions == null || directions.Count == 0)
            {
                return ModText.Get(ModStrings.Spatial.Here);
            }

            List<string> parts = new List<string>();
            for (int i = 0; i < directions.Count; i++)
            {
                string step = ScannerDirectionUtility.FormatStep(directions[i], useLongForm);
                if (!string.IsNullOrWhiteSpace(step))
                {
                    parts.Add(step);
                }
            }

            if (parts.Count == 0)
            {
                return ModText.Get(ModStrings.Spatial.Here);
            }

            return ModText.JoinListWithCommas(parts);
        }

        /// <summary>That no route reaches the result, and why, in the words a refused move is
        /// explained with, or "blocked" where there is no cause to give; empty when a route does, or when the directions say nothing about routes. Read
        /// as part of the result's reachability, not of its directions, so turning reachability
        /// off silences it.</summary>
        public static string FormatBlocked(IReadOnlyList<ScannerDirectionStep> directions)
        {
            ScannerDirections runs = directions as ScannerDirections;
            if (runs == null || runs.NoPath == null)
            {
                return string.Empty;
            }

            return runs.NoPath.IsEmpty
                ? ModText.Get(ModStrings.Scanner.Blocked)
                : NoPathSpeechFormatter.Describe(runs.NoPath);
        }

        /// <summary>
        /// Counts the copies of the current item, always. "1 of 8" says there
        /// are eight of these and this is the nearest, which is worth a word
        /// even when the answer is one, and the player can silence the element
        /// outright if they disagree.
        /// </summary>
        public static string FormatResultCount(int index, int count)
        {
            return ModText.Get(ModStrings.Common.CountOf, index, count);
        }
    }
}
