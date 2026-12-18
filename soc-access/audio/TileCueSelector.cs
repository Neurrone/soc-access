using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Battlefields;
using SongsOfConquestAccess.Scanner;

namespace SongsOfConquestAccess.Audio
{
    /// <summary>
    /// Pure mapping from a tile snapshot to the cues describing it, in play order.
    /// Relationship and acting-troop facts come from the caller's adapter so this stays testable.
    ///
    /// Every tile is sounded in two layers (<see cref="TileCue"/>). The ground layer is what the
    /// tile is made of and what lies over it: one recorded sound for the ground or what stands on
    /// it, the weather over it, and the fog where the tile is out of sight. The stingers follow it:
    /// the slope from the tile the cursor left, a wielder, whose the occupant is, and on a
    /// battlefield the threat and the acting troop.
    /// </summary>
    public static class TileCueSelector
    {
        private static readonly TileCue[] NoCues = new TileCue[0];

        /// <summary>
        /// The cues for a map tile. <paramref name="elevationReference"/> is the height of the tile
        /// the cursor came from: a step up or down glides, and a null reference (a landing on the
        /// map from elsewhere) has no slope to sound. An unexplored tile is silent.
        /// </summary>
        public static IReadOnlyList<TileCue> ForAdventureTile(AdventureMapTile tile, byte? elevationReference = null)
        {
            if (tile == null || !tile.IsExplored)
            {
                return NoCues;
            }

            List<TileCue> cues = new List<TileCue>(5);

            // A settlement, a resource deposit or a pickup is what its tile sounds like; anything
            // else stands on ground that keeps its own sound.
            string entitySound = EntitySoundKey(tile.EntityCategory);
            string ground = entitySound ?? GroundCueKey(tile);
            cues.Add(new TileCue(ground, 0f));

            string effect = ForEffect(tile.Effect);
            if (effect != null && effect != ground)
            {
                cues.Add(new TileCue(effect, 0f));
            }

            if (!tile.IsVisible && ground != CueLibrary.TerrainFog && effect != CueLibrary.TerrainFog)
            {
                cues.Add(new TileCue(CueLibrary.TerrainFog, 0f));
            }

            // The slope is sounded where something can stand: open ground, or an occupant's tile
            // (the game flags those impassable too). Water, trees and the rest of what nothing
            // walks on keep their own sound alone.
            if (HasOccupant(tile) || !IsAdventureTileImpassable(tile))
            {
                AddGlide(cues, tile.Elevation, elevationReference);
            }

            if (tile.EntityCategory == AdventureEntityCategory.Wielder)
            {
                cues.Add(TileCue.Stinger(CueLibrary.SweepWielder));
            }

            AddAffiliation(cues, tile);
            return cues;
        }

        /// <summary>
        /// How the sonar sweep and a scanner result ping a categorised entity: a settlement, a
        /// resource deposit or a pickup by its own recording, a wielder by its stinger, then the
        /// affiliation marker. Empty for anything the sweep does not name. The tile only supplies
        /// the affiliation marker.
        /// </summary>
        public static IReadOnlyList<TileCue> ForEntityCategory(AdventureEntityCategory category, AdventureMapTile tile)
        {
            List<TileCue> cues = new List<TileCue>(2);
            string sound = EntitySoundKey(category);
            if (sound != null)
            {
                cues.Add(new TileCue(sound, 0f));
            }
            else if (category == AdventureEntityCategory.Wielder)
            {
                cues.Add(TileCue.Stinger(CueLibrary.SweepWielder));
            }
            else
            {
                return NoCues;
            }

            AddAffiliation(cues, tile);
            return cues;
        }

        /// <summary>The recording a categorised entity's tile plays in place of its ground; null for
        /// a wielder, who stands on the ground, and for anything uncategorised.</summary>
        public static string EntitySoundKey(AdventureEntityCategory category)
        {
            switch (category)
            {
                case AdventureEntityCategory.Settlement:
                    return CueLibrary.SweepSettlement;
                case AdventureEntityCategory.ResourceDeposit:
                    return CueLibrary.SweepResource;
                case AdventureEntityCategory.Pickup:
                    return CueLibrary.SweepPickup;
                default:
                    return null;
            }
        }

