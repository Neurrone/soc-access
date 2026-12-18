using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Battlefields;
using SongsOfConquestAccess.Scanner;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class TileCueSelectorTests
    {
        private static readonly HashSet<string> TerrainCues = new HashSet<string>
        {
            CueLibrary.TerrainRoad,
            CueLibrary.TerrainGround,
            CueLibrary.TerrainSand,
            CueLibrary.TerrainWater,
            CueLibrary.TerrainTrees,
            CueLibrary.TerrainImpassable
        };

        [TestMethod]
        public void NullTilesProduceNoCues()
        {
            Assert.AreEqual(0, TileCueSelector.ForAdventureTile(null).Count);
            Assert.AreEqual(0, TileCueSelector.ForCombatTile(null, isEnemyTroop: false, isActingTroop: false, isThreatened: false).Count);
            Assert.AreEqual(0, TileCueSelector.ForTroopPlacementTile(null, isOwnTroop: false).Count);
        }

        [TestMethod]
        public void EveryTerrainKindMapsToExactlyOneTerrainCue()
        {
            foreach (AdventureTerrainKind terrain in Enum.GetValues(typeof(AdventureTerrainKind)))
            {
                string cue = TileCueSelector.ForTerrain(terrain);
                Assert.IsTrue(TerrainCues.Contains(cue), terrain + " mapped to unexpected cue " + cue);

                IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(ExploredTile(terrain));
                Assert.AreEqual(1, cues.Count, terrain + " produced more than one cue");
                Assert.AreEqual(cue, cues[0].Key);
            }
        }

        [TestMethod]
        public void RaisedWalkableGroundLayersTheElevationCueUnderTheTerrain()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Elevation = 4;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGround, CueLibrary.Elevation4 }, ToArray(cues));
            Assert.IsFalse(cues[1].FollowsPrevious);
        }

        [TestMethod]
        public void AdventureTileLeavesTheElevationCueOutWhenAskedTo()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Elevation = 4;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGround },
                ToArray(TileCueSelector.ForAdventureTile(tile, includeElevation: false)));
        }

        /// <summary>The map's eight heights each play their own cue: height N is the Nth.</summary>
        [TestMethod]
        public void EveryMapHeightPlaysItsOwnElevationCue()
        {
            for (byte height = 1; height <= 8; height++)
            {
                AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
                tile.Elevation = height;

                IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile);

                Assert.AreEqual("elevation_" + height, cues[1].Key);
            }
        }

        [TestMethod]
        public void TerrainFamiliesFollowThePlannedGrouping()
        {
            AssertTerrainCue(CueLibrary.TerrainRoad, AdventureTerrainKind.Road, AdventureTerrainKind.DirtRoad, AdventureTerrainKind.CobblestoneRoad, AdventureTerrainKind.Bridge);
            AssertTerrainCue(CueLibrary.TerrainGround, AdventureTerrainKind.Grass, AdventureTerrainKind.Dirt, AdventureTerrainKind.Deforestation, AdventureTerrainKind.Farmland, AdventureTerrainKind.Unknown);
            AssertTerrainCue(CueLibrary.TerrainGround, AdventureTerrainKind.DeadBodies, AdventureTerrainKind.DeadSoldiers, AdventureTerrainKind.Bones, AdventureTerrainKind.DragonBones, AdventureTerrainKind.Structures);
            AssertTerrainCue(CueLibrary.TerrainGround, AdventureTerrainKind.Campfire, AdventureTerrainKind.Excavation, AdventureTerrainKind.HuntingCamp, AdventureTerrainKind.FishingSpot);
            AssertTerrainCue(CueLibrary.TerrainSand, AdventureTerrainKind.Sand);
            AssertTerrainCue(CueLibrary.TerrainWater, AdventureTerrainKind.Water, AdventureTerrainKind.ShallowWater, AdventureTerrainKind.DeepWater, AdventureTerrainKind.WaterEdge);
            AssertTerrainCue(CueLibrary.TerrainTrees, AdventureTerrainKind.AridTrees, AdventureTerrainKind.TemperateTrees, AdventureTerrainKind.FaeyForest, AdventureTerrainKind.BirchForest, AdventureTerrainKind.Magnolia, AdventureTerrainKind.Bamboo);
            AssertTerrainCue(CueLibrary.TerrainImpassable, AdventureTerrainKind.Mountain, AdventureTerrainKind.Wall, AdventureTerrainKind.Torch, AdventureTerrainKind.Palisade, AdventureTerrainKind.FortifiedGate, AdventureTerrainKind.Barricade);
            AssertTerrainCue(CueLibrary.TerrainImpassable, AdventureTerrainKind.Tombstones, AdventureTerrainKind.Ruins, AdventureTerrainKind.WinterDecorations, AdventureTerrainKind.MidsummerDecorations, AdventureTerrainKind.Obstruction);
        }

        [TestMethod]
        public void UnexploredTileSuppressesTerrainAndEntityCues()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsExplored = false;
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainUnexplored }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ImpassableFlagReplacesTerrainCue()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsImpassable = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ImpassableWaterAndTreesKeepTheirOwnCue()
        {
            AdventureMapTile water = ExploredTile(AdventureTerrainKind.WaterEdge);
            water.IsImpassable = true;
            AdventureMapTile trees = ExploredTile(AdventureTerrainKind.TemperateTrees);
            trees.IsImpassable = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainWater }, ToArray(TileCueSelector.ForAdventureTile(water)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainTrees }, ToArray(TileCueSelector.ForAdventureTile(trees)));
        }

        [TestMethod]
        public void AWalkableDecorationSoundsAsWhatLiesBeneathIt()
        {
            AdventureMapTile bodiesOnSand = ExploredTile(AdventureTerrainKind.DeadBodies);
            bodiesOnSand.TerrainBeneath = AdventureTerrainKind.Sand;
            AdventureMapTile stumpsOnRoad = ExploredTile(AdventureTerrainKind.Deforestation);
            stumpsOnRoad.TerrainBeneath = AdventureTerrainKind.CobblestoneRoad;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainSand }, ToArray(TileCueSelector.ForAdventureTile(bodiesOnSand)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainRoad }, ToArray(TileCueSelector.ForAdventureTile(stumpsOnRoad)));
        }

        [TestMethod]
        public void BlockedFlagKeepsTheTerrainCue()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Sand);
            tile.IsBlocked = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainSand }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ImpassableTileStillPlaysTheEntityOverlay()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Mountain);
            tile.MapEntityId = 42;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Enemy;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainImpassable, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void OccupiedImpassableTilePlaysItsTerrainFamilyInsteadOfTheThud()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsImpassable = true;
            tile.MapEntityId = 7;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Neutral;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGround },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void CommanderOnImpassableTilePlaysItsTerrainFamilyInsteadOfTheThud()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.IsImpassable = true;
            tile.Commander = Commander(ScannerResultRelationship.Friendly, isOwnedByLocalTeam: true);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainRoad, CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void OwnedCommanderPlaysTheFriendlyOverlay()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Commander = Commander(ScannerResultRelationship.Friendly, isOwnedByLocalTeam: true);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGround, CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void AlliedCommanderPlaysTheFriendlyOverlay()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(ScannerResultRelationship.Friendly, isOwnedByLocalTeam: false);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainRoad, CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void EnemyCommanderPlaysTheEnemyOverlay()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainRoad, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void NeutralCommanderPlaysNoOverlay()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(ScannerResultRelationship.Neutral, isOwnedByLocalTeam: false);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainRoad },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ACategorisedEntityReplacesTheTerrainCue()
        {
            // A treasure trove on grass is a pickup, and the pickup voice is the whole
            // acknowledgment: the ground under it would only add noise.
            AdventureMapTile trove = ExploredTile(AdventureTerrainKind.Grass);
            trove.MapEntityId = 1;
            trove.MapEntityRelationshipKind = ScannerResultRelationship.Neutral;
            trove.EntityCategory = AdventureEntityCategory.Pickup;

            CollectionAssert.AreEqual(new[] { CueLibrary.SweepPickup }, ToArray(TileCueSelector.ForAdventureTile(trove)));
        }

        [TestMethod]
        public void ACategorisedEntityKeepsItsAffiliationMarkerBehindTheCategoryVoice()
        {
            AdventureMapTile generator = ExploredTile(AdventureTerrainKind.Sand);
            generator.MapEntityId = 2;
            generator.MapEntityRelationshipKind = ScannerResultRelationship.Enemy;
            generator.EntityCategory = AdventureEntityCategory.ResourceDeposit;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(generator);

            CollectionAssert.AreEqual(new[] { CueLibrary.SweepResource, CueLibrary.EntityEnemy }, ToArray(cues));
            Assert.IsFalse(cues[0].FollowsPrevious);
            Assert.IsTrue(cues[1].FollowsPrevious);
        }

        [TestMethod]
        public void AnOwnCommanderSoundsAsAFriendlyWielder()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(ScannerResultRelationship.Friendly, isOwnedByLocalTeam: true);
            tile.EntityCategory = AdventureEntityCategory.Wielder;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.SweepWielder, CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ACategorisedEntityOnImpassableGroundStillPlaysOnlyItsGesture()
        {
            AdventureMapTile settlement = ExploredTile(AdventureTerrainKind.Mountain);
            settlement.IsImpassable = true;
            settlement.MapEntityId = 3;
            settlement.MapEntityRelationshipKind = ScannerResultRelationship.Neutral;
            settlement.EntityCategory = AdventureEntityCategory.Settlement;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.SweepSettlement },
                ToArray(TileCueSelector.ForAdventureTile(settlement)));
        }

        [TestMethod]
        public void AnUncategorisedOccupantStillPlaysTerrainAndItsMarker()
        {
            AdventureMapTile obstacle = ExploredTile(AdventureTerrainKind.Grass);
            obstacle.MapEntityId = 4;
            obstacle.MapEntityRelationshipKind = ScannerResultRelationship.Enemy;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(obstacle);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGround, CueLibrary.EntityEnemy }, ToArray(cues));
            Assert.IsFalse(cues[1].FollowsPrevious);
        }

        [TestMethod]
        public void UnexploredStillSuppressesTheCategoryVoice()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsExplored = false;
            tile.EntityCategory = AdventureEntityCategory.Pickup;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainUnexplored }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void NeutralAffiliationHasNoCue()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.MapEntityId = 1;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Neutral;

            Assert.IsNull(TileCueSelector.AffiliationCueKey(tile));
        }

        [TestMethod]
        public void MapEntityRelationshipSelectsTheOverlayCue()
        {
            AssertMapEntityOverlay(ScannerResultRelationship.Friendly, CueLibrary.EntityFriendly);
            AssertMapEntityOverlay(ScannerResultRelationship.Enemy, CueLibrary.EntityEnemy);
            AssertMapEntityOverlay(ScannerResultRelationship.Neutral, null);
        }

        [TestMethod]
        public void CommanderTakesPrecedenceOverTheMapEntity()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);
            tile.MapEntityId = 7;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Friendly;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGround, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void CombatTileWithAlliedTroopPlaysTheAllyCue()
        {
            CombatTile tile = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11 };

            CollectionAssert.AreEqual(
                new[] { CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: false, isActingTroop: false, isThreatened: false)));
        }

        [TestMethod]
        public void CombatTileWithEnemyTroopPlaysTheEnemyCue()
        {
            CombatTile tile = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11 };

            CollectionAssert.AreEqual(
                new[] { CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: false)));
        }

        [TestMethod]
        public void CombatTileWithActingTroopAppendsTheActiveCue()
        {
            CombatTile tile = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11 };

            CollectionAssert.AreEqual(
                new[] { CueLibrary.EntityEnemy, CueLibrary.HexActive },
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: true, isThreatened: false)));
        }

        /// <summary>Statically unwalkable ground thuds and nothing else does: a blocked tile is any
        /// tile the acting troop cannot walk onto, so every troop and every attackable thing stood on
        /// one, and the board sounded like a wall.</summary>
        [TestMethod]
        public void OnlyImpassableCombatTilesPlayTheObstacleCue()
        {
            CombatTile impassable = new CombatTile(new Vector2Int(1, 1)) { IsImpassable = true };
            CombatTile blocked = new CombatTile(new Vector2Int(1, 2)) { IsBlocked = true };
            CombatTile withEntity = new CombatTile(new Vector2Int(1, 3)) { EntityId = 5 };

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForCombatTile(impassable, false, false, false)));
            Assert.AreEqual(0, TileCueSelector.ForCombatTile(blocked, false, false, false).Count);
            Assert.AreEqual(0, TileCueSelector.ForCombatTile(withEntity, false, false, false).Count);
        }

        [TestMethod]
        public void EmptyCombatTileAtGroundLevelIsSilent()
        {
            CombatTile tile = new CombatTile(new Vector2Int(2, 2));

            Assert.AreEqual(
                0,
                TileCueSelector.ForCombatTile(tile, isEnemyTroop: false, isActingTroop: false, isThreatened: false).Count);
        }

        [TestMethod]
        public void EmptyElevatedCombatTilePlaysTheElevationCueAlone()
        {
            CombatTile tile = new CombatTile(new Vector2Int(2, 2)) { Elevation = 2 };

            IReadOnlyList<TileCue> cues = TileCueSelector.ForCombatTile(tile, isEnemyTroop: false, isActingTroop: false, isThreatened: false);

            CollectionAssert.AreEqual(new[] { CueLibrary.Elevation2 }, ToArray(cues));
            CollectionAssert.AreEqual(new[] { 0f }, ToSemitones(cues));
        }

        [TestMethod]
        public void OccupiedElevatedCombatTileStacksTheElevationCueUnderTheTroop()
        {
            CombatTile tile = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11, Elevation = 1 };

            IReadOnlyList<TileCue> cues = TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: false);

            CollectionAssert.AreEqual(new[] { CueLibrary.Elevation1, CueLibrary.EntityEnemy }, ToArray(cues));
            CollectionAssert.AreEqual(new[] { 0f, 0f }, ToSemitones(cues));
        }

        /// <summary>Ground no troop will ever stand on thuds and never sounds its height, on either
        /// board: a raised obstacle, a cliff, unreachable ground. How high it is tells the player
        /// nothing, and the readout says no height for it either.</summary>
        [TestMethod]
        public void GroundNoTroopCanStandOnThudsWithoutTheElevationCue()
        {
            CombatTile[] combat =
            {
                new CombatTile(new Vector2Int(1, 1)) { IsImpassable = true, Elevation = 3 },
                new CombatTile(new Vector2Int(1, 2)) { Kind = BattlefieldCellKind.Cliff, Elevation = 2 },
                new CombatTile(new Vector2Int(1, 3)) { Kind = BattlefieldCellKind.Unreachable, Elevation = 1 }
            };
            TroopPlacementTile[] placement =
            {
                new TroopPlacementTile(new Vector2Int(1, 1)) { IsImpassable = true, Elevation = 3 },
                new TroopPlacementTile(new Vector2Int(1, 2)) { Kind = BattlefieldCellKind.Cliff, Elevation = 2 },
                new TroopPlacementTile(new Vector2Int(1, 3)) { Kind = BattlefieldCellKind.Unreachable, Elevation = 1 }
            };

            for (int i = 0; i < combat.Length; i++)
            {
                IReadOnlyList<TileCue> combatCues = TileCueSelector.ForCombatTile(combat[i], isEnemyTroop: false, isActingTroop: false, isThreatened: false);
                IReadOnlyList<TileCue> placementCues = TileCueSelector.ForTroopPlacementTile(placement[i], isOwnTroop: false);

                CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(combatCues));
                Assert.IsFalse(combatCues[0].FollowsPrevious);
                CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(placementCues));
                Assert.IsFalse(placementCues[0].FollowsPrevious);
            }
        }

        [TestMethod]
        public void OccupantCueFollowsTheElevationCueOnlyWhenElevated()
        {
            CombatTile elevated = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11, Elevation = 2 };
            CombatTile flat = new CombatTile(new Vector2Int(3, 5)) { TroopId = 12 };

            IReadOnlyList<TileCue> elevatedCues = TileCueSelector.ForCombatTile(elevated, isEnemyTroop: false, isActingTroop: true, isThreatened: false);
            Assert.IsFalse(elevatedCues[0].FollowsPrevious);
            Assert.IsTrue(elevatedCues[1].FollowsPrevious, "occupant cue must wait for the elevation tick");
            Assert.IsFalse(elevatedCues[2].FollowsPrevious, "active cue stays aligned with the occupant cue");

            IReadOnlyList<TileCue> flatCues = TileCueSelector.ForCombatTile(flat, isEnemyTroop: false, isActingTroop: false, isThreatened: false);
            Assert.IsFalse(flatCues[0].FollowsPrevious);
        }

        [TestMethod]
        public void ThreatenedEmptyHexPlaysOnlyTheWarning()
        {
            CombatTile tile = new CombatTile(new Vector2Int(4, 4));

            IReadOnlyList<TileCue> cues = TileCueSelector.ForCombatTile(
                tile,
                isEnemyTroop: false,
                isActingTroop: false,
                isThreatened: true);

            CollectionAssert.AreEqual(new[] { CueLibrary.HexDanger }, ToArray(cues));
            Assert.IsFalse(cues[0].FollowsPrevious);
        }

        [TestMethod]
        public void ThreatenedElevatedHexWarnsFirstAndThreatenedObstacleOnlyThuds()
        {
            CombatTile elevated = new CombatTile(new Vector2Int(4, 5)) { Elevation = 2 };
            CombatTile obstacle = new CombatTile(new Vector2Int(4, 6)) { IsImpassable = true, Elevation = 1 };

            IReadOnlyList<TileCue> elevatedCues = TileCueSelector.ForCombatTile(
                elevated,
                isEnemyTroop: false,
                isActingTroop: false,
                isThreatened: true);
            CollectionAssert.AreEqual(new[] { CueLibrary.HexDanger, CueLibrary.Elevation2 }, ToArray(elevatedCues));
            Assert.IsTrue(elevatedCues[1].FollowsPrevious);

            IReadOnlyList<TileCue> obstacleCues = TileCueSelector.ForCombatTile(
                obstacle,
                isEnemyTroop: false,
                isActingTroop: false,
                isThreatened: true);
            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainImpassable },
                ToArray(obstacleCues),
                "nothing can stand on an obstacle, so neither the threat over it nor its height is sounded");
            Assert.IsFalse(obstacleCues[0].FollowsPrevious);
        }

        [TestMethod]
        public void OccupiedHexesNeverWarnEvenWhenTheCallerSaysThreatened()
        {
            CombatTile tile = new CombatTile(new Vector2Int(5, 5)) { TroopId = 9, Elevation = 1 };

            IReadOnlyList<TileCue> threatened = TileCueSelector.ForCombatTile(
                tile,
                isEnemyTroop: true,
                isActingTroop: false,
                isThreatened: true);

            CollectionAssert.AreEqual(
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: false)),
                ToArray(threatened));
        }

        [TestMethod]
        public void ComputeDelaySerializesFollowersAndCarriesTheDelayForward()
        {
            TileCue[] cues =
            {
                new TileCue(CueLibrary.Elevation2, 0f),
                new TileCue(CueLibrary.EntityFriendly, 0f, followsPrevious: true),
                new TileCue(CueLibrary.HexActive, 0f)
            };

            float[] delays = CueLibrary.ComputeDelaySeconds(cues, key => key == CueLibrary.Elevation2 ? 0.05f : 0.1f);

            Assert.AreEqual(0f, delays[0]);
            Assert.AreEqual(0.05f + CueLibrary.StackGapSeconds, delays[1], 0.0001f);
            Assert.AreEqual(delays[1], delays[2], "unmarked cue keeps the accumulated delay");
        }

        [TestMethod]
        public void ComputeDelayIgnoresSilentPredecessors()
        {
            TileCue[] cues =
            {
                new TileCue(CueLibrary.Elevation2, 0f),
                new TileCue(CueLibrary.EntityFriendly, 0f, followsPrevious: true)
            };

            float[] delays = CueLibrary.ComputeDelaySeconds(cues, key => 0f);

            Assert.AreEqual(0f, delays[0]);
            Assert.AreEqual(0f, delays[1], "a disabled elevation cue must not delay the occupant cue");
        }

        [TestMethod]
        public void BattlefieldHeightNPlaysTheNthElevationCue()
        {
            Assert.IsNull(TileCueSelector.ElevationCueKey(0));
            Assert.AreEqual(CueLibrary.Elevation1, TileCueSelector.ElevationCueKey(1));
            Assert.AreEqual(CueLibrary.Elevation2, TileCueSelector.ElevationCueKey(2));
            Assert.AreEqual(CueLibrary.Elevation3, TileCueSelector.ElevationCueKey(3));
        }

        [TestMethod]
        public void ElevatedTroopPlacementTilesCarryTheElevationCue()
        {
            TroopPlacementTile occupied = new TroopPlacementTile(new Vector2Int(2, 4)) { TroopId = 3, Elevation = 2 };
            TroopPlacementTile empty = new TroopPlacementTile(new Vector2Int(2, 5)) { Elevation = 1 };

            IReadOnlyList<TileCue> occupiedCues = TileCueSelector.ForTroopPlacementTile(occupied, isOwnTroop: true);
            CollectionAssert.AreEqual(new[] { CueLibrary.Elevation2, CueLibrary.EntityFriendly }, ToArray(occupiedCues));
            CollectionAssert.AreEqual(new[] { 0f, 0f }, ToSemitones(occupiedCues));

            IReadOnlyList<TileCue> emptyCues = TileCueSelector.ForTroopPlacementTile(empty, isOwnTroop: false);
            CollectionAssert.AreEqual(new[] { CueLibrary.Elevation1 }, ToArray(emptyCues));
            CollectionAssert.AreEqual(new[] { 0f }, ToSemitones(emptyCues));
        }

        [TestMethod]
        public void TroopPlacementTroopTilesPlayTheOccupantCue()
        {
            TroopPlacementTile own = new TroopPlacementTile(new Vector2Int(1, 1)) { TroopId = 3 };
            TroopPlacementTile enemy = new TroopPlacementTile(new Vector2Int(1, 2)) { TroopId = 4 };

            CollectionAssert.AreEqual(new[] { CueLibrary.EntityFriendly }, ToArray(TileCueSelector.ForTroopPlacementTile(own, isOwnTroop: true)));
            CollectionAssert.AreEqual(new[] { CueLibrary.EntityEnemy }, ToArray(TileCueSelector.ForTroopPlacementTile(enemy, isOwnTroop: false)));
        }

        [TestMethod]
        public void TroopPlacementObstacleAndEmptyTiles()
        {
            TroopPlacementTile impassable = new TroopPlacementTile(new Vector2Int(2, 1)) { IsImpassable = true };
            TroopPlacementTile withEntity = new TroopPlacementTile(new Vector2Int(2, 2)) { EntityId = 9 };
            TroopPlacementTile empty = new TroopPlacementTile(new Vector2Int(2, 3));

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForTroopPlacementTile(impassable, false)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForTroopPlacementTile(withEntity, false)));
            Assert.AreEqual(0, TileCueSelector.ForTroopPlacementTile(empty, false).Count);
        }

        /// <summary>A null expected cue means the affiliation is not marked at all.</summary>
        private static void AssertMapEntityOverlay(ScannerResultRelationship relationship, string expectedCue)
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.MapEntityId = 1;
            tile.MapEntityRelationshipKind = relationship;

            string[] expected = expectedCue == null
                ? new[] { CueLibrary.TerrainGround }
                : new[] { CueLibrary.TerrainGround, expectedCue };
            CollectionAssert.AreEqual(expected, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        private static void AssertTerrainCue(string expectedCue, params AdventureTerrainKind[] terrains)
        {
            for (int i = 0; i < terrains.Length; i++)
            {
                Assert.AreEqual(expectedCue, TileCueSelector.ForTerrain(terrains[i]), terrains[i].ToString());
            }
        }

        private static AdventureMapTile ExploredTile(AdventureTerrainKind terrain)
        {
            return TileFixtures.Tile(5, 6, terrain);
        }

        private static AdventureMapTile.CommanderInfo Commander(ScannerResultRelationship relationship, bool isOwnedByLocalTeam)
        {
            return new AdventureMapTile.CommanderInfo
            {
                RelationshipKind = relationship,
                IsOwnedByLocalTeam = isOwnedByLocalTeam
            };
        }

        private static string[] ToArray(IReadOnlyList<TileCue> cues)
        {
            string[] result = new string[cues.Count];
            for (int i = 0; i < cues.Count; i++)
            {
                result[i] = cues[i].Key;
            }

            return result;
        }

        private static float[] ToSemitones(IReadOnlyList<TileCue> cues)
        {
            float[] result = new float[cues.Count];
            for (int i = 0; i < cues.Count; i++)
            {
                result[i] = cues[i].Semitones;
            }

            return result;
        }
    }
}
