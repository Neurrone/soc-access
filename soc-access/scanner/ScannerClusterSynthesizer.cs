using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Localization;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// Puts a Clusters subcategory beside All in every category that holds points except wielders,
    /// and in every custom category (clusters-plan.md, Scanner integration). Its items are the clusters of what
    /// All holds and its instances their members, so the item cycle steps from cluster to cluster
    /// and the instance cycle through one cluster's members, and the jump, the bearing and the
    /// return keys act on the member as on any result.
    ///
    /// The members are All's own result objects, shared as a custom category shares them, so the
    /// scanner's pruning and re-querying by key keeps the two in step. A cluster shows only the
    /// members still worth the selected wielder's visit and is left out when none is; the gone and
    /// the spent still shape it. What is not a point (terrain, a zone of control, unexplored ground)
    /// is a cluster of its own, so a custom category's slot key still reaches it.
    ///
    /// Run when the scanner builds a snapshot, never per frame.
    /// </summary>
    public static class ScannerClusterSynthesizer
    {
        private const string ClusterItemPrefix = "cluster:";
        private const string SingleItemPrefix = "single:";

        public static ScannerSnapshot Apply(ScannerSnapshot snapshot, IScannerClusterFacts facts, ScannerClusterMemory memory)
        {
            if (snapshot == null || facts == null || memory == null)
            {
                return snapshot;
            }

            Dictionary<string, HashSet<Vector2Int>> fills = new Dictionary<string, HashSet<Vector2Int>>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Categories.Count; i++)
            {
                ScannerCategory category = snapshot.Categories[i];
                ScannerCategory captured = category;
                ScannerContribution.Run(
                    "clusters " + category.Key,
                    () => AddClusters(captured, facts, memory, fills));
            }

            return snapshot;
        }

        private static void AddClusters(
            ScannerCategory category,
            IScannerClusterFacts facts,
            ScannerClusterMemory memory,
            Dictionary<string, HashSet<Vector2Int>> fills)
        {
            // Wielders move and are not collected on one trip, so the wielders category has no
            // Clusters; a custom category holding wielders still clusters them with the rest.
            if (category.Key == ScannerCategoryKeys.Wielders)
            {
                return;
            }

            int allIndex = category.Subcategories.FindIndex(s => s.Key == ScannerSubcategoryKeys.All);
            if (allIndex < 0)
            {
                return;
            }

            Dictionary<string, ScannerResult> results = new Dictionary<string, ScannerResult>(StringComparer.Ordinal);
            List<ScannerClusterPoint> points = new List<ScannerClusterPoint>();
            List<ScannerResult> others = new List<ScannerResult>();
            foreach (ScannerResult result in category.Subcategories[allIndex].AllResults)
            {
                if (result == null || results.ContainsKey(result.Key))
                {
                    continue;
                }

                results.Add(result.Key, result);
                ScannerClusterPoint point;
                if (ScannerClusterPoint.TryFrom(result, facts, out point))
                {
                    points.Add(point);
                }
                else
                {
                    others.Add(result);
                }
            }

            if (points.Count == 0 && !category.IsCustom)
            {
                return;
            }

            ScannerSubcategory clusters = new ScannerSubcategory(
                ScannerSubcategoryKeys.Clusters,
                () => ModText.Get(ModStrings.Scanner.Clusters));
            category.Subcategories.Insert(allIndex + 1, clusters);

            List<ScannerClusterShape> shapes = memory.Cluster(category.Key, category.MembershipStamp, points, facts.IsWalkable, fills);
            for (int s = 0; s < shapes.Count; s++)
            {
                ScannerClusterShape shape = shapes[s];
                ScannerItem item = null;
                for (int m = 0; m < shape.Members.Count; m++)
                {
                    ScannerClusterPoint member = shape.Members[m];
                    ScannerResult result;
                    if (!results.TryGetValue(member.Key, out result) || !facts.IsRelevant(member.Id))
                    {
                        continue;
                    }

                    if (item == null)
                    {
                        item = clusters.GetOrAddItem(ClusterItemPrefix + shape.Centre.Key);
                        item.Cluster = new ScannerCluster(
                            shape.Guard,
                            shape.Guard != ScannerClusterPoint.NoGuard ? facts.GetGuardName(shape.Guard) : null);
                    }

                    item.Instances.Add(result);
                }
            }

            for (int o = 0; o < others.Count; o++)
            {
                ScannerItem item = clusters.GetOrAddItem(SingleItemPrefix + others[o].Key);
                item.Cluster = new ScannerCluster(ScannerClusterPoint.NoGuard, null);
                item.Instances.Add(others[o]);
            }
        }
    }
}
