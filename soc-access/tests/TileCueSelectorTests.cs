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
        [TestMethod]
        public void NullTilesProduceNoCues()
        {
            Assert.AreEqual(0, TileCueSelector.ForAdventureTile(null).Count);
            Assert.AreEqual(0, TileCueSelector.ForCombatTile(null, isEnemyTroop: false, isActingTroop: false, isThreatened: false).Count);
            Assert.AreEqual(0, TileCueSelector.ForTroopPlacementTile(null, isOwnTroop: false).Count);
        }

        /// <summary>Every terrain kind has a recorded sound of its own family, and a plain tile is that
        /// sound alone.</summary>
        [TestMethod]
        public void EveryTerrainKindMapsToOneRecordedGroundCue()
        {
            foreach (AdventureTerrainKind terrain in Enum.GetValues(typeof(AdventureTerrainKind)))
            {
                string cue = TileCueSelector.ForTerrain(terrain);
                CueDefinition definition = CueLibrary.GetCue(cue);
                Assert.IsNotNull(definition, terrain + " mapped to unknown cue " + cue);
                Assert.AreEqual(CueCategory.Terrain, definition.Category, terrain.ToString());

                IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(ExploredTile(terrain));
                Assert.AreEqual(1, cues.Count, terrain + " produced more than one cue");
                Assert.AreEqual(cue, cues[0].Key);
                Assert.IsFalse(cues[0].IsStinger);
            }
        }

        [TestMethod]
        public void TerrainFamiliesFollowThePlannedGrouping()
        {
            AssertTerrainCue(CueLibrary.TerrainGrass, AdventureTerrainKind.Grass, AdventureTerrainKind.Unknown);
            AssertTerrainCue(CueLibrary.TerrainDirt, AdventureTerrainKind.Dirt);
            AssertTerrainCue(CueLibrary.TerrainSand, AdventureTerrainKind.Sand);
            AssertTerrainCue(CueLibrary.TerrainRoad, AdventureTerrainKind.Road, AdventureTerrainKind.DirtRoad);
            AssertTerrainCue(CueLibrary.TerrainPaving, AdventureTerrainKind.CobblestoneRoad);
            AssertTerrainCue(CueLibrary.TerrainBridge, AdventureTerrainKind.Bridge);
            AssertTerrainCue(CueLibrary.TerrainWater, AdventureTerrainKind.Water, AdventureTerrainKind.ShallowWater, AdventureTerrainKind.DeepWater, AdventureTerrainKind.WaterEdge);
            AssertTerrainCue(CueLibrary.TerrainTrees, AdventureTerrainKind.AridTrees, AdventureTerrainKind.TemperateTrees, AdventureTerrainKind.BirchForest, AdventureTerrainKind.Magnolia);
            AssertTerrainCue(CueLibrary.TerrainBamboo, AdventureTerrainKind.Bamboo);
            AssertTerrainCue(CueLibrary.TerrainMagic, AdventureTerrainKind.FaeyForest);
            AssertTerrainCue(CueLibrary.TerrainMountain, AdventureTerrainKind.Mountain);
            AssertTerrainCue(CueLibrary.TerrainRocks, AdventureTerrainKind.Obstruction);
            AssertTerrainCue(CueLibrary.TerrainWall, AdventureTerrainKind.Wall);
            AssertTerrainCue(CueLibrary.TerrainPalisade, AdventureTerrainKind.Palisade, AdventureTerrainKind.FortifiedGate, AdventureTerrainKind.Barricade);
            AssertTerrainCue(CueLibrary.TerrainRuins, AdventureTerrainKind.Ruins, AdventureTerrainKind.Tombstones);
            AssertTerrainCue(CueLibrary.TerrainFire, AdventureTerrainKind.Torch, AdventureTerrainKind.Campfire);
            AssertTerrainCue(CueLibrary.TerrainStructures, AdventureTerrainKind.Structures, AdventureTerrainKind.HuntingCamp, AdventureTerrainKind.MidsummerDecorations);
            AssertTerrainCue(CueLibrary.TerrainSnow, AdventureTerrainKind.WinterDecorations);
            AssertTerrainCue(CueLibrary.TerrainFarmland, AdventureTerrainKind.Farmland);
            AssertTerrainCue(CueLibrary.TerrainStumps, AdventureTerrainKind.Deforestation);
            AssertTerrainCue(CueLibrary.TerrainExcavation, AdventureTerrainKind.Excavation);
            AssertTerrainCue(CueLibrary.TerrainBodies, AdventureTerrainKind.DeadBodies, AdventureTerrainKind.DeadSoldiers);
            AssertTerrainCue(CueLibrary.TerrainBones, AdventureTerrainKind.Bones, AdventureTerrainKind.DragonBones);
            AssertTerrainCue(CueLibrary.TerrainFishing, AdventureTerrainKind.FishingSpot);
        }

        [TestMethod]
        public void EffectsLayerTheirSoundOverTheGround()
        {
            AssertEffect(AdventureEffectKind.Fireflies, CueLibrary.TerrainFireflies);
            AssertEffect(AdventureEffectKind.BurnMarks, CueLibrary.TerrainFire);
            AssertEffect(AdventureEffectKind.Smoke, CueLibrary.TerrainFire);
            AssertEffect(AdventureEffectKind.Wildfire, CueLibrary.TerrainFire);
            AssertEffect(AdventureEffectKind.Fog, CueLibrary.TerrainFog);
            AssertEffect(AdventureEffectKind.RaysOfLight, CueLibrary.TerrainLight);
            AssertEffect(AdventureEffectKind.Snow, CueLibrary.TerrainSnow);
            Assert.IsNull(TileCueSelector.ForEffect(AdventureEffectKind.Unknown));
        }

        [TestMethod]
        public void AnEffectThatIsAlsoTheGroundSoundsOnce()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.WinterDecorations);
            tile.Effect = AdventureEffectKind.Snow;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainSnow }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void ATileOutOfSightLaysFogUnderItsGround()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Sand);
            tile.IsVisible = false;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainSand, CueLibrary.TerrainFog }, ToArray(cues));
            Assert.IsFalse(cues[1].IsStinger, "the fog plays with the ground, not after it");
        }

        [TestMethod]
        public void AFoggedTileOutOfSightPlaysTheFogOnce()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsVisible = false;
            tile.Effect = AdventureEffectKind.Fog;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.TerrainFog }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void AnUnexploredTileIsSilent()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsExplored = false;
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);
            tile.EntityCategory = AdventureEntityCategory.Pickup;

            Assert.AreEqual(0, TileCueSelector.ForAdventureTile(tile, elevationReference: 0).Count);
        }

        [TestMethod]
        public void AStepUpOrDownGlidesByTheLevelsClimbed()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Elevation = 4;

            IReadOnlyList<TileCue> up = TileCueSelector.ForAdventureTile(tile, elevationReference: 1);
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.ElevationUp }, ToArray(up));
            Assert.IsTrue(up[1].IsStinger);
            Assert.AreEqual(3, up[1].GlideSteps);

            IReadOnlyList<TileCue> down = TileCueSelector.ForAdventureTile(tile, elevationReference: 6);
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.ElevationDown }, ToArray(down));
            Assert.AreEqual(2, down[1].GlideSteps);
        }

        [TestMethod]
        public void LevelGroundOrNoReferenceHasNoGlide()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Elevation = 4;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass }, ToArray(TileCueSelector.ForAdventureTile(tile, elevationReference: 4)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void GroundNothingWalksOnHasNoGlide()
        {
            AdventureMapTile water = ExploredTile(AdventureTerrainKind.WaterEdge);
            water.IsImpassable = true;
            water.Elevation = 3;
            AdventureMapTile mountain = ExploredTile(AdventureTerrainKind.Mountain);
            mountain.Elevation = 5;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainWater }, ToArray(TileCueSelector.ForAdventureTile(water, elevationReference: 0)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainMountain }, ToArray(TileCueSelector.ForAdventureTile(mountain, elevationReference: 0)));
        }

        [TestMethod]
        public void TheGlideNeverSpansMoreThanTheMapsHeights()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Elevation = 20;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile, elevationReference: 0);

            Assert.AreEqual(CueLibrary.MaxGlideSteps, cues[1].GlideSteps);
        }

        [TestMethod]
        public void ImpassableOpenGroundThuds()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsImpassable = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void WhatBlocksATileIsHeardAsItselfRatherThanAThud()
        {
            AdventureMapTile water = ExploredTile(AdventureTerrainKind.WaterEdge);
            water.IsImpassable = true;
            AdventureMapTile trees = ExploredTile(AdventureTerrainKind.TemperateTrees);
            trees.IsImpassable = true;
            AdventureMapTile palisade = ExploredTile(AdventureTerrainKind.Palisade);
            palisade.IsImpassable = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainWater }, ToArray(TileCueSelector.ForAdventureTile(water)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainTrees }, ToArray(TileCueSelector.ForAdventureTile(trees)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainPalisade }, ToArray(TileCueSelector.ForAdventureTile(palisade)));
        }

        [TestMethod]
        public void BlockedFlagKeepsTheTerrainCue()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Sand);
            tile.IsBlocked = true;

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainSand }, ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void AnOccupiedImpassableTileKeepsItsGroundAndItsMarker()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.IsImpassable = true;
            tile.MapEntityId = 7;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Enemy;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.EntityEnemy }, ToArray(cues));
            Assert.IsTrue(cues[1].IsStinger);
        }

        [TestMethod]
        public void CommanderRelationshipSelectsTheStinger()
        {
            AssertCommander(ScannerResultRelationship.Friendly, true, CueLibrary.EntityFriendly);
            AssertCommander(ScannerResultRelationship.Friendly, false, CueLibrary.EntityFriendly);
            AssertCommander(ScannerResultRelationship.Enemy, false, CueLibrary.EntityEnemy);
            AssertCommander(ScannerResultRelationship.Neutral, false, null);
        }

        /// <summary>A wielder stands on the ground: the ground plays, then the wielder stinger, then
        /// whose it is.</summary>
        [TestMethod]
        public void AWielderLayersItsStingersOverTheGround()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(ScannerResultRelationship.Friendly, isOwnedByLocalTeam: true);
            tile.EntityCategory = AdventureEntityCategory.Wielder;
            tile.Elevation = 2;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile, elevationReference: 1);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainRoad, CueLibrary.ElevationUp, CueLibrary.SweepWielder, CueLibrary.EntityFriendly },
                ToArray(cues));
            CollectionAssert.AreEqual(new[] { false, true, true, true }, ToStingerFlags(cues));
        }

        /// <summary>A settlement, a resource deposit or a pickup is its tile's sound, with its marker
        /// over it.</summary>
        [TestMethod]
        public void ACategorisedEntityIsItsTilesSound()
        {
            AdventureMapTile generator = ExploredTile(AdventureTerrainKind.Sand);
            generator.MapEntityId = 2;
            generator.MapEntityRelationshipKind = ScannerResultRelationship.Enemy;
            generator.EntityCategory = AdventureEntityCategory.ResourceDeposit;

            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(generator);

            CollectionAssert.AreEqual(new[] { CueLibrary.SweepResource, CueLibrary.EntityEnemy }, ToArray(cues));
            CollectionAssert.AreEqual(new[] { false, true }, ToStingerFlags(cues));
        }

        [TestMethod]
        public void ACategorisedEntityOnImpassableGroundIsStillItsOwnSound()
        {
            AdventureMapTile settlement = ExploredTile(AdventureTerrainKind.Mountain);
            settlement.IsImpassable = true;
            settlement.MapEntityId = 3;
            settlement.MapEntityRelationshipKind = ScannerResultRelationship.Neutral;
            settlement.EntityCategory = AdventureEntityCategory.Settlement;

            CollectionAssert.AreEqual(new[] { CueLibrary.SweepSettlement }, ToArray(TileCueSelector.ForAdventureTile(settlement)));
        }

        [TestMethod]
        public void TheSweepPingsAnEntityWithoutItsGround()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.SweepWielder, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForEntityCategory(AdventureEntityCategory.Wielder, tile)));
            CollectionAssert.AreEqual(
                new[] { CueLibrary.SweepPickup },
                ToArray(TileCueSelector.ForEntityCategory(AdventureEntityCategory.Pickup, ExploredTile(AdventureTerrainKind.Grass))));
            Assert.AreEqual(0, TileCueSelector.ForEntityCategory(AdventureEntityCategory.None, tile).Count);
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
        public void CommanderTakesPrecedenceOverTheMapEntity()
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Grass);
            tile.Commander = Commander(ScannerResultRelationship.Enemy, isOwnedByLocalTeam: false);
            tile.MapEntityId = 7;
            tile.MapEntityRelationshipKind = ScannerResultRelationship.Friendly;

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGrass, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForAdventureTile(tile)));
        }

        [TestMethod]
        public void OpenBattlefieldGroundIsGrassAndStoneworkIsPaving()
        {
            Assert.AreEqual(CueLibrary.TerrainGrass, Ground(new CombatTile(new Vector2Int(2, 2))));
            Assert.AreEqual(CueLibrary.TerrainGrass, Ground(new CombatTile(new Vector2Int(2, 2)) { Kind = BattlefieldCellKind.Elevated, Elevation = 2 }));
            Assert.AreEqual(CueLibrary.TerrainPaving, Ground(new CombatTile(new Vector2Int(2, 2)) { Kind = BattlefieldCellKind.Wall }));
            Assert.AreEqual(CueLibrary.TerrainPaving, Ground(new CombatTile(new Vector2Int(2, 2)) { Kind = BattlefieldCellKind.Tower }));
            Assert.AreEqual(CueLibrary.TerrainPaving, Ground(new CombatTile(new Vector2Int(2, 2)) { Kind = BattlefieldCellKind.Stairs }));
            Assert.AreEqual(CueLibrary.TerrainRuins, Ground(new CombatTile(new Vector2Int(2, 2)) { HasDebris = true }));
        }

        [TestMethod]
        public void TroopsLayerTheirStingersOverTheGround()
        {
            CombatTile tile = new CombatTile(new Vector2Int(3, 4)) { TroopId = 11 };

            IReadOnlyList<TileCue> ally = TileCueSelector.ForCombatTile(tile, isEnemyTroop: false, isActingTroop: false, isThreatened: false);
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.EntityFriendly }, ToArray(ally));
            Assert.IsTrue(ally[1].IsStinger);

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGrass, CueLibrary.EntityEnemy, CueLibrary.HexActive },
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: true, isThreatened: false)));
        }

        /// <summary>A blocked tile is any tile the acting troop cannot walk onto, so a troop or an
        /// attackable thing stood on every one, and only statically unwalkable ground is an obstacle.
        /// </summary>
        [TestMethod]
        public void OnlyImpassableCombatTilesSoundAsObstacles()
        {
            CombatTile impassable = new CombatTile(new Vector2Int(1, 1)) { IsImpassable = true };
            CombatTile blocked = new CombatTile(new Vector2Int(1, 2)) { IsBlocked = true };
            CombatTile withEntity = new CombatTile(new Vector2Int(1, 3)) { EntityId = 5 };

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForCombatTile(impassable, false, false, false)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass }, ToArray(TileCueSelector.ForCombatTile(blocked, false, false, false)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass }, ToArray(TileCueSelector.ForCombatTile(withEntity, false, false, false)));
        }

        [TestMethod]
        public void ABattlefieldObstacleIsHeardAsWhatItIs()
        {
            AssertObstacle(BattlefieldObstacleKind.Rock, 0, CueLibrary.TerrainRocks);
            AssertObstacle(BattlefieldObstacleKind.Growth, 0, CueLibrary.TerrainBushes);
            AssertObstacle(BattlefieldObstacleKind.Growth, 3, CueLibrary.TerrainMushrooms);
            AssertObstacle(BattlefieldObstacleKind.Growth, 5, CueLibrary.TerrainMushrooms);
            AssertObstacle(BattlefieldObstacleKind.Manufactured, 0, CueLibrary.TerrainRuins);
            AssertObstacle(BattlefieldObstacleKind.Manufactured, 5, CueLibrary.TerrainMushrooms);
            AssertObstacle(BattlefieldObstacleKind.Light, 0, CueLibrary.TerrainFire);
            AssertObstacle(BattlefieldObstacleKind.Light, 2, CueLibrary.TerrainFire);
            AssertObstacle(BattlefieldObstacleKind.Light, 4, CueLibrary.TerrainFire);
            AssertObstacle(BattlefieldObstacleKind.Light, 1, CueLibrary.TerrainMagic);
            AssertObstacle(BattlefieldObstacleKind.Light, 6, CueLibrary.TerrainMagic);
            AssertObstacle(BattlefieldObstacleKind.Fire, 0, CueLibrary.TerrainFire);
            AssertObstacle(BattlefieldObstacleKind.Water, 0, CueLibrary.TerrainWater);
            AssertObstacle(BattlefieldObstacleKind.Gatepost, 0, CueLibrary.TerrainWall);
            AssertObstacle(BattlefieldObstacleKind.Other, 0, CueLibrary.TerrainImpassable);
        }

        /// <summary>Ground no troop will ever stand on thuds alone, on either board: a cliff and
        /// unreachable ground are walkable and still out of reach, and an obstacle with no name is
        /// nothing more than blocked. No slope, no warning.</summary>
        [TestMethod]
        public void GroundNoTroopCanStandOnThudsAlone()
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
                CollectionAssert.AreEqual(
                    new[] { CueLibrary.TerrainImpassable },
                    ToArray(TileCueSelector.ForCombatTile(combat[i], false, false, isThreatened: true, elevationReference: 0)));
                CollectionAssert.AreEqual(
                    new[] { CueLibrary.TerrainImpassable },
                    ToArray(TileCueSelector.ForTroopPlacementTile(placement[i], isOwnTroop: false, elevationReference: 0)));
            }
        }

        [TestMethod]
        public void AHexStepGlidesFromTheHexLeft()
        {
            CombatTile tile = new CombatTile(new Vector2Int(2, 2)) { Elevation = 2, TroopId = 4 };

            IReadOnlyList<TileCue> cues = TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: false, elevationReference: 0);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.ElevationUp, CueLibrary.EntityEnemy }, ToArray(cues));
            Assert.AreEqual(2, cues[1].GlideSteps);
        }

        [TestMethod]
        public void TheThreatWarningIsTheFirstStinger()
        {
            CombatTile tile = new CombatTile(new Vector2Int(4, 5)) { Elevation = 0 };

            IReadOnlyList<TileCue> cues = TileCueSelector.ForCombatTile(tile, false, false, isThreatened: true, elevationReference: 2);

            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass, CueLibrary.HexDanger, CueLibrary.ElevationDown }, ToArray(cues));
            CollectionAssert.AreEqual(new[] { false, true, true }, ToStingerFlags(cues));
        }

        [TestMethod]
        public void OccupiedHexesNeverWarnEvenWhenTheCallerSaysThreatened()
        {
            CombatTile tile = new CombatTile(new Vector2Int(5, 5)) { TroopId = 9, Elevation = 1 };

            CollectionAssert.AreEqual(
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: false)),
                ToArray(TileCueSelector.ForCombatTile(tile, isEnemyTroop: true, isActingTroop: false, isThreatened: true)));
        }

        [TestMethod]
        public void TroopPlacementTilesAreGrassWithTheirTroopOverIt()
        {
            TroopPlacementTile own = new TroopPlacementTile(new Vector2Int(1, 1)) { TroopId = 3, Elevation = 1 };
            TroopPlacementTile enemy = new TroopPlacementTile(new Vector2Int(1, 2)) { TroopId = 4 };
            TroopPlacementTile empty = new TroopPlacementTile(new Vector2Int(2, 3));
            TroopPlacementTile withEntity = new TroopPlacementTile(new Vector2Int(2, 2)) { EntityId = 9 };

            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGrass, CueLibrary.ElevationUp, CueLibrary.EntityFriendly },
                ToArray(TileCueSelector.ForTroopPlacementTile(own, isOwnTroop: true, elevationReference: 0)));
            CollectionAssert.AreEqual(
                new[] { CueLibrary.TerrainGrass, CueLibrary.EntityEnemy },
                ToArray(TileCueSelector.ForTroopPlacementTile(enemy, isOwnTroop: false)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainGrass }, ToArray(TileCueSelector.ForTroopPlacementTile(empty, false)));
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainImpassable }, ToArray(TileCueSelector.ForTroopPlacementTile(withEntity, false)));
        }

        /// <summary>The ground starts at once; the stingers start a moment after it and one after
        /// another.</summary>
        [TestMethod]
        public void StingersFollowTheGroundOneAfterAnother()
        {
            TileCue[] cues =
            {
                new TileCue(CueLibrary.TerrainGrass, 0f),
                new TileCue(CueLibrary.TerrainFog, 0f),
                TileCue.Stinger(CueLibrary.ElevationUp),
                TileCue.Stinger(CueLibrary.EntityFriendly)
            };

            float[] delays = CueLibrary.ComputeDelaySeconds(cues, key => key == CueLibrary.ElevationUp ? 0.25f : 0.1f);

            Assert.AreEqual(0f, delays[0]);
            Assert.AreEqual(0f, delays[1]);
            Assert.AreEqual(CueLibrary.StingerOffsetSeconds, delays[2], 0.0001f);
            Assert.AreEqual(CueLibrary.StingerOffsetSeconds + 0.25f + CueLibrary.StackGapSeconds, delays[3], 0.0001f);
        }

        [TestMethod]
        public void ASilencedStingerTakesNoRoom()
        {
            TileCue[] cues =
            {
                new TileCue(CueLibrary.TerrainGrass, 0f),
                TileCue.Stinger(CueLibrary.ElevationUp),
                TileCue.Stinger(CueLibrary.EntityFriendly)
            };

            float[] delays = CueLibrary.ComputeDelaySeconds(cues, key => key == CueLibrary.ElevationUp ? 0f : 0.1f);

            Assert.AreEqual(delays[1], delays[2], "a disabled glide must not delay the marker");
        }

        /// <summary>A stack with no ground - a wielder pinged by the sweep - has nothing to wait for.
        /// </summary>
        [TestMethod]
        public void StingersWithoutGroundStartAtOnce()
        {
            TileCue[] cues = { TileCue.Stinger(CueLibrary.SweepWielder), TileCue.Stinger(CueLibrary.EntityEnemy) };

            float[] delays = CueLibrary.ComputeDelaySeconds(cues, key => 0.06f);

            Assert.AreEqual(0f, delays[0]);
            Assert.AreEqual(0.06f + CueLibrary.StackGapSeconds, delays[1], 0.0001f);
        }

        private static void AssertCommander(ScannerResultRelationship relationship, bool owned, string expectedCue)
        {
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Road);
            tile.Commander = Commander(relationship, owned);

            string[] expected = expectedCue == null
                ? new[] { CueLibrary.TerrainRoad }
                : new[] { CueLibrary.TerrainRoad, expectedCue };
            CollectionAssert.AreEqual(expected, ToArray(TileCueSelector.ForAdventureTile(tile)), relationship.ToString());
        }

        private static void AssertEffect(AdventureEffectKind effect, string expectedCue)
        {
            Assert.AreEqual(expectedCue, TileCueSelector.ForEffect(effect), effect.ToString());
            AdventureMapTile tile = ExploredTile(AdventureTerrainKind.Dirt);
            tile.Effect = effect;
            IReadOnlyList<TileCue> cues = TileCueSelector.ForAdventureTile(tile);
            CollectionAssert.AreEqual(new[] { CueLibrary.TerrainDirt, expectedCue }, ToArray(cues), effect.ToString());
            Assert.IsFalse(cues[1].IsStinger, effect.ToString());
        }

        private static void AssertObstacle(BattlefieldObstacleKind kind, int theme, string expectedCue)
        {
            CombatTile tile = new CombatTile(new Vector2Int(1, 1))
            {
                IsImpassable = true,
                Kind = BattlefieldCellKind.Impassable,
                Obstacle = new BattlefieldObstacle(kind, theme, 1)
            };

            CollectionAssert.AreEqual(
                new[] { expectedCue },
                ToArray(TileCueSelector.ForCombatTile(tile, false, false, false)),
                kind + " theme " + theme);
        }

        private static string Ground(CombatTile tile)
        {
            return TileCueSelector.ForCombatTile(tile, false, false, false)[0].Key;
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

        private static bool[] ToStingerFlags(IReadOnlyList<TileCue> cues)
        {
            bool[] result = new bool[cues.Count];
            for (int i = 0; i < cues.Count; i++)
            {
                result[i] = cues[i].IsStinger;
            }

            return result;
        }
    }
}
