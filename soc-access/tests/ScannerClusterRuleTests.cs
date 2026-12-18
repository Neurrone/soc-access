using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scanner;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The cluster rule of clusters-plan.md and the memory that keeps a cluster whole after looting.
    /// Points stand on open ground whose only obstacles are the points' own tiles and the walls a
    /// test puts down, as a map entity's interaction tiles are its own blocked tiles.
    /// </summary>
    [TestClass]
    public sealed class ScannerClusterRuleTests
    {
        [TestMethod]
        public void CentreTakesEveryPointWithinThreeStepsAndNoFurther()
        {
            ScannerClusterPoint west = Point("west", 0, 0);
            ScannerClusterPoint middle = Point("middle", 3, 0);
            ScannerClusterPoint east = Point("east", 6, 0);
            ScannerClusterPoint far = Point("far", 10, 0);

            List<ScannerClusterShape> clusters = Build(west, middle, east, far);

            Assert.AreEqual(2, clusters.Count);
            ScannerClusterShape chain = clusters.Single(c => c.Members.Count == 3);
            Assert.AreEqual("middle", chain.Centre.Key);
            Assert.AreEqual("far", clusters.Single(c => c.Members.Count == 1).Centre.Key);
        }

        /// <summary>Two things three tiles apart in a straight line, but a wall between them makes the
        /// way round longer than three steps.</summary>
        [TestMethod]
        public void PathStepsAroundAnObstacleDecide()
        {
            HashSet<Vector2Int> wall = new HashSet<Vector2Int>();
            for (int y = -6; y <= 6; y++)
            {
                wall.Add(new Vector2Int(1, y));
            }

            List<ScannerClusterShape> clusters = Build(wall, Point("west", 0, 0), Point("east", 3, 0));

            Assert.AreEqual(2, clusters.Count);
        }

        [TestMethod]
        public void DiagonalBetweenTwoBlockedTilesIsRefused()
        {
            HashSet<Vector2Int> wall = new HashSet<Vector2Int> { new Vector2Int(1, 0), new Vector2Int(0, 1) };
            ScannerClusterPoint start = Point("start", 0, 0);

            HashSet<Vector2Int> oneStep = ScannerClusterRule.Fill(start, Walkable(wall, start), 1, null);

            Assert.IsFalse(oneStep.Contains(new Vector2Int(1, 1)));
            Assert.IsTrue(oneStep.Contains(new Vector2Int(1, -1)));
        }

        /// <summary>
        /// Everything one commander guards is one cluster centred on it, and an unguarded pile one
        /// step from a guarded one stays out of it: links never cross guarding.
        /// </summary>
        [TestMethod]
        public void GuardedThingsAreOneClusterCentredOnTheGuard()
        {
            ScannerClusterPoint army = new ScannerClusterPoint("army", 7, new Vector2Int(5, 0), null, 7);
            ScannerClusterPoint chest = Point("chest", 6, 0, guard: 7);
            ScannerClusterPoint guardedPile = Point("guarded pile", 4, 0, guard: 7);
            ScannerClusterPoint loosePile = Point("loose pile", 3, 0);

            List<ScannerClusterShape> clusters = Build(chest, loosePile, army, guardedPile);

            ScannerClusterShape guarded = clusters.Single(c => c.Guard == 7);
            Assert.AreEqual("army", guarded.Centre.Key);
            CollectionAssert.AreEquivalent(new[] { "army", "chest", "guarded pile" }, guarded.Members.Select(m => m.Key).ToArray());
            ScannerClusterShape loose = clusters.Single(c => c.Guard == ScannerClusterPoint.NoGuard);
            CollectionAssert.AreEqual(new[] { "loose pile" }, loose.Members.Select(m => m.Key).ToArray());
        }

        /// <summary>Every point lands in exactly one cluster, within three steps of its centre, and
        /// the same points give the same clusters in whatever order they come.</summary>
        [TestMethod]
        public void EveryPointIsInExactlyOneClusterWhateverTheOrder()
        {
            List<ScannerClusterPoint> points = new List<ScannerClusterPoint>();
            int[,] places = { { 0, 0 }, { 2, 1 }, { 4, 0 }, { 5, 3 }, { 7, 1 }, { 9, 4 }, { 1, 5 }, { 3, 6 }, { 12, 0 }, { 6, 6 } };
            for (int i = 0; i < places.GetLength(0); i++)
            {
                points.Add(Point("p" + i, places[i, 0], places[i, 1]));
            }

            List<ScannerClusterShape> forward = Build(points.ToArray());
            List<ScannerClusterPoint> reversed = new List<ScannerClusterPoint>(points);
            reversed.Reverse();
            List<ScannerClusterShape> backward = Build(reversed.ToArray());

            List<string> placed = forward.SelectMany(c => c.Members).Select(m => m.Key).ToList();
            CollectionAssert.AreEquivalent(points.Select(p => p.Key).ToList(), placed);
            Func<Vector2Int, bool> ground = Walkable(new HashSet<Vector2Int>(), points.ToArray());
            foreach (ScannerClusterShape cluster in forward)
            {
                HashSet<Vector2Int> reach = ScannerClusterRule.Fill(cluster.Centre, ground, ScannerClusterRule.Radius, null);
                Assert.IsTrue(cluster.Members.All(m => m.Tiles.Any(reach.Contains)), "a member beyond three steps of " + cluster.Centre.Key);
            }

            CollectionAssert.AreEqual(Describe(forward), Describe(backward));
        }

        /// <summary>The pile in the middle held the two ends together; taken, it is remembered where
        /// it stood and its tile is still walked round, so the cluster stays whole.</summary>
        [TestMethod]
        public void LootingTheCentreKeepsTheClusterWhole()
        {
            ScannerClusterMemory memory = new ScannerClusterMemory();
            ScannerClusterPoint west = Point("west", 0, 0);
            ScannerClusterPoint middle = Point("middle", 3, 0);
            ScannerClusterPoint east = Point("east", 6, 0);

            memory.Cluster("pickups", null, new[] { west, middle, east }, Walkable(new HashSet<Vector2Int>(), west, middle, east), null);
            List<ScannerClusterShape> after = memory.Cluster("pickups", null, new[] { west, east }, Walkable(new HashSet<Vector2Int>(), west, east), null);

            Assert.AreEqual(1, after.Count);
            Assert.AreEqual("middle", after[0].Centre.Key);
            CollectionAssert.AreEquivalent(new[] { "west", "middle", "east" }, after[0].Members.Select(m => m.Key).ToArray());
            // Without the memory the two ends are six steps apart.
            Assert.AreEqual(2, Build(west, east).Count);
        }

        private static ScannerClusterPoint Point(string key, int x, int y, int guard = ScannerClusterPoint.NoGuard)
        {
            return new ScannerClusterPoint(key, key.GetHashCode(), new Vector2Int(x, y), null, guard);
        }

        private static List<ScannerClusterShape> Build(params ScannerClusterPoint[] points)
        {
            return Build(new HashSet<Vector2Int>(), points);
        }

        private static List<ScannerClusterShape> Build(HashSet<Vector2Int> wall, params ScannerClusterPoint[] points)
        {
            return ScannerClusterRule.Build(points, Walkable(wall, points));
        }

        /// <summary>Open ground but for the wall and the entities' own tiles; a commander's tile, its
        /// own guard's, is ground.</summary>
        private static Func<Vector2Int, bool> Walkable(HashSet<Vector2Int> wall, params ScannerClusterPoint[] points)
        {
            HashSet<Vector2Int> blocked = new HashSet<Vector2Int>(wall);
            foreach (ScannerClusterPoint point in points)
            {
                if (!point.IsGuard)
                {
                    blocked.UnionWith(point.Tiles);
                }
            }

            return tile => !blocked.Contains(tile);
        }

        private static List<string> Describe(List<ScannerClusterShape> clusters)
        {
            return clusters
                .Select(c => c.Centre.Key + ":" + string.Join(",", c.Members.Select(m => m.Key).OrderBy(k => k, StringComparer.Ordinal)))
                .OrderBy(s => s, StringComparer.Ordinal)
                .ToList();
        }
    }
}
