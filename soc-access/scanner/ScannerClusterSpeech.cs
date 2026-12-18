using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// What a cluster sounds like (clusters-plan.md): the member landed on, read as any scanner
    /// result, then the other members by name, a name that is there more than once with its count:
    /// "Pile of Wood 5e. Nearby: Gold Mine, 2 Ancient Amber". A guarded cluster puts the guard's
    /// zone of control first, in the words the map's tile reading uses: "Within Skeleton Guards'
    /// zone of control: Pile of Stone, 3e. Nearby: Pile of Stone". A cluster of one is its member
    /// alone, unless it is guarded. The guard is not said when the member landed on is the guard
    /// itself, whose name the line has just said.
    /// </summary>
    public static class ScannerClusterSpeech
    {
        public static string Describe(string line, ScannerCluster cluster, ScannerResult landed, IReadOnlyList<ScannerResult> members)
        {
            if (cluster == null)
            {
                return line;
            }

            string guard = cluster.GuardId != ScannerClusterPoint.NoGuard
                && !string.IsNullOrWhiteSpace(cluster.GuardName)
                && !(landed != null && landed.StableReference is int && (int)landed.StableReference == cluster.GuardId)
                ? cluster.GuardName
                : null;
            string nearby = Nearby(landed, members);
            if (guard != null)
            {
                string zone = ScannerResultLabels.WithinZoneOfControl(guard);
                return nearby != null
                    ? ModText.Get(ModStrings.Scanner.ClusterInZoneOfControlNearby, zone, line, nearby)
                    : ModText.Get(ModStrings.Scanner.ClusterInZoneOfControl, zone, line);
            }

            return nearby != null ? ModText.Get(ModStrings.Scanner.ClusterNearby, line, nearby) : line;
        }

        /// <summary>The other members by name, in the order the cluster holds them, nearest first;
        /// null when there are none.</summary>
        private static string Nearby(ScannerResult landed, IReadOnlyList<ScannerResult> members)
        {
            if (members == null)
            {
                return null;
            }

            List<string> names = new List<string>();
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < members.Count; i++)
            {
                ScannerResult member = members[i];
                if (member == null || member == landed || (landed != null && member.Key == landed.Key) || string.IsNullOrWhiteSpace(member.Label))
                {
                    continue;
                }

                int count;
                if (counts.TryGetValue(member.Label, out count))
                {
                    counts[member.Label] = count + 1;
                }
                else
                {
                    counts.Add(member.Label, 1);
                    names.Add(member.Label);
                }
            }

            if (names.Count == 0)
            {
                return null;
            }

            List<string> parts = new List<string>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                int count = counts[names[i]];
                parts.Add(count > 1 ? ModText.Get(ModStrings.Scanner.ClusterMemberCount, count, names[i]) : names[i]);
            }

            return ModText.JoinListWithCommas(parts);
        }
    }
}