        /// <summary>
        /// The cues for a battlefield hex. Open ground is grass, and the stone of a wall, a tower or
        /// a flight of stairs is paving. What blocks a hex is named by what it is (boulders, bushes,
        /// statues, torches, fire, water); a cliff, unreachable ground and an obstacle with no name
        /// thud. Nothing stands on a hex that blocks, so it has no stingers.
        /// </summary>
        public static IReadOnlyList<TileCue> ForCombatTile(
            CombatTile tile,
            bool isEnemyTroop,
            bool isActingTroop,
            bool isThreatened,
            byte? elevationReference = null)
        {
            if (tile == null)
            {
                return NoCues;
            }

            bool occupied = tile.Troop != null || tile.TroopId >= 0;
            if (!occupied && (tile.IsImpassable || IsOutOfReach(tile.Kind)))
            {
                return new[] { new TileCue(ForObstacle(tile.Kind, tile.Obstacle), 0f) };
            }

            List<TileCue> cues = new List<TileCue>(5);
            cues.Add(new TileCue(tile.HasDebris ? CueLibrary.TerrainRuins : ForBattlefieldGround(tile.Kind), 0f));

            // The warning is the first stinger, so the danger is heard before anything else on the
            // hex. Occupied hexes never warn, matching the speech formatter.
            if (!occupied && isThreatened)
            {
                cues.Add(TileCue.Stinger(CueLibrary.HexDanger));
            }

            AddGlide(cues, tile.Elevation, elevationReference);
            if (occupied)
            {
                cues.Add(TileCue.Stinger(isEnemyTroop ? CueLibrary.EntityEnemy : CueLibrary.EntityFriendly));
                if (isActingTroop)
                {
                    cues.Add(TileCue.Stinger(CueLibrary.HexActive));
                }
            }

            return cues;
        }

        /// <summary>The cues for a hex of the placement page. Its preview draws nothing that would
        /// name an obstacle, so a blocked hex thuds.</summary>
        public static IReadOnlyList<TileCue> ForTroopPlacementTile(TroopPlacementTile tile, bool isOwnTroop, byte? elevationReference = null)
        {
            if (tile == null)
            {
                return NoCues;
            }

            bool occupied = tile.Troop != null || tile.TroopId >= 0;
            if (!occupied && (tile.IsImpassable || tile.EntityId >= 0 || IsOutOfReach(tile.Kind)))
            {
                return new[] { new TileCue(CueLibrary.TerrainImpassable, 0f) };
            }

            List<TileCue> cues = new List<TileCue>(3);
            cues.Add(new TileCue(ForBattlefieldGround(tile.Kind), 0f));
            AddGlide(cues, tile.Elevation, elevationReference);
            if (occupied)
            {
                cues.Add(TileCue.Stinger(isOwnTroop ? CueLibrary.EntityFriendly : CueLibrary.EntityEnemy));
            }

            return cues;
        }

        /// <summary>The slope from <paramref name="reference"/> to <paramref name="elevation"/> as a
        /// stinger: a glide up or down, one step per level. Nothing on level ground or with no
        /// reference.</summary>
        public static void AddGlide(List<TileCue> cues, byte elevation, byte? reference)
        {
            if (!reference.HasValue || elevation == reference.Value)
            {
                return;
            }

            int levels = elevation - reference.Value;
            cues.Add(new TileCue(
                levels > 0 ? CueLibrary.ElevationUp : CueLibrary.ElevationDown,
                0f,
                isStinger: true,
                glideSteps: System.Math.Min(System.Math.Abs(levels), CueLibrary.MaxGlideSteps)));
        }

        /// <summary>Open battlefield ground is grass; the stonework a troop walks on is paving.
        /// </summary>
        private static string ForBattlefieldGround(BattlefieldCellKind kind)
        {
            switch (kind)
            {
                case BattlefieldCellKind.Wall:
                case BattlefieldCellKind.Tower:
                case BattlefieldCellKind.Stairs:
                    return CueLibrary.TerrainPaving;
                default:
                    return CueLibrary.TerrainGrass;
            }
        }

