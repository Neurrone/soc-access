using System;
using System.Collections.Generic;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// THE CLUSTER RULE (clusters-plan.md, Decisions): centred clusters at a radius of 3 path steps.
    ///
    /// Steps are counted by a flood fill from a point's interaction tiles, 8 directions, through
    /// walkable tiles only, refusing a diagonal step between two blocked tiles as the game's
    /// pathfinder does. The fill may step ONTO another point's tile, which is blocked, but not on
    /// through it. Two points link when one reaches the other within the radius and both have the
    /// same guard. Everything one commander guards is one cluster, centred on the commander where it
    /// is a point. The unguarded rest is split greedily: the point that reaches the most points not
    /// yet placed becomes a centre and takes them all, until every point is in exactly one cluster.
    ///
    /// Ties are broken by position (row, then column) and then by key, over points sorted that way
    /// first, so the same points give the same clusters in whatever order they come.
    /// </summary>
    public static class ScannerClusterRule
    {
        public const int Radius = 3;

        private static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1),
            new Vector2Int(-1, 0), new Vector2Int(1, 0),
            new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1)
        };

        public static List<ScannerClusterShape> Build(IReadOnlyList<ScannerClusterPoint> points, Func<Vector2Int, bool> walkable)
        {
            return Build(points, walkable, Radius, null);
        }

        /// <summary>
        /// <paramref name="fills"/>, where given, keeps each point's fill by its key for the next call
        /// over the same walkable tiles: a fill depends on the point's tiles and the ground, not on
        /// which other points are being clustered, so one snapshot clusters every category over the
        /// fills of the first.
        /// </summary>
        public static List<ScannerClusterShape> Build(
            IReadOnlyList<ScannerClusterPoint> points,
            Func<Vector2Int, bool> walkable,
            int radius,
            Dictionary<string, HashSet<Vector2Int>> fills)
        {
            List<ScannerClusterShape> clusters = new List<ScannerClusterShape>();
            if (points == null || points.Count == 0 || walkable == null)
            {
                return clusters;
            }

            List<ScannerClusterPoint> sorted = new List<ScannerClusterPoint>(points);
            sorted.Sort(CompareTieKey);
            int count = sorted.Count;

            Dictionary<Vector2Int, List<int>> owners = new Dictionary<Vector2Int, List<int>>();
            for (int i = 0; i < count; i++)
            {
                IReadOnlyList<Vector2Int> tiles = sorted[i].Tiles;
                for (int t = 0; t < tiles.Count; t++)
                {
                    List<int> owned;
                    if (!owners.TryGetValue(tiles[t], out owned))
                    {
                        owned = new List<int>();
                        owners.Add(tiles[t], owned);
                    }

                    if (!owned.Contains(i))
                    {
                        owned.Add(i);
                    }
                }
            }

            List<HashSet<int>> near = new List<HashSet<int>>(count);
            for (int i = 0; i < count; i++)
            {
                HashSet<int> reached = new HashSet<int>();
                foreach (Vector2Int tile in Fill(sorted[i], walkable, radius, fills))
                {
                    List<int> owned;
                    if (!owners.TryGetValue(tile, out owned))
                    {
                        continue;
                    }

                    for (int k = 0; k < owned.Count; k++)
                    {
                        int j = owned[k];
                        if (j != i && sorted[j].Guard == sorted[i].Guard)
                        {
                            reached.Add(j);
                        }
                    }
                }

                near.Add(reached);
            }

            bool[] placed = new bool[count];

            // Everything one commander guards is one cluster, the commander its centre where it is
            // one of the points, else the first guarded point by the tie order.
            List<int> guards = new List<int>();
            Dictionary<int, List<int>> guarded = new Dictionary<int, List<int>>();
            for (int i = 0; i < count; i++)
            {
                int guard = sorted[i].Guard;
                if (guard == ScannerClusterPoint.NoGuard)
                {
                    continue;
                }

                List<int> members;
                if (!guarded.TryGetValue(guard, out members))
                {
                    members = new List<int>();
                    guarded.Add(guard, members);
                    guards.Add(guard);
                }

                members.Add(i);
            }

            for (int g = 0; g < guards.Count; g++)
            {
                List<int> members = guarded[guards[g]];
                int centre = members[0];
                for (int m = 0; m < members.Count; m++)
                {
                    if (sorted[members[m]].IsGuard)
                    {
                        centre = members[m];
                        break;
                    }
                }

                clusters.Add(Shape(sorted, centre, members, guards[g]));
                for (int m = 0; m < members.Count; m++)
                {
                    placed[members[m]] = true;
                }
            }

            // The unguarded rest, greedily: the point reaching the most unplaced points is a centre.
            while (true)
            {
                int best = -1;
                int bestReach = -1;
                for (int i = 0; i < count; i++)
                {
                    if (placed[i])
                    {
                        continue;
                    }

                    int reach = 0;
                    foreach (int j in near[i])
                    {
                        if (!placed[j])
                        {
                            reach++;
                        }
                    }

                    // Strictly more, so the first point in tie order keeps a tie.
                    if (reach > bestReach)
                    {
                        best = i;
                        bestReach = reach;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                List<int> members = new List<int> { best };
                for (int j = 0; j < count; j++)
                {
                    if (!placed[j] && j != best && near[best].Contains(j))
                    {
                        members.Add(j);
                    }
                }

                clusters.Add(Shape(sorted, best, members, ScannerClusterPoint.NoGuard));
                for (int m = 0; m < members.Count; m++)
                {
                    placed[members[m]] = true;
                }
            }

            return clusters;
        }

        /// <summary>
        /// Every tile the fill from a point's interaction tiles touches within the radius: its own
        /// tiles, the walkable tiles it crosses, and the blocked tiles it steps onto and stops at.
        /// </summary>
        public static HashSet<Vector2Int> Fill(
            ScannerClusterPoint point,
            Func<Vector2Int, bool> walkable,
            int radius,
            Dictionary<string, HashSet<Vector2Int>> fills)
        {
            HashSet<Vector2Int> touched;
            if (fills != null && fills.TryGetValue(point.Key, out touched))
            {
                return touched;
            }

            touched = new HashSet<Vector2Int>();
            HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
            List<Vector2Int> frontier = new List<Vector2Int>();
            for (int t = 0; t < point.Tiles.Count; t++)
            {
                if (seen.Add(point.Tiles[t]))
                {
                    touched.Add(point.Tiles[t]);
                    frontier.Add(point.Tiles[t]);
                }
            }

            for (int step = 1; step <= radius && frontier.Count > 0; step++)
            {
                List<Vector2Int> next = new List<Vector2Int>();
                for (int f = 0; f < frontier.Count; f++)
                {
                    Vector2Int from = frontier[f];
                    for (int n = 0; n < Neighbours.Length; n++)
                    {
                        Vector2Int offset = Neighbours[n];
                        Vector2Int to = from + offset;
                        if (seen.Contains(to))
                        {
                            continue;
                        }

                        if (offset.x != 0
                            && offset.y != 0
                            && !walkable(new Vector2Int(to.x, from.y))
                            && !walkable(new Vector2Int(from.x, to.y)))
                        {
                            continue;
                        }

                        touched.Add(to);
                        if (walkable(to))
                        {
                            seen.Add(to);
                            next.Add(to);
                        }
                    }
                }

                frontier = next;
            }

            if (fills != null)
            {
                fills[point.Key] = touched;
            }

            return touched;
        }

        private static ScannerClusterShape Shape(List<ScannerClusterPoint> sorted, int centre, List<int> members, int guard)
        {
            List<ScannerClusterPoint> ordered = new List<ScannerClusterPoint> { sorted[centre] };
            for (int m = 0; m < members.Count; m++)
            {
                if (members[m] != centre)
                {
                    ordered.Add(sorted[members[m]]);
                }
            }

            return new ScannerClusterShape(sorted[centre], ordered, guard);
        }

        private static int CompareTieKey(ScannerClusterPoint left, ScannerClusterPoint right)
        {
            int compared = left.Position.y.CompareTo(right.Position.y);
            if (compared != 0)
            {
                return compared;
            }

            compared = left.Position.x.CompareTo(right.Position.x);
            return compared != 0 ? compared : string.CompareOrdinal(left.Key, right.Key);
        }
    }
}
