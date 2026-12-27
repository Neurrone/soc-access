using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Speech.Spatial;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The Clusters subcategory and the custom slot keys walking it (clusters-plan.md, Phase 2):
    /// what the synthesizer puts beside All, which members a cluster shows, the order the slot key
    /// lands on clusters in, the Alt chord through one cluster's members, and the spoken form; and
    /// the look-around sweep over the same clusters (Phase 4).
    /// </summary>
    [TestClass]
    public sealed class ScannerClusterWalkTests
    {
        private const string CategoryKey = "custom:1";

        [TestMethod]
        public void ClustersSitNextToAllAndHoldEveryPointOnce()
        {
            FakeFacts facts = new FakeFacts();
            ScannerSnapshot snapshot = Snapshot(facts, Thing(1, "Wood", 2, 0), Thing(2, "Gold", 4, 0), Thing(3, "Chest", 12, 0));

            ScannerCategory category = snapshot.Categories[0];
            Assert.AreEqual(ScannerSubcategoryKeys.All, category.Subcategories[0].Key);
            Assert.AreEqual(ScannerSubcategoryKeys.Clusters, category.Subcategories[1].Key);
            List<ScannerItem> clusters = category.Subcategories[1].Items;
            Assert.AreEqual(2, clusters.Count);
            CollectionAssert.AreEquivalent(
                new[] { "1", "2", "3" },
                clusters.SelectMany(c => c.Instances).Select(r => r.Key).ToArray());
        }

        /// <summary>The wielders category has no Clusters subcategory.</summary>
        [TestMethod]
        public void WieldersHaveNoClusters()
        {
            ScannerSnapshot snapshot = new ScannerSnapshot();
            ScannerCategory wielders = snapshot.GetOrAddCategory(ScannerCategoryKeys.Wielders, () => "Wielders");
            ScannerSubcategory all = wielders.GetOrAddSubcategory(ScannerSubcategoryKeys.All, () => "All");
            all.Add(Thing(1, "Cecilia", 2, 0));
            all.Add(Thing(2, "Ivar", 3, 0));

            ScannerClusterSynthesizer.Apply(snapshot, new FakeFacts(), new ScannerClusterMemory());

            CollectionAssert.AreEqual(new[] { ScannerSubcategoryKeys.All }, wielders.Subcategories.Select(c => c.Key).ToArray());
        }

        /// <summary>A visited pile still shapes its cluster but is not offered; a cluster with
        /// nothing left worth a visit is not offered at all.</summary>
        [TestMethod]
        public void SpentMembersAreHiddenAndAnEmptyClusterIsLeftOut()
        {
            FakeFacts facts = new FakeFacts();
            facts.Spent.Add(2);
            facts.Spent.Add(3);
            ScannerSnapshot snapshot = Snapshot(facts, Thing(1, "Wood", 2, 0), Thing(2, "Gold", 4, 0), Thing(3, "Chest", 12, 0));

            List<ScannerItem> clusters = snapshot.Categories[0].Subcategories[1].Items;
            Assert.AreEqual(1, clusters.Count);
            CollectionAssert.AreEqual(new[] { "1" }, clusters[0].Instances.Select(r => r.Key).ToArray());
        }

        /// <summary>Clusters come nearest first by their nearest member, and each press selects the
        /// member nearest the cursor, counting over clusters.</summary>
        [TestMethod]
        public void SlotKeyWalksClustersByTheirNearestMember()
        {
            FakeFacts facts = new FakeFacts();
            ScannerClusterMemory memory = new ScannerClusterMemory();
            // The second cluster's centre (5,0) is nearer than the first's (0,6), but its nearest
            // member is not.
            ScannerController controller = Controller(facts, memory,
                Thing(1, "Wood", 0, 3), Thing(2, "Gold", 0, 6), Thing(3, "Ore", 0, 9),
                Thing(4, "Chest", 5, 0), Thing(5, "Amber", 6, 0));

            ScannerCommandResult first = controller.ExecuteMoveCustomCategoryEntry(CategoryKey, 1);
            ScannerCommandResult second = controller.ExecuteMoveCustomCategoryEntry(CategoryKey, 1);

            Assert.AreEqual("1", first.Result.Key);
            Assert.AreEqual(3, first.ClusterMembers.Count);
            Assert.AreEqual(1, first.ResultIndex);
            Assert.AreEqual(2, first.ResultCount);
            Assert.AreEqual("4", second.Result.Key);
            Assert.IsNotNull(second.Cluster);
        }

        /// <summary>A guarded cluster lands on its nearest member other than the guard, even with
        /// the guard nearer, and the guard is the next member.</summary>
        [TestMethod]
        public void GuardedClusterLandsPastItsGuard()
        {
            FakeFacts facts = new FakeFacts();
            facts.Guards[1] = 9;
            facts.Guards[9] = 9;
            ScannerController controller = Controller(facts, new ScannerClusterMemory(),
                Thing(9, "Undead Soldiers", 0, 2), Thing(1, "Burnt Building", 0, 3));

            ScannerCommandResult landing = controller.ExecuteMoveCustomCategoryEntry(CategoryKey, 1);

            Assert.AreEqual("1", landing.Result.Key);
            Assert.AreEqual(9, landing.Cluster.GuardId);
            Assert.AreEqual("9", landing.ClusterMembers[1].Key);
        }

        [TestMethod]
        public void AltChordStepsThroughTheCurrentClustersMembers()
        {
            FakeFacts facts = new FakeFacts();
            ScannerController controller = Controller(facts, new ScannerClusterMemory(),
                Thing(1, "Wood", 2, 0), Thing(2, "Gold", 4, 0), Thing(3, "Chest", 12, 0));

            controller.ExecuteMoveCustomCategoryEntry(CategoryKey, 1);
            ScannerCommandResult member = controller.ExecuteMoveCustomCategoryMember(CategoryKey, 1);
            ScannerCommandResult back = controller.ExecuteMoveCustomCategoryMember(CategoryKey, 1);

            Assert.AreEqual("2", member.Result.Key);
            Assert.AreEqual(2, member.ResultIndex);
            Assert.AreEqual(2, member.ResultCount);
            Assert.IsNull(member.Cluster);
            Assert.AreEqual("1", back.Result.Key);
            Assert.IsTrue(back.Wrapped);
        }

        /// <summary>With the default Cluster Announcements, a landing on a guarded cluster reads the
        /// zone, the member's name, movement cost, way, place and position, then the others, less
        /// the guard the zone has just named.</summary>
        [TestMethod]
        public void ClusterLandingReadsTheDefaultClusterAnnouncement()
        {
            ScannerResult stone = Stone(1, 56, 43);
            ScannerResult[] members = { stone, Thing(2, "Skeleton Guards", 57, 44), Stone(3, 56, 44), Thing(4, "Stone Deposit", 55, 45) };
            ScannerCommandResult landing = Landing(stone, new ScannerCluster(2, "Skeleton Guards"), members);

            string text = landing.ToSpeechRequest(SpeechContext).Text;

            Assert.AreEqual(
                "Within Skeleton Guards' zone of control: Pile of Stone. Nearby: Pile of Stone, Stone Deposit. Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31",
                text);
        }

        /// <summary>A route the cluster's own guard blocks is not called blocked again after the
        /// zone of control has named the guard; another army in the way still is, even one of
        /// the same name.</summary>
        [TestMethod]
        public void ClusterLandingDropsBlockedByItsOwnGuard()
        {
            ScannerResult stone = Stone(1, 56, 43);
            ScannerResult[] members = { stone, Stone(3, 56, 44) };
            ScannerCommandResult byGuard = Landing(stone, new ScannerCluster(2, "Skeleton Guards"), members);
            byGuard.Directions = new ScannerDirections(Steps(), ScannerFixtures.BlockedByArmy("Skeleton Guards", 2));
            ScannerCommandResult byOther = Landing(stone, new ScannerCluster(2, "Skeleton Guards"), members);
            byOther.Directions = new ScannerDirections(Steps(), ScannerFixtures.BlockedByArmy("Skeleton Guards", 7));
            List<IReadOnlyList<ScannerDirectionStep>> seen = new List<IReadOnlyList<ScannerDirectionStep>>();

            byGuard.ToSpeechRequest((r, d, i, c, n) => { seen.Add(d); return SpeechContext(r, d, i, c, n); });
            byOther.ToSpeechRequest((r, d, i, c, n) => { seen.Add(d); return SpeechContext(r, d, i, c, n); });

            Assert.IsNull(((ScannerDirections)seen[0]).NoPath);
            Assert.AreEqual(Steps().Length, seen[0].Count);
            Assert.IsNotNull(((ScannerDirections)seen[1]).NoPath);
        }

        /// <summary>A part turned off takes its joining punctuation with it; a repeated name is
        /// counted; with the zone off, Nearby names the guard the category does not hold.</summary>
        [TestMethod]
        public void ClusterPartTurnedOffLeavesNoStrayPunctuation()
        {
            ScannerResult stone = Stone(1, 56, 43);
            ScannerResult[] members = { stone, Stone(3, 56, 44), Stone(5, 55, 44) };
            List<AnnouncementPart> parts = SpeechContext(stone, Steps(), 1, 31, false).BuildParts();
            ScannerCluster guarded = new ScannerCluster(9, "Skeleton Guards");

            string zoneOff = Describe(parts, guarded, stone, members, ScannerAnnouncementDefinitions.ClusterKeys.ZoneOfControl);
            string nearbyOff = Describe(parts, guarded, stone, members, ScannerAnnouncementDefinitions.ClusterKeys.Nearby);
            string alone = Describe(parts, new ScannerCluster(ScannerClusterPoint.NoGuard, null), stone, new[] { stone }, null);

            Assert.AreEqual("Pile of Stone. Nearby: Skeleton Guards, 2 Pile of Stone. Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31", zoneOff);
            Assert.AreEqual("Within Skeleton Guards' zone of control: Pile of Stone, Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31", nearbyOff);
            Assert.AreEqual("Pile of Stone, Movement cost: 2.21, 1n, 3e, 56, 43, 1 of 31", alone);
        }

        /// <summary>The Alt chord reads a member as the scanner reads any result: owner, status
        /// and route included, no zone and no Nearby.</summary>
        [TestMethod]
        public void MemberStepReadsTheScannerResult()
        {
            FakeFacts facts = new FakeFacts();
            ScannerController controller = Controller(facts, new ScannerClusterMemory(),
                Stone(1, 2, 0), Stone(2, 4, 0), Thing(3, "Chest", 12, 0));

            ScannerCommandResult landing = controller.ExecuteMoveCustomCategoryEntry(CategoryKey, 1);
            ScannerCommandResult member = controller.ExecuteMoveCustomCategoryMember(CategoryKey, 1);
            string landed = landing.ToSpeechRequest(SpeechContext).Text;
            string stepped = member.ToSpeechRequest(SpeechContext).Text;

            StringAssert.Contains(landed, "Nearby: Pile of Stone");
            Assert.AreEqual(
                "Pile of Stone, Neutral, Unvisited, reachable, 1n, 3e, 56, 43, 2 of 2",
                stepped);
        }

        /// <summary>A looted thing that was blocking a tile stops blocking it in a slot once the
        /// slot is edited; another scope's tiles are its own.</summary>
        [TestMethod]
        public void EditingTheSlotDropsItsRememberedBlockedTiles()
        {
            ScannerClusterMemory memory = new ScannerClusterMemory();
            Vector2Int tile = new Vector2Int(4, 0);
            ScannerClusterPoint pile = new ScannerClusterPoint("1", 1, tile, new[] { tile }, ScannerClusterPoint.NoGuard);
            Func<Vector2Int, bool> walkable = t => t != tile;
            memory.Recall(CategoryKey, "wood,gold", new[] { pile }, walkable);
            memory.Recall("pickups", null, new[] { pile }, walkable);

            memory.Recall(CategoryKey, "wood", new ScannerClusterPoint[0], t => true);

            Assert.IsFalse(memory.WasBlocked(CategoryKey, tile));
            Assert.AreEqual(0, memory.Count(CategoryKey));
            Assert.IsTrue(memory.WasBlocked("pickups", tile));
        }

        /// <summary>The sweep reads the clusters clockwise from north by the bearing to the member
        /// each lands on, the nearer first on one bearing.</summary>
        [TestMethod]
        public void SweepReadsClustersClockwiseFromNorthNearestFirst()
        {
            ScannerController controller = SweepController(() => Vector2Int.zero, SweepThings());

            List<ScannerCommandResult> lines = controller.ExecuteSweep(15);

            CollectionAssert.AreEqual(
                new[] { "Wood", "Chest", "Gold", "Stone", "Camp" },
                lines.Select(l => l.Result.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "1", "2" }, lines[0].ClusterMembers.Select(r => r.Key).ToArray());
            Assert.IsTrue(lines.All(l => l.Cluster != null));
        }

        /// <summary>After a sweep the item keys walk its clusters in the order it spoke them, from the
        /// first, however the cursor has moved since, and the instance keys a cluster's members.</summary>
        [TestMethod]
        public void ItemKeysWalkTheSweepsFrozenOrder()
        {
            Vector2Int cursor = Vector2Int.zero;
            ScannerController controller = SweepController(() => cursor, SweepThings());
            controller.ExecuteSweep(15);
            cursor = new Vector2Int(20, 20);

            ScannerCommandResult member = controller.ExecuteMoveInstance(1);
            ScannerCommandResult second = controller.ExecuteMoveItem(1);
            ScannerCommandResult third = controller.ExecuteMoveItem(1);
            ScannerCommandResult back = controller.ExecuteMoveItem(-1);

            Assert.AreEqual("Ore", member.Result.Label);
            Assert.IsNull(member.Cluster);
            Assert.AreEqual("Chest", second.Result.Label);
            Assert.IsNotNull(second.Cluster);
            Assert.AreEqual("Gold", third.Result.Label);
            Assert.AreEqual("Chest", back.Result.Label);
            Assert.AreEqual(Vector2Int.zero, back.Origin);
        }

        /// <summary>Each sweep line is the line the item keys land on that cluster with, the first
        /// led by the scope's path.</summary>
        [TestMethod]
        public void SweepLinesAreTheClusterLandingLines()
        {
            ScannerController controller = SweepController(() => Vector2Int.zero, SweepThings());

            List<string> lines = controller.ExecuteSweep(15).Select(l => l.ToSpeechRequest(SpeechContext).Text).ToList();
            string second = controller.ExecuteMoveItem(1).ToSpeechRequest(SpeechContext).Text;
            string first = controller.ExecuteMoveItem(-1).ToSpeechRequest(SpeechContext).Text;

            Assert.AreEqual(5, lines.Count);
            Assert.AreEqual("Look around, Clusters. " + first, lines[0]);
            StringAssert.Contains(first, "Nearby: Ore");
            Assert.AreEqual(second, lines[1]);
        }

        /// <summary>Two piles of wood north, one of them with ore beside it two steps on; a chest
        /// further north on the same bearing; gold east; stone south-west; a camp west-north-west.</summary>
        private static ScannerResult[] SweepThings()
        {
            return new[]
            {
                Thing(1, "Wood", 0, 4), Thing(2, "Ore", 1, 6), Thing(3, "Chest", 0, 12),
                Thing(4, "Gold", 6, 0), Thing(5, "Stone", -7, -7), Thing(6, "Camp", -6, 1)
            };
        }

        private static ScannerController SweepController(Func<Vector2Int> cursor, params ScannerResult[] things)
        {
            FakeFacts facts = new FakeFacts();
            ScannerClusterMemory memory = new ScannerClusterMemory();
            return new ScannerController(
                _ =>
                {
                    ScannerSnapshot snapshot = new ScannerSnapshot();
                    ScannerSubcategory all = snapshot.GetOrAddCategory("pickups", () => "Pickups")
                        .GetOrAddSubcategory(ScannerSubcategoryKeys.All, () => "All");
                    foreach (ScannerResult thing in things)
                    {
                        all.Add(Copy(thing));
                    }

                    return snapshot;
                },
                cursor,
                (result, hint) => ScannerResultRefresh.Valid(result.Position),
                _ => true,
                SpeechContext,
                ScannerDirectionMode.Square,
                null,
                snapshot => ScannerClusterSynthesizer.Apply(snapshot, facts, memory));
        }

        private static string Describe(
            List<AnnouncementPart> parts,
            ScannerCluster cluster,
            ScannerResult landed,
            IReadOnlyList<ScannerResult> members,
            string offKey)
        {
            return ScannerClusterSpeech.Describe(
                parts,
                cluster,
                landed,
                members,
                null,
                (group, element) => element.Key != offKey && element.DefaultEnabled,
                null);
        }

        private static ScannerCommandResult Landing(ScannerResult result, ScannerCluster cluster, IReadOnlyList<ScannerResult> members)
        {
            return new ScannerCommandResult(ScannerCommandStatus.Result)
            {
                Result = result,
                ResultIndex = 1,
                ResultCount = 31,
                Directions = Steps(),
                Cluster = cluster,
                ClusterMembers = members
            };
        }

        private static ScannerDirectionStep[] Steps()
        {
            return new[] { new ScannerDirectionStep(1, ScannerDirection.North), new ScannerDirectionStep(3, ScannerDirection.East) };
        }

        private static ScannerResult Stone(int id, int x, int y)
        {
            ScannerResult stone = Thing(id, "Pile of Stone", x, y);
            stone.Relationship = ScannerResultRelationship.Neutral;
            stone.Unvisited = true;
            return stone;
        }

        /// <summary>An adventure-map reading of every result with fixed route and place, so the
        /// expected lines do not depend on where the test puts things.</summary>
        private static ScannerSpeechContext SpeechContext(ScannerResult result, IReadOnlyList<ScannerDirectionStep> directions, int index, int count, bool includeItemName)
        {
            return new FixedSpeechContext(result, index, count, includeItemName);
        }

        private sealed class FixedSpeechContext : ScannerSpeechContext
        {
            public FixedSpeechContext(ScannerResult result, int index, int count, bool includeItemName)
                : base(
                    result,
                    AdventureMapAnnouncementDefinitions.ScannerContent,
                    new[]
                    {
                        new AnnouncementPart(AdventureMapAnnouncementDefinitions.TileKeys.ReachabilityOrRoutePreview, "reachable"),
                        new AnnouncementPart(AdventureMapAnnouncementDefinitions.TileKeys.MovementCost, "Movement cost: 2.21")
                    },
                    () => "56, 43",
                    Steps(),
                    index,
                    count,
                    includeItemName)
            {
            }
        }

        /// <summary>The gold between the two piles of wood held them together while the slot
        /// selected it; once the slot is edited to wood alone, the gold is forgotten and the piles
        /// six steps apart are two clusters.</summary>
        [TestMethod]
        public void EditingTheSlotClustersWhatItMatchesNow()
        {
            FakeFacts facts = new FakeFacts();
            ScannerClusterMemory memory = new ScannerClusterMemory();
            ScannerCustomCategory slot = new ScannerCustomCategory("Explorer");
            slot.SetSelector("things", "wood", true);
            slot.SetSelector("things", "gold", true);
            ScannerCustomSlots slots = new ScannerCustomSlots();
            slots.Set(0, slot);

            Assert.AreEqual(1, CustomClusters(facts, memory, slots).Count);
            slot.SetSelector("things", "gold", false);
            List<ScannerItem> after = CustomClusters(facts, memory, slots);

            Assert.AreEqual(2, after.Count);
            CollectionAssert.AreEquivalent(new[] { "1", "3" }, after.SelectMany(c => c.Instances).Select(r => r.Key).ToArray());
        }

        private static List<ScannerItem> CustomClusters(FakeFacts facts, ScannerClusterMemory memory, ScannerCustomSlots slots)
        {
            ScannerSnapshot snapshot = new ScannerSnapshot();
            ScannerCategory things = snapshot.GetOrAddCategory("things", () => "Things");
            things.GetOrAddSubcategory("wood", () => "Wood").Add(Thing(1, "Wood", 0, 0));
            things.GetOrAddSubcategory("gold", () => "Gold").Add(Thing(2, "Gold", 3, 0));
            things.GetOrAddSubcategory("wood", () => "Wood").Add(Thing(3, "Wood", 6, 0));
            ScannerCustomCategorySynthesizer.Apply(snapshot, slots);
            ScannerClusterSynthesizer.Apply(snapshot, facts, memory);
            ScannerCategory custom = snapshot.Categories.First(c => c.Key == CategoryKey);
            return custom.Subcategories.First(c => c.Key == ScannerSubcategoryKeys.Clusters).Items;
        }

        private static ScannerController Controller(FakeFacts facts, ScannerClusterMemory memory, params ScannerResult[] things)
        {
            return ScannerFixtures.Controller(
                _ => Snapshot(facts, memory, things.Select(Copy).ToArray()),
                () => Vector2Int.zero,
                (ScannerResult result) => true);
        }

        private static ScannerSnapshot Snapshot(FakeFacts facts, params ScannerResult[] things)
        {
            return Snapshot(facts, new ScannerClusterMemory(), things);
        }

        private static ScannerSnapshot Snapshot(FakeFacts facts, ScannerClusterMemory memory, params ScannerResult[] things)
        {
            ScannerSnapshot snapshot = new ScannerSnapshot();
            ScannerCategory category = snapshot.GetOrAddCategory(CategoryKey, () => "Explorer");
            category.IsCustom = true;
            ScannerSubcategory all = category.GetOrAddSubcategory(ScannerSubcategoryKeys.All, () => "All");
            foreach (ScannerResult thing in things)
            {
                all.Add(thing);
            }

            return ScannerClusterSynthesizer.Apply(snapshot, facts, memory);
        }

        private static ScannerResult Thing(int id, string label, int x, int y)
        {
            return new ScannerResult(id.ToString(), label, new Vector2Int(x, y)) { StableReference = id };
        }

        private static ScannerResult Copy(ScannerResult result)
        {
            return result.Clone();
        }

        /// <summary>Every thing a point on its own tile, open ground all round, guarded only as
        /// <see cref="Guards"/> says.</summary>
        private sealed class FakeFacts : IScannerClusterFacts
        {
            public readonly HashSet<int> Spent = new HashSet<int>();
            public readonly Dictionary<int, int> Guards = new Dictionary<int, int>();

            public bool TryGetInteractionTiles(int id, List<Vector2Int> tiles, out Vector2Int origin)
            {
                origin = Vector2Int.zero;
                return false;
            }

            public int GetGuard(int id)
            {
                int guard;
                return Guards.TryGetValue(id, out guard) ? guard : ScannerClusterPoint.NoGuard;
            }

            public string GetGuardName(int commanderId)
            {
                return Guards.ContainsValue(commanderId) ? "Guard " + commanderId : null;
            }

            public bool IsWalkable(Vector2Int tile)
            {
                return true;
            }

            public bool IsRelevant(int id)
            {
                return !Spent.Contains(id);
            }
        }
    }
}
