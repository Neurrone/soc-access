using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// What a cluster sounds like (clusters-plan.md), in the player's Cluster Announcements: the
    /// guard's zone of control in the words the map's tile reading uses, the member landed on from
    /// the facts its scanner result line is made of, and the other members by name, a name that is
    /// there more than once with its count: "Within Skeleton Guards' zone of control: Pile of Stone.
    /// Nearby: Gold Mine, 2 Ancient Amber. 3e". The zone is not said when the cluster is unguarded
    /// or the member landed on is the guard itself, whose name the line has just said; Nearby not
    /// for a cluster of one. The zone joins what follows it with a colon and Nearby starts a
    /// sentence of its own, so a part turned off leaves no punctuation behind. Nearby leaves the
    /// guard out when the zone has just named it, and names it when the zone part is turned off,
    /// whether or not the category holds the guard, so turning the zone off never hides it.
    /// </summary>
    public static class ScannerClusterSpeech
    {
        public static string Describe(IEnumerable<AnnouncementPart> parts, ScannerCluster cluster, ScannerResult landed, IReadOnlyList<ScannerResult> members)
        {
            return Describe(
                parts,
                cluster,
                landed,
                members,
                ModSettings.GetAnnouncementOrder,
                ModSettings.GetAnnouncementElementEnabled,
                ModSettings.GetAnnouncementElementSuffix);
        }

        public static string Describe(
            IEnumerable<AnnouncementPart> parts,
            ScannerCluster cluster,
            ScannerResult landed,
            IReadOnlyList<ScannerResult> members,
            Func<AnnouncementGroupDefinition, IReadOnlyList<string>> getOrder,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> isEnabled,
            Func<AnnouncementGroupDefinition, AnnouncementElementDefinition, bool> includeSuffix)
        {
            List<AnnouncementPart> all = parts != null ? new List<AnnouncementPart>(parts) : new List<AnnouncementPart>();
            string guard = NamesGuard(cluster, landed) ? cluster.GuardName : null;
            if (guard != null)
            {
                all.Add(new AnnouncementPart(ScannerAnnouncementDefinitions.ClusterKeys.ZoneOfControl, ScannerResultLabels.WithinZoneOfControl(guard)));
            }

            bool zoneSaid = guard != null
                && isEnabled(ScannerAnnouncementDefinitions.Cluster, ScannerAnnouncementDefinitions.Cluster.GetElement(ScannerAnnouncementDefinitions.ClusterKeys.ZoneOfControl));
            string nearby = Nearby(landed, members, cluster, guard, zoneSaid);
            if (nearby != null)
            {
                all.Add(new AnnouncementPart(ScannerAnnouncementDefinitions.ClusterKeys.Nearby, ModText.Get(ModStrings.Scanner.ClusterNearby, nearby)));
            }

            List<ConfigurableAnnouncementComposer.RenderedPart> rendered = ConfigurableAnnouncementComposer.Select(
                ScannerAnnouncementDefinitions.Cluster, all, getOrder, isEnabled, includeSuffix);
            if (rendered.Count == 0)
            {
                return string.Empty;
            }

            string composed = rendered[0].Text;
            for (int i = 1; i < rendered.Count; i++)
            {
                ConfigurableAnnouncementComposer.RenderedPart previous = rendered[i - 1];
                ConfigurableAnnouncementComposer.RenderedPart part = rendered[i];
                if (part.Key == ScannerAnnouncementDefinitions.ClusterKeys.Nearby
                    || previous.Key == ScannerAnnouncementDefinitions.ClusterKeys.Nearby)
                {
                    composed = ModText.Get(ModStrings.Common.SentenceSeparator, composed, part.Text);
                }
                else if (previous.Key == ScannerAnnouncementDefinitions.ClusterKeys.ZoneOfControl)
                {
                    composed = ModText.Get(ModStrings.Scanner.ClusterInZoneOfControl, composed, part.Text);
                }
                else
                {
                    composed = ConfigurableAnnouncementComposer.Join(previous, composed, part.Text);
                }
            }

            return composed;
        }

        /// <summary>Whether a landing on <paramref name="landed"/> names the cluster's guard: the
        /// cluster is guarded and the member is not the guard itself.</summary>
        public static bool NamesGuard(ScannerCluster cluster, ScannerResult landed)
        {
            return cluster != null
                && cluster.GuardId != ScannerClusterPoint.NoGuard
                && !string.IsNullOrWhiteSpace(cluster.GuardName)
                && !(landed != null && landed.StableReference is int && (int)landed.StableReference == cluster.GuardId);
        }

        /// <summary>Whether the line read for a landing on <paramref name="landed"/> opens with the
        /// guard's zone of control, in the player's Cluster Announcements.</summary>
        public static bool SaysZone(ScannerCluster cluster, ScannerResult landed)
        {
            return NamesGuard(cluster, landed)
                && ModSettings.GetAnnouncementElementEnabled(
                    ScannerAnnouncementDefinitions.Cluster,
                    ScannerAnnouncementDefinitions.Cluster.GetElement(ScannerAnnouncementDefinitions.ClusterKeys.ZoneOfControl));
        }

        /// <summary>The other members by name, in the order the cluster holds them, nearest first;
        /// null when there are none. The guard (<paramref name="guard"/>, null when none is said) is
        /// left out when the zone has named it, and named first when the zone part is off and the
        /// category does not hold it.</summary>
        private static string Nearby(ScannerResult landed, IReadOnlyList<ScannerResult> members, ScannerCluster cluster, string guard, bool zoneSaid)
        {
            List<string> names = new List<string>();
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            bool guardIsMember = false;
            for (int i = 0; members != null && i < members.Count; i++)
            {
                ScannerResult member = members[i];
                if (member == null || member == landed || (landed != null && member.Key == landed.Key) || string.IsNullOrWhiteSpace(member.Label))
                {
                    continue;
                }

                if (guard != null && member.StableReference is int && (int)member.StableReference == cluster.GuardId)
                {
                    guardIsMember = true;
                    if (zoneSaid)
                    {
                        continue;
                    }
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

            if (guard != null && !zoneSaid && !guardIsMember)
            {
                counts.Add(guard, 1);
                names.Insert(0, guard);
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
