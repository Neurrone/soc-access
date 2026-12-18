using System;
using System.Collections.Generic;
using System.Reflection;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Facade;
using SongsOfConquest.Common.Map.Cache;
using SongsOfConquestAccess.Scanner;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// THE FACTS THE CLUSTERS ARE BUILT FROM (clusters-plan.md): where a thing is interacted
    /// through, which commander guards it by the game's own tooltip rule, which ground a wielder
    /// crosses, and whether the selected wielder still has a reason to go. Read once per snapshot
    /// through <see cref="CreateClusterFacts"/>, never per frame.
    /// </summary>
    public sealed partial class AdventureMapAdapter
    {
        // The level facade keeps its cache manager to itself, and the map-entity cache, the one
        // that knows what an object costs to cross, is on no facade interface.
        private static readonly FieldInfo LevelCacheManagerField =
            typeof(CommonLevelFacade).GetField("_cacheManager", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>The facts as they stand now, cached for one snapshot's clustering.</summary>
        public IScannerClusterFacts CreateClusterFacts()
        {
            return new ClusterFacts(this);
        }

        private static readonly MethodInfo EntityCostForTeamMethod =
            typeof(IMapEntityMapCache).GetMethod("GetForTeam", new[] { typeof(Vector2Int), typeof(int) });

        /// <summary>What the map's objects add to a tile's cost for a team: the map-entity cache's
        /// GetForTeam, bound once. Called through a delegate because its interface derives from one
        /// in an assembly the mod does not reference.</summary>
        private Func<Vector2Int, int, float> GetMapEntityCost()
        {
            try
            {
                ICacheManager manager = _facade != null && _facade.Level is CommonLevelFacade && LevelCacheManagerField != null
                    ? LevelCacheManagerField.GetValue(_facade.Level) as ICacheManager
                    : null;
                object cache = manager != null ? manager.GetMapEntityCache() : null;
                return cache != null && EntityCostForTeamMethod != null
                    ? (Func<Vector2Int, int, float>)Delegate.CreateDelegate(typeof(Func<Vector2Int, int, float>), cache, EntityCostForTeamMethod)
                    : null;
            }
            catch (Exception exception)
            {
                LogFailureOnce("reading the map-entity cache", exception);
                return null;
            }
        }

        private sealed class ClusterFacts : IScannerClusterFacts
        {
            private readonly AdventureMapAdapter _map;
            private readonly ICommanderState _selected;
            private readonly int _team;
            private readonly Func<Vector2Int, int, float> _entityCost;
            private readonly Dictionary<Vector2Int, bool> _walkable = new Dictionary<Vector2Int, bool>();
            private readonly Dictionary<int, ICommanderState> _commanders = new Dictionary<int, ICommanderState>();

            // The commanders the game's tooltip calls a guard, in the facade's own order: alive, not
            // in partnership with the selected wielder's team, and seen by the team now.
            private readonly List<ICommanderState> _guards = new List<ICommanderState>();

            public ClusterFacts(AdventureMapAdapter map)
            {
                _map = map;
                _selected = map._selectionHandler != null ? map._selectionHandler.SelectedCommander : null;
                _team = map._facade != null && map._facade.Teams != null ? map.GetLocalTeamId() : -1;
                _entityCost = map.GetMapEntityCost();
                IEnumerable<ICommanderState> commanders = map._facade != null && map._facade.Commanders != null ? map._facade.Commanders.All : null;
                if (commanders == null)
                {
                    return;
                }

                foreach (ICommanderState commander in commanders)
                {
                    if (commander == null)
                    {
                        continue;
                    }

                    _commanders[commander.Id] = commander;
                    if (_selected != null
                        && commander.IsAlive
                        && map._facade.Teams != null
                        && !map._facade.Teams.IsInPartnership(commander.TeamId, _selected.TeamId)
                        && map.IsCommanderVisibleNow(commander))
                    {
                        _guards.Add(commander);
                    }
                }
            }

            public bool TryGetInteractionTiles(int id, List<Vector2Int> tiles, out Vector2Int origin)
            {
                origin = Vector2Int.zero;
                if (_commanders.ContainsKey(id))
                {
                    return false;
                }

                IMapEntity entity = _map.TryGetMapEntity(id);
                if (entity == null)
                {
                    return false;
                }

                origin = entity.Position;
                IInteractableComponent interactable;
                ILocationComponent location;
                if (entity.TryGetComponent<IInteractableComponent>(out interactable)
                    && interactable.CalculatedInteractionPoints != null
                    && interactable.CalculatedInteractionPoints.Length > 0)
                {
                    tiles.AddRange(interactable.CalculatedInteractionPoints);
                }
                else if (entity.TryGetComponent<ILocationComponent>(out location)
                    && location.CalculatedBlockingPoints != null
                    && location.CalculatedBlockingPoints.Length > 0)
                {
                    tiles.AddRange(location.CalculatedBlockingPoints);
                }
                else
                {
                    tiles.Add(entity.Position);
                }

                return true;
            }

            /// <summary>
            /// AdventureTooltipManager's "Guarded": a living commander not in partnership with the
            /// selected wielder's team, on a tile next to the object's position within the allowed
            /// height difference, the first such in the facade's order; nothing without a selected
            /// wielder. Only while the object is in sight, where the game would show its tooltip, and
            /// only by a commander the team sees now.
            /// </summary>
            public int GetGuard(int id)
            {
                ICommanderState commander;
                if (_commanders.TryGetValue(id, out commander))
                {
                    return _guards.Contains(commander) ? id : ScannerClusterPoint.NoGuard;
                }

                IMapEntity entity = _map.TryGetMapEntity(id);
                if (entity == null || _guards.Count == 0 || !_map.CanExposeMapEntityTooltipDetails(entity))
                {
                    return ScannerClusterPoint.NoGuard;
                }

                for (int i = 0; i < _guards.Count; i++)
                {
                    Vector2Int from = _guards[i].Position;
                    if (Math.Abs(from.x - entity.Position.x) <= 1
                        && Math.Abs(from.y - entity.Position.y) <= 1
                        && _map._facade.Level.AreNeighboursWithValidElevationDifference(from, entity.Position))
                    {
                        return _guards[i].Id;
                    }
                }

                return ScannerClusterPoint.NoGuard;
            }

            public string GetGuardName(int commanderId)
            {
                ICommanderState commander;
                return _commanders.TryGetValue(commanderId, out commander)
                    ? AdventureMapEntityLabel.GetCommanderName(_map._facade, commander)
                    : null;
            }

            /// <summary>
            /// Explored, and finite over the terrain and the map's objects. Not GetTravelCost: its
            /// dynamic cache blocks every non-allied army's square, seen or not, which would tell the
            /// player where armies they cannot see stand.
            /// </summary>
            public bool IsWalkable(Vector2Int tile)
            {
                bool walkable;
                if (_walkable.TryGetValue(tile, out walkable))
                {
                    return walkable;
                }

                walkable = _team >= 0
                    && _map.IsWithinMap(tile)
                    && _map.IsPointExplored(tile, _team)
                    && !float.IsInfinity(_map._facade.Level.GetStaticTravelCost(_team, tile)
                        + (_entityCost != null ? _entityCost(tile, _team) : 0f));
                _walkable.Add(tile, walkable);
                return walkable;
            }

            /// <summary>The rule the reachable list excludes by: a pickup this wielder visited, a
            /// spent structure not ours, a resource generator we own.</summary>
            public bool IsRelevant(int id)
            {
                if (_commanders.ContainsKey(id))
                {
                    return true;
                }

                IMapEntity entity = _map.TryGetMapEntity(id);
                return entity == null
                    || !_map.ShouldExcludeReachableMapEntity(entity, _selected, _selected != null ? _selected.TeamId : _team);
            }
        }
    }
}