        /// <summary>
        /// What blocks a battlefield hex. The theme byte picks the prop a family is drawn as (0
        /// Arleon, 1 Loth, 2 Barya, 3 Rana, 4 Vanir, 5 Roots, 6 Yulan, 7 and anything unknown
        /// Arleon), as the words for them in <c>BattlefieldText</c> do: Rana's and the Roots'
        /// growth is mushrooms, the Roots' statues are giant mushrooms, and only the torches of
        /// Arleon, Barya and Vanir burn - the other lights glow.
        /// </summary>
        public static string ForObstacle(BattlefieldCellKind kind, BattlefieldObstacle obstacle)
        {
            if (IsOutOfReach(kind) || obstacle == null)
            {
                return CueLibrary.TerrainImpassable;
            }

            switch (obstacle.Kind)
            {
                case BattlefieldObstacleKind.Rock:
                    return CueLibrary.TerrainRocks;
                case BattlefieldObstacleKind.Growth:
                    return obstacle.Theme == 3 || obstacle.Theme == 5 ? CueLibrary.TerrainMushrooms : CueLibrary.TerrainBushes;
                case BattlefieldObstacleKind.Manufactured:
                    return obstacle.Theme == 5 ? CueLibrary.TerrainMushrooms : CueLibrary.TerrainRuins;
                case BattlefieldObstacleKind.Light:
                    return obstacle.Theme == 1 || obstacle.Theme == 3 || obstacle.Theme == 5 || obstacle.Theme == 6
                        ? CueLibrary.TerrainMagic
                        : CueLibrary.TerrainFire;
                case BattlefieldObstacleKind.Fire:
                    return CueLibrary.TerrainFire;
                case BattlefieldObstacleKind.Water:
                    return CueLibrary.TerrainWater;
                case BattlefieldObstacleKind.Gatepost:
                    return CueLibrary.TerrainWall;
                default:
                    return CueLibrary.TerrainImpassable;
            }
        }

        /// <summary>Ground a troop can walk on and can never be standing on: a cliff, which every
        /// step onto is two heights or more, and a pocket sealed off from the board. Both sound
        /// like the blocked ground they are, since that is all the thud claims.</summary>
        private static bool IsOutOfReach(BattlefieldCellKind kind)
        {
            return kind == BattlefieldCellKind.Cliff || kind == BattlefieldCellKind.Unreachable;
        }

        /// <summary>
        /// The tile's ground sound. Plain ground or a road that the game still marks impassable
        /// with nothing standing there thuds, because nothing in its sound says it cannot be
        /// walked; everything else that blocks (water, trees, a mountain, a wall) is heard as what
        /// it is, and that already says it.
        /// </summary>
        private static string GroundCueKey(AdventureMapTile tile)
        {
            string terrain = ForTerrain(tile.Terrain);
            return IsOpenGround(terrain) && !HasOccupant(tile) && IsAdventureTileImpassable(tile)
                ? CueLibrary.TerrainImpassable
                : terrain;
        }

        private static bool IsOpenGround(string key)
        {
            return key == CueLibrary.TerrainGrass
                || key == CueLibrary.TerrainDirt
                || key == CueLibrary.TerrainSand
                || key == CueLibrary.TerrainRoad
                || key == CueLibrary.TerrainPaving
                || key == CueLibrary.TerrainBridge;
        }

        public static string ForTerrain(AdventureTerrainKind terrain)
        {
            switch (terrain)
            {
                case AdventureTerrainKind.Road:
                case AdventureTerrainKind.DirtRoad:
                    return CueLibrary.TerrainRoad;
                case AdventureTerrainKind.CobblestoneRoad:
                    return CueLibrary.TerrainPaving;
                case AdventureTerrainKind.Bridge:
                    return CueLibrary.TerrainBridge;
                case AdventureTerrainKind.Dirt:
                    return CueLibrary.TerrainDirt;
                case AdventureTerrainKind.Sand:
                    return CueLibrary.TerrainSand;
                case AdventureTerrainKind.Water:
                case AdventureTerrainKind.ShallowWater:
                case AdventureTerrainKind.DeepWater:
                case AdventureTerrainKind.WaterEdge:
                    return CueLibrary.TerrainWater;
                case AdventureTerrainKind.AridTrees:
                case AdventureTerrainKind.TemperateTrees:
                case AdventureTerrainKind.BirchForest:
                case AdventureTerrainKind.Magnolia:
                    return CueLibrary.TerrainTrees;
                case AdventureTerrainKind.Bamboo:
                    return CueLibrary.TerrainBamboo;
                case AdventureTerrainKind.FaeyForest:
                    return CueLibrary.TerrainMagic;
                case AdventureTerrainKind.Mountain:
                    return CueLibrary.TerrainMountain;
                case AdventureTerrainKind.Obstruction:
                    return CueLibrary.TerrainRocks;
                case AdventureTerrainKind.Wall:
                    return CueLibrary.TerrainWall;
                case AdventureTerrainKind.Palisade:
                case AdventureTerrainKind.FortifiedGate:
                case AdventureTerrainKind.Barricade:
                    return CueLibrary.TerrainPalisade;
                case AdventureTerrainKind.Ruins:
                case AdventureTerrainKind.Tombstones:
                    return CueLibrary.TerrainRuins;
                case AdventureTerrainKind.Torch:
                case AdventureTerrainKind.Campfire:
                    return CueLibrary.TerrainFire;
                case AdventureTerrainKind.Structures:
                case AdventureTerrainKind.HuntingCamp:
                case AdventureTerrainKind.MidsummerDecorations:
                    return CueLibrary.TerrainStructures;
                case AdventureTerrainKind.WinterDecorations:
                    return CueLibrary.TerrainSnow;
                case AdventureTerrainKind.Farmland:
                    return CueLibrary.TerrainFarmland;
                case AdventureTerrainKind.Deforestation:
                    return CueLibrary.TerrainStumps;
                case AdventureTerrainKind.Excavation:
                    return CueLibrary.TerrainExcavation;
                case AdventureTerrainKind.DeadBodies:
                case AdventureTerrainKind.DeadSoldiers:
                    return CueLibrary.TerrainBodies;
                case AdventureTerrainKind.Bones:
                case AdventureTerrainKind.DragonBones:
                    return CueLibrary.TerrainBones;
                case AdventureTerrainKind.FishingSpot:
                    return CueLibrary.TerrainFishing;
                default:
                    return CueLibrary.TerrainGrass;
            }
        }

