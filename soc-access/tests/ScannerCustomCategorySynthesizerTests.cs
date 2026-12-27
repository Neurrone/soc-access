using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Scanner;
using UnityEngine;
using static SongsOfConquestAccess.Tests.ScannerFixtures;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class ScannerCustomCategorySynthesizerTests
    {
        [TestMethod]
        public void ASelectorHoldsExactlyTheSubcategoryItNames()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory definition = new ScannerCustomCategory("Scouting");
            definition.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.Unvisited, selected: true);

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));

            ScannerCategory custom = snapshot.Categories[0];
            Assert.AreEqual("Scouting", custom.Label);
            Assert.AreEqual(2, custom.Subcategories.Count);
            Assert.AreEqual("Pickups, Unvisited", custom.Subcategories[1].Label);
            CollectionAssert.AreEquivalent(
                new[] { "pickup:chest" },
                Keys(custom.Subcategories[1]));
        }

        [TestMethod]
        public void ACategoryLimitedToWhatIsReachableLeavesTheRestOut()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory near = new ScannerCustomCategory("Near");
            near.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.All, selected: true);
            near.AddKeyword("grass");
            near.SetReachableOnly(true);
            ScannerCustomCategory everywhere = new ScannerCustomCategory("Everywhere");
            everywhere.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.All, selected: true);

            ScannerCustomCategorySynthesizer.Apply(
                snapshot,
                Slots(near, everywhere),
                result => result.Key == "pickup:chest" || result.Key == "wielder:grasshopper");

            CollectionAssert.AreEquivalent(new[] { "pickup:chest", "wielder:grasshopper" }, Keys(snapshot.Categories[0].Subcategories[0]));
            CollectionAssert.AreEquivalent(new[] { "pickup:chest", "pickup:crate" }, Keys(snapshot.Categories[1].Subcategories[0]));
        }

        [TestMethod]
        public void CustomCategoriesLeadTheCycle()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            string firstRealCategory = snapshot.Categories[0].Key;

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(
                new ScannerCustomCategory("First"),
                new ScannerCustomCategory("Second")));

            Assert.AreEqual("First", snapshot.Categories[0].Label);
            Assert.AreEqual("Second", snapshot.Categories[1].Label);
            Assert.IsTrue(snapshot.Categories[0].IsCustom);
            Assert.AreEqual(firstRealCategory, snapshot.Categories[2].Key);
        }

        [TestMethod]
        public void AKeywordCatchesResultsByItemAndInstanceNameAsWellAsLabel()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory definition = new ScannerCustomCategory("Ground");
            definition.AddKeyword("grass");

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));

            ScannerCategory custom = snapshot.Categories[0];
            Assert.AreEqual("grass", custom.Subcategories[1].Label);
            CollectionAssert.AreEquivalent(
                new[] { "terrain:grass:1", "wielder:grasshopper" },
                Keys(custom.Subcategories[1]));
        }

        /// <summary>
        /// The results are gathered once for a whole synthesis pass and asked
        /// about every keyword of every category, so each keyword has to come
        /// out with its own catch and its own subcategory.
        /// </summary>
        [TestMethod]
        public void EveryKeywordOfEveryCategoryCatchesItsOwn()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory ground = new ScannerCustomCategory("Ground");
            ground.AddKeyword("grass");
            ground.AddKeyword("crate");
            ScannerCustomCategory loot = new ScannerCustomCategory("Loot");
            loot.AddKeyword("chest");

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(ground, loot));

            ScannerCategory first = snapshot.Categories[0];
            ScannerCategory second = snapshot.Categories[1];
            CollectionAssert.AreEquivalent(
                new[] { "terrain:grass:1", "wielder:grasshopper" },
                Keys(first.Subcategories[1]));
            CollectionAssert.AreEquivalent(new[] { "pickup:crate" }, Keys(first.Subcategories[2]));
            CollectionAssert.AreEquivalent(new[] { "pickup:chest" }, Keys(second.Subcategories[1]));
        }

        [TestMethod]
        public void TheAllSubcategoryHearsAResultOnceHoweverManyWaysItWasCaught()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory definition = new ScannerCustomCategory("Everything");
            definition.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.All, selected: true);
            definition.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.Unvisited, selected: true);
            definition.AddKeyword("chest");

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));

            ScannerCategory custom = snapshot.Categories[0];
            CollectionAssert.AreEquivalent(
                new[] { "pickup:chest", "pickup:crate" },
                Keys(custom.Subcategories[0]));
        }

        [TestMethod]
        public void ASelectorTheTaxonomyNoLongerHasIsSkipped()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory definition = new ScannerCustomCategory("Stale");
            definition.SetSelector("retired_category", ScannerSubcategoryKeys.All, selected: true);

            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));

            ScannerCategory custom = snapshot.Categories[0];
            Assert.AreEqual(1, custom.Subcategories.Count);
            Assert.IsFalse(custom.Subcategories[0].HasResults);
        }

        [TestMethod]
        public void SearchAndLookAroundIgnoreTheCopiesInCustomCategories()
        {
            ScannerSnapshot snapshot = BuildAdventureSnapshot();
            ScannerCustomCategory definition = new ScannerCustomCategory("Scouting");
            definition.SetSelector(ScannerCategoryKeys.Pickups, ScannerSubcategoryKeys.All, selected: true);
            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));

            ScannerSnapshot search = ScannerSearch.Build(snapshot, "chest", Vector2Int.zero);

            ScannerCategory results = search.Categories[0];
            Assert.AreEqual(2, results.Subcategories.Count);
            Assert.AreEqual(ScannerSubcategoryKeys.All, results.Subcategories[0].Key);
            Assert.AreEqual(ScannerCategoryKeys.Pickups, results.Subcategories[1].Key);
        }

        private static ScannerSnapshot BuildAdventureSnapshot()
        {
            ScannerSnapshot snapshot = new ScannerSnapshot(AdventureScannerTaxonomy.Instance);
            snapshot.Add(
                ScannerCategoryKeys.Pickups,
                ScannerSubcategoryKeys.Unvisited,
                new ScannerResult("pickup:chest", "Chest", new Vector2Int(1, 0)));
            snapshot.Add(
                ScannerCategoryKeys.Pickups,
                ScannerSubcategoryKeys.All,
                new ScannerResult("pickup:chest", "Chest", new Vector2Int(1, 0)));
            snapshot.Add(
                ScannerCategoryKeys.Pickups,
                ScannerSubcategoryKeys.All,
                new ScannerResult("pickup:crate", "Crate", new Vector2Int(2, 0)));
            snapshot.Add(
                ScannerCategoryKeys.Wielders,
                ScannerSubcategoryKeys.All,
                new ScannerResult("wielder:grasshopper", "Grasshopper", new Vector2Int(3, 0)));
            snapshot.Add(
                ScannerCategoryKeys.Terrain,
                ScannerSubcategoryKeys.OpenGround,
                new ScannerResult("terrain:grass:1", "Grass", new Vector2Int(4, 0))
                {
                    ItemLabel = "Grass",
                    InstanceLabel = "12 tiles"
                });
            return snapshot;
        }

        /// <summary>
        /// Revealed is chronological and ungrouped because that order is the
        /// information. Pulling it into a category of the player's own must not
        /// quietly re-sort it by distance and collapse it by name.
        /// </summary>
        [TestMethod]
        public void SelectorKeepsTheSourceSubcategoryOrderingFlags()
        {
            ScannerSnapshot snapshot = new ScannerSnapshot(AdventureScannerTaxonomy.Instance);
            snapshot.Add(
                ScannerCategoryKeys.Exploration,
                ScannerSubcategoryKeys.Revealed,
                new ScannerResult("revealed:far", "Chest", new Vector2Int(10, 0)));
            snapshot.Add(
                ScannerCategoryKeys.Exploration,
                ScannerSubcategoryKeys.Revealed,
                new ScannerResult("revealed:near", "Chest", new Vector2Int(1, 0)));

            ScannerCustomCategory definition = new ScannerCustomCategory("Watchlist");
            definition.SetSelector(
                ScannerCategoryKeys.Exploration,
                ScannerSubcategoryKeys.Revealed,
                selected: true);
            ScannerCustomCategorySynthesizer.Apply(snapshot, Slots(definition));
            snapshot.SortByDistance(Vector2Int.zero);

            ScannerSubcategory selector = snapshot.Categories[0].Subcategories[1];
            Assert.IsTrue(selector.PreserveResultOrder);
            Assert.IsTrue(selector.FlatItems);
            CollectionAssert.AreEqual(new[] { "revealed:far", "revealed:near" }, Keys(selector));
        }

        private static string[] Keys(ScannerSubcategory subcategory)
        {
            List<string> keys = new List<string>();
            foreach (ScannerResult result in subcategory.AllResults)
            {
                keys.Add(result.Key);
            }

            return keys.ToArray();
        }
    }
}
