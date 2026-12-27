using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Speech.Spatial;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class ScannerResultContentFormatterTests
    {
        [TestMethod]
        public void ReadsTheInstanceAloneWhenThereIsNoOwnerOrStatus()
        {
            ScannerResult result = new ScannerResult("terrain:road", "Road", new Vector2Int(3, 4))
            {
                InstanceLabel = "12 tiles"
            };

            Assert.AreEqual("12 tiles", Describe(result));
        }

        [TestMethod]
        public void FallsBackToTheItemNameWhenTheInstanceHasNoNameOfItsOwn()
        {
            ScannerResult result = new ScannerResult("entity:7", "Chest", new Vector2Int(3, 4))
            {
                Relationship = ScannerResultRelationship.Neutral
            };

            Assert.AreEqual("Chest, Neutral", Describe(result));
        }

        [TestMethod]
        public void ReadsTheOwnerAfterTheName()
        {
            ScannerResult result = new ScannerResult("entity:7", "Gold mine", new Vector2Int(3, 4))
            {
                InstanceLabel = "Gold mine",
                Relationship = ScannerResultRelationship.Enemy
            };

            Assert.AreEqual("Gold mine, Enemy", Describe(result));
        }

        [TestMethod]
        public void ReadsBothStatusesAfterTheOwner()
        {
            ScannerResult result = new ScannerResult("entity:7", "Ancient amber", new Vector2Int(3, 4))
            {
                InstanceLabel = "Ancient amber",
                Relationship = ScannerResultRelationship.Neutral,
                Unvisited = true,
                NotVisible = true
            };

            Assert.AreEqual("Ancient amber, Neutral, Unvisited, Unseen", Describe(result));
        }

        [TestMethod]
        public void OmitsTheOwnerWhenTheThingHasNone()
        {
            ScannerResult result = new ScannerResult("terrain:impassable", "Impassable", new Vector2Int(3, 4))
            {
                InstanceLabel = "Impassable",
                NotVisible = true
            };

            Assert.AreEqual("Impassable, Unseen", Describe(result));
        }

        [TestMethod]
        public void DescribesNothingForAMissingResult()
        {
            Assert.AreEqual(string.Empty, Describe(null));
        }

        [TestMethod]
        public void SaysWhichFarmOfOneItemIsAnAllys()
        {
            ScannerSnapshot snapshot = new ScannerSnapshot();
            snapshot.Add("Buildings", "Friendly", Farm("entity:1", false).Clone());
            snapshot.Add("Buildings", "Friendly", Farm("entity:2", true).Clone());

            IReadOnlyList<ScannerItem> items = snapshot.Categories[0].Subcategories[0].Items;
            Assert.AreEqual(1, items.Count);
            Assert.AreEqual("Farm, Friendly", Describe(items[0].Instances[0]));
            Assert.AreEqual("Farm, Allied", Describe(items[0].Instances[1]));
        }

        private static ScannerResult Farm(string key, bool allied)
        {
            return new ScannerResult(key, "Farm", new Vector2Int(3, 4))
            {
                Relationship = ScannerResultRelationship.Friendly,
                IsAllied = allied
            };
        }

        [TestMethod]
        public void SaysThatAStructureWasPillaged()
        {
            ScannerResult result = new ScannerResult("entity:7", "Tavern", new Vector2Int(3, 4))
            {
                InstanceLabel = "Tavern",
                Relationship = ScannerResultRelationship.Neutral,
                PillagedLabel = "Pillaged"
            };

            StringAssert.Contains(Describe(result.Clone()), "Pillaged");
        }

        [TestMethod]
        public void SaysThatAThingIsGuardedAfterWhetherItWasVisited()
        {
            ScannerResult result = new ScannerResult("entity:7", "Treasure Chest", new Vector2Int(3, 4))
            {
                Unvisited = true,
                GuardedLabel = "Guarded"
            };

            StringAssert.Contains(Describe(result.Clone()), "Unvisited, Guarded");
        }

        [TestMethod]
        public void HonoursADisabledElement()
        {
            ScannerResult result = new ScannerResult("entity:7", "Gold mine", new Vector2Int(3, 4))
            {
                InstanceLabel = "Gold mine",
                Relationship = ScannerResultRelationship.Friendly
            };

            string text = ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                null,
                DefaultOrder,
                (group, element) => element.Key != ScannerAnnouncementDefinitions.ContentKeys.Owner,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("Gold mine", text);
        }

        [TestMethod]
        public void HonoursACustomOrder()
        {
            ScannerResult result = new ScannerResult("entity:7", "Gold mine", new Vector2Int(3, 4))
            {
                InstanceLabel = "Gold mine",
                Relationship = ScannerResultRelationship.Friendly
            };

            string text = ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                null,
                group => new[]
                {
                    ScannerAnnouncementDefinitions.ContentKeys.Owner,
                    ScannerAnnouncementDefinitions.ContentKeys.Name
                },
                (group, element) => element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("Friendly, Gold mine", text);
        }

        /// <summary>
        /// Everything about the result itself comes before anything about the
        /// ground it stands on. In combat that starts with whether the acting
        /// troop can hit it, since a player sweeping the enemy line is asking
        /// that and nothing else, and hearing it first means not sitting
        /// through the name and health of everything out of reach.
        /// </summary>
        [TestMethod]
        public void EveryScannerContentGroupLeadsWithTheResultBeforeTheTile()
        {
            Assert.AreEqual(
                "name,owner,status,reachability_or_route_preview,elevation,movement_cost",
                AdventureMapAnnouncementDefinitions.ScannerContent.DefaultOrderCsv);
            Assert.AreEqual(
                "attackable,name,active_ability,restrictions,effects,owner,status,reachable,elevation",
                CombatAnnouncementDefinitions.ScannerContent.DefaultOrderCsv);
            Assert.AreEqual(
                "name,owner,status,elevation",
                TroopDeploymentAnnouncementDefinitions.ScannerContent.DefaultOrderCsv);
        }

        [TestMethod]
        public void ReadsAttackableBeforeTheTroopItNames()
        {
            ScannerResult result = new ScannerResult("troop:enemy:2:3", "20 Militia", new Vector2Int(2, 3))
            {
                InstanceLabel = "20 Militia",
                Relationship = ScannerResultRelationship.Enemy,
                Attackable = true
            };

            string text = ScannerResultContentFormatter.Describe(
                CombatAnnouncementDefinitions.ScannerContent,
                result,
                null,
                DefaultOrder,
                (group, element) => element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("Attackable, 20 Militia, Enemy", text);
        }

        /// <summary>
        /// Only combat has an acting troop to answer for, so the screens that
        /// do not declare the element drop it rather than showing a fact they
        /// cannot compute.
        /// </summary>
        [TestMethod]
        public void OmitsAttackableWhereTheGroupDoesNotDeclareIt()
        {
            ScannerResult result = new ScannerResult("entity:7", "Gold mine", new Vector2Int(3, 4))
            {
                InstanceLabel = "Gold mine",
                Attackable = true
            };

            Assert.AreEqual("Gold mine", Describe(result));
        }

        [TestMethod]
        public void ReadsTileFactsAfterTheThing()
        {
            ScannerResult result = new ScannerResult("troop:friendly:2:3", "20 Militia", new Vector2Int(2, 3))
            {
                InstanceLabel = "20 Militia",
                Relationship = ScannerResultRelationship.Friendly
            };

            string text = ScannerResultContentFormatter.Describe(
                CombatAnnouncementDefinitions.ScannerContent,
                result,
                new[]
                {
                    new AnnouncementPart(CombatAnnouncementDefinitions.TileKeys.Reachable, "reachable"),
                    new AnnouncementPart(CombatAnnouncementDefinitions.TileKeys.Elevation, "elevated ground, height 2")
                },
                DefaultOrder,
                (group, element) => element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("20 Militia, Friendly, reachable, elevated ground, height 2", text);
        }

        [TestMethod]
        public void IgnoresTilePartsTheGroupDoesNotDeclare()
        {
            ScannerResult result = new ScannerResult("entity:7", "Gold mine", new Vector2Int(3, 4))
            {
                InstanceLabel = "Gold mine"
            };

            string text = Describe(
                result,
                new[] { new AnnouncementPart(CombatAnnouncementDefinitions.TileKeys.Reachable, "reachable") });

            Assert.AreEqual("Gold mine", text);
        }

        [TestMethod]
        public void DoesNotReadTheAdventureMovementCostByDefault()
        {
            AdventureMapTile tile = CreateReachableRoadTile();
            ScannerResult result = new ScannerResult("terrain:road:4:2", "Dirt road", tile.Position)
            {
                InstanceLabel = "Dirt road"
            };

            string text = Describe(result, AdventureScannerSpeechContext.BuildTileParts(tile));

            Assert.AreEqual("Dirt road, reachable", text);
        }

        [TestMethod]
        public void ReadsAnEnabledAdventureMovementCostAtTheEnd()
        {
            AdventureMapTile tile = CreateReachableRoadTile();
            ScannerResult result = new ScannerResult("terrain:road:4:2", "Dirt road", tile.Position)
            {
                InstanceLabel = "Dirt road"
            };

            string text = ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                AdventureScannerSpeechContext.BuildTileParts(tile),
                DefaultOrder,
                (group, element) => element.Key == AdventureMapAnnouncementDefinitions.TileKeys.MovementCost
                    || element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("Dirt road, reachable, Movement cost: 3", text);
        }

        [TestMethod]
        public void OmitsTheAdventureMovementCostForAnUnexploredTile()
        {
            AdventureMapTile tile = TileFixtures.Bare(4, 2);
            tile.ReachableMovementCost = 3f;
            ScannerResult result = new ScannerResult("terrain:road:4:2", "Dirt road", tile.Position)
            {
                InstanceLabel = "Dirt road"
            };

            string text = ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                AdventureScannerSpeechContext.BuildTileParts(tile),
                DefaultOrder,
                (group, element) => element.Key == AdventureMapAnnouncementDefinitions.TileKeys.MovementCost
                    || element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);

            Assert.AreEqual("Dirt road", text);
        }

        /// <summary>"Blocked by" is part of reachability, not of the directions, so turning
        /// reachability off silences it.</summary>
        [TestMethod]
        public void ReadsBlockedByAsReachabilityAndDropsItWhenReachabilityIsOff()
        {
            AdventureMapTile tile = TileFixtures.Tile(4, 2, AdventureTerrainKind.DirtRoad);
            ScannerResult result = new ScannerResult("pickup:gold", "Gold", tile.Position) { InstanceLabel = "Gold" };
            ScannerDirections directions = new ScannerDirections(
                new List<ScannerDirectionStep> { new ScannerDirectionStep(2, ScannerDirection.North) },
                ScannerFixtures.BlockedByArmy("Skeleton Guards"));
            IEnumerable<AnnouncementPart> parts = AdventureScannerSpeechContext.BuildTileParts(tile, directions, result);

            Assert.AreEqual("Gold, Blocked by Skeleton Guards at 5, 6", Describe(result, parts));
            Assert.AreEqual("Gold", ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                parts,
                DefaultOrder,
                (group, element) => element.Key != AdventureMapAnnouncementDefinitions.TileKeys.ReachabilityOrRoutePreview
                    && element.DefaultEnabled,
                (group, element) => element.DefaultSuffix));
        }

        /// <summary>A map result on raised ground says its height, as combat's scanner does, even
        /// on the impassable tile an object stands on; a terrain result does not.</summary>
        [TestMethod]
        public void ReadsTheHeightOfARaisedResultButNotOfTerrain()
        {
            AdventureMapTile tile = TileFixtures.Tile(4, 2, AdventureTerrainKind.DirtRoad);
            tile.Elevation = 2;
            tile.IsImpassable = true;
            ScannerResult chest = new ScannerResult("pickup:chest", "Chest", tile.Position) { InstanceLabel = "Chest" };
            ScannerResult road = new ScannerResult("terrain:road:4:2", "Dirt road", tile.Position)
            {
                InstanceLabel = "Dirt road",
                Kind = ScannerResultKind.TerrainPoint
            };

            Assert.AreEqual("Chest, impassable, elevated ground, height 2", Describe(chest, AdventureScannerSpeechContext.BuildTileParts(tile, null, chest)));
            Assert.AreEqual("Dirt road, impassable", Describe(road, AdventureScannerSpeechContext.BuildTileParts(tile, null, road)));
        }

        /// <summary>A result's height is said against the cursor's tile the scanner looks from.</summary>
        [TestMethod]
        public void ReadsAResultsHeightOnlyWhereItDiffersFromTheCursorTile()
        {
            AdventureMapTile tile = TileFixtures.Tile(4, 2, AdventureTerrainKind.DirtRoad);
            tile.Elevation = 2;
            tile.IsImpassable = true;
            AdventureMapTile flat = TileFixtures.Tile(5, 2, AdventureTerrainKind.DirtRoad);
            flat.IsImpassable = true;
            ScannerResult chest = new ScannerResult("pickup:chest", "Chest", tile.Position) { InstanceLabel = "Chest" };

            Assert.AreEqual("Chest, impassable", Describe(chest, AdventureScannerSpeechContext.BuildTileParts(tile, null, chest, 2)));
            Assert.AreEqual("Chest, impassable, elevated ground, height 2", Describe(chest, AdventureScannerSpeechContext.BuildTileParts(tile, null, chest, 1)));
            Assert.AreEqual("Chest, impassable, ground level", Describe(chest, AdventureScannerSpeechContext.BuildTileParts(flat, null, chest, 2)));
        }

        private static AdventureMapTile CreateReachableRoadTile()
        {
            AdventureMapTile tile = TileFixtures.Tile(4, 2, AdventureTerrainKind.DirtRoad);
            tile.IsReachable = true;
            tile.ReachableMovementCost = 3f;
            return tile;
        }

        private static string Describe(ScannerResult result)
        {
            return Describe(result, null);
        }

        private static string Describe(ScannerResult result, IEnumerable<AnnouncementPart> tileParts)
        {
            return ScannerResultContentFormatter.Describe(
                AdventureMapAnnouncementDefinitions.ScannerContent,
                result,
                tileParts,
                DefaultOrder,
                (group, element) => element.DefaultEnabled,
                (group, element) => element.DefaultSuffix);
        }

        private static IReadOnlyList<string> DefaultOrder(AnnouncementGroupDefinition group)
        {
            List<string> keys = new List<string>();
            for (int i = 0; i < group.Elements.Count; i++)
            {
                keys.Add(group.Elements[i].Key);
            }

            return keys;
        }
    }
}