        /// <summary>The sound an effect brush lays over its tile; null for none. Smoke and burn
        /// marks are the fire that made them.</summary>
        public static string ForEffect(AdventureEffectKind effect)
        {
            switch (effect)
            {
                case AdventureEffectKind.Fireflies:
                    return CueLibrary.TerrainFireflies;
                case AdventureEffectKind.BurnMarks:
                case AdventureEffectKind.Smoke:
                case AdventureEffectKind.Wildfire:
                    return CueLibrary.TerrainFire;
                case AdventureEffectKind.Fog:
                    return CueLibrary.TerrainFog;
                case AdventureEffectKind.RaysOfLight:
                    return CueLibrary.TerrainLight;
                case AdventureEffectKind.Snow:
                    return CueLibrary.TerrainSnow;
                default:
                    return null;
            }
        }

        private static bool IsAdventureTileImpassable(AdventureMapTile tile)
        {
            return tile.IsImpassable
                || tile.Terrain == AdventureTerrainKind.Mountain
                || tile.Terrain == AdventureTerrainKind.Wall;
        }

        private static bool HasOccupant(AdventureMapTile tile)
        {
            return tile.Commander != null || tile.MapEntity != null || tile.MapEntityId.HasValue;
        }

        private static void AddAffiliation(List<TileCue> cues, AdventureMapTile tile)
        {
            string affiliation = AffiliationCueKey(tile);
            if (affiliation != null)
            {
                cues.Add(TileCue.Stinger(affiliation));
            }
        }

        /// <summary>The entity_* cue for whatever occupies the tile; null when nothing does or
        /// when the occupant is neutral.</summary>
        public static string AffiliationCueKey(AdventureMapTile tile)
        {
            if (tile == null)
            {
                return null;
            }

            if (tile.Commander != null)
            {
                return ForRelationship(tile.Commander.RelationshipKind, tile.Commander.IsOwnedByLocalTeam);
            }

            bool hasMapEntity = tile.MapEntity != null || tile.MapEntityId.HasValue;
            return hasMapEntity ? ForRelationship(tile.MapEntityRelationshipKind, false) : null;
        }

        /// <summary>
        /// The affiliation cue for a relationship. Read off the tile's relationship VALUE: the tile
        /// also carries the relationship as the localized words the map speaks, and a cue chosen by
        /// comparing those words back against the strings they came from would be deciding what to
        /// play from text written for a person to hear.
        /// </summary>
        private static string ForRelationship(ScannerResultRelationship relationship, bool isOwnedByLocalTeam)
        {
            if (isOwnedByLocalTeam || relationship == ScannerResultRelationship.Friendly)
            {
                return CueLibrary.EntityFriendly;
            }

            // Most map objects are neutral, so only ally and enemy are marked; silence keeps
            // affiliation audible where it matters and speech still names the entity.
            return relationship == ScannerResultRelationship.Enemy ? CueLibrary.EntityEnemy : null;
        }
    }
}
