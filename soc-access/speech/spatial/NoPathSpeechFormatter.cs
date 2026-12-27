using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Speech.Spatial
{
    /// <summary>Why no route reaches a tile, in words: what a refused move and an unreachable
    /// scanner result both say.</summary>
    public static class NoPathSpeechFormatter
    {
        public static string Describe(NoPathReport report)
        {
            if (report == null || report.IsEmpty)
            {
                return string.Empty;
            }

            List<string> sentences = new List<string>();
            if (report.Blockers.Count > 0)
            {
                List<string> names = new List<string>();
                for (int i = 0; i < report.Blockers.Count; i++)
                {
                    PathBlocker blocker = report.Blockers[i];
                    string where = SquareCoordinateFormatter.Format(blocker.Tile);
                    names.Add(string.IsNullOrWhiteSpace(blocker.Name)
                        ? ModText.Get(ModStrings.Events.PathBlockerObjectAt, where)
                        : ModText.Get(ModStrings.Events.PathBlockerAt, blocker.Name, where));
                }

                sentences.Add(ModText.Get(ModStrings.Events.PathBlockedBy, ModText.JoinList(names)));
            }

            if (report.NearestReachable.HasValue)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathNearestReachable, SquareCoordinateFormatter.Format(report.NearestReachable.Value)));
            }

            if (report.CutOffByCliffs && report.CutOffByGround)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByCliffsAndGround));
            }
            else if (report.CutOffByCliffs)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByCliffs));
            }
            else if (report.CutOffByGround)
            {
                sentences.Add(ModText.Get(ModStrings.Events.PathCutOffByGround));
            }

            return ModText.JoinList(ModStrings.Common.SentenceSeparator, sentences);
        }
    }
}
