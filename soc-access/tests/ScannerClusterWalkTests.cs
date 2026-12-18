using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scanner;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The Clusters subcategory and the custom slot keys walking it (clusters-plan.md, Phase 2):
    /// what the synthesizer puts beside All, which members a cluster shows, the order the slot key
    /// lands on clusters in, the Alt chord through one cluster's members, and the spoken form.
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

        [TestMethod]
        public void ClusterIsSpokenWithItsOtherMembersCounted()
        {
            ScannerResult wood = Thing(1, "Pile of Wood", 5, 0);
            ScannerResult[] members = { wood, Thing(2, "Gold Mine", 6, 0), Thing(3, "Ancient Amber", 6, 1), Thing(4, "Ancient Amber", 7, 1) };

            string plain = ScannerClusterSpeech.Describe("Pile of Wood 5e", new ScannerCluster(ScannerClusterPoint.NoGuard, null), wood, members);
            string guarded = ScannerClusterSpeech.Describe("Pile of Wood 5e", new ScannerCluster(9, "Skeleton Guards"), wood, members);
            string alone = ScannerClusterSpeech.Describe("Pile of Wood 5e", new ScannerCluster(ScannerClusterPoint.NoGuard, null), wood, new[] { wood });

            Assert.AreEqual("Pile of Wood 5e. Nearby: Gold Mine, 2 Ancient Amber", plain);
            Assert.AreEqual("Within Skeleton Guards' zone of control: Pile of Wood 5e. Nearby: Gold Mine, 2 Ancient Amber", guarded);
            Assert.AreEqual("Pile of Wood 5e", alone);
        }

        [TestMethod]
        public void GuardedClusterOfOneLeadsWithTheZoneOfControl()
        {
            ScannerResult stone = Thing(1, "Pile of Stone", 3, 0);

            string guarded = ScannerClusterSpeech.Describe("Pile of Stone, 3e", new ScannerCluster(9, "Skeleton Guards"), stone, new[] { stone });

            Assert.AreEqual("Within Skeleton Guards' zone of control: Pile of Stone, 3e", guarded);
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

        /// <summary>Every thing a point on its own tile, open ground all round, nothing guarded.</summary>
        private sealed class FakeFacts : IScannerClusterFacts
        {
            public readonly HashSet<int> Spent = new HashSet<int>();

            public bool TryGetInteractionTiles(int id, List<Vector2Int> tiles, out Vector2Int origin)
            {
                origin = Vector2Int.zero;
                return false;
            }

            public int GetGuard(int id)
            {
                return ScannerClusterPoint.NoGuard;
            }

            public string GetGuardName(int commanderId)
            {
                return null;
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
