using System;
using System.Collections.Generic;
using Lavapotion.Pathfinding;
using SongsOfConquest.Client.Gamestate;
using SongsOfConquest.Client.Gamestate.Facade;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Entities.Adventure;
using SongsOfConquest.Common.Gamestate;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// What ONE TEAM's own wielders and structures see, apart from the fog, which the game draws for
    /// the whole partnership. The game keeps no vision per team: <c>FogManager.RefreshFog</c> draws one
    /// circle per wielder and structure of the partnership, and <c>CommonLevelFacade.ExplorePoints</c>
    /// writes what any partner uncovers to every partner's exploration. Both are plain circles with no
    /// line of sight, so this asks the same circles of the one team's sources: a wielder's
    /// <c>Stats.ViewRadius</c> (which carries its skills and effects) around its tile, and a structure's
    /// view radius around the centre of its footprint (<c>MapEntityFogActor</c>).
    ///
    /// A team with no partners sees exactly what the fog shows, so for it every question is answered
    /// true and the fog alone decides.
    /// </summary>
    public sealed class AdventureOwnVision
    {
        private readonly IClientAdventureFacade _facade;
        private readonly List<VisionCircle> _wielders = new List<VisionCircle>();

        // The structures' circles, and the wider ones the game explores when a structure is claimed or
        // built: the same radius around every tile it blocks (CommonLevelFacade.ExploreMapEntity).
        private readonly List<VisionCircle> _structures = new List<VisionCircle>();
        private readonly List<VisionCircle> _structuresUncover = new List<VisionCircle>();

        // The same radius around the tile the game measures scouting from, the structure's position.
        private readonly List<VisionCircle> _structureScouts = new List<VisionCircle>();

        // Reading the structures walks every map entity. Who owns what, and how far it sees, changes
        // only when the game executes a command, so they are read again after one (Invalidate) or for
        // another team, and not for every fog update of a walk.
        private bool _structuresRead;
        private int _team = -1;

        public AdventureOwnVision(IClientAdventureFacade facade)
        {
            _facade = facade;
        }

        /// <summary>Whether the team shares its fog with another team, as of the last <see cref="Refresh"/>.</summary>
        public bool IsShared { get; private set; }

        /// <summary>The game has executed a command: the structures are read again at the next
        /// <see cref="Refresh"/>.</summary>
        public void Invalidate()
        {
            _structuresRead = false;
        }

        /// <summary>Reads where the team's sources stand now. Called once by each handler before it asks
        /// anything; costs one partnership lookup for a team with no partners.</summary>
        public void Refresh(int team)
        {
            if (team != _team)
            {
                _team = team;
                _structuresRead = false;
            }

            IPartnershipState partnership = _facade != null && _facade.Teams != null && team >= 0
                ? _facade.Teams.GetPartnershipByTeamId(team)
                : null;
            IsShared = partnership != null
                && partnership.TeamsInPartnership != null
                && partnership.TeamsInPartnership.Length > 1;
            if (!IsShared)
            {
                return;
            }

            ReadWielders();
            if (!_structuresRead)
            {
                ReadStructures();
                _structuresRead = true;
            }
        }

        /// <summary>Whether the team's own sources see this tile now.</summary>
        public bool Sees(Vector2Int tile)
        {
            return !IsShared || AnyCovers(_wielders, tile) || AnyCovers(_structures, tile);
        }

        /// <summary>Whether the team's own sources are what uncovers this tile: seen now, walked past
        /// (<paramref name="trail"/>, from <see cref="AddTrail"/>), or explored by claiming or building a
        /// structure.</summary>
        public bool Uncovers(Vector2Int tile, List<VisionCircle> trail)
        {
            return Sees(tile) || AnyCovers(trail, tile) || AnyCovers(_structuresUncover, tile);
        }

        /// <summary>How much of what stands on a tile the team's own side has made out: the game's
        /// <c>CalculateScoutingDetailLevel</c>, which takes the whole partnership, over the team's own
        /// wielders and structures.</summary>
        public ScoutingDetailLevel ScoutingLevel(Vector2Int tile)
        {
            int margin = Math.Max(Margin(_wielders, tile), Margin(_structureScouts, tile));
            return margin >= 10
                ? ScoutingDetailLevel.Complete
                : margin >= 4
                    ? ScoutingDetailLevel.Close
                    : margin >= 2 ? ScoutingDetailLevel.Far : ScoutingDetailLevel.VeryFar;
        }

        private int Margin(List<VisionCircle> circles, Vector2Int tile)
        {
            int best = 0;
            for (int i = 0; i < circles.Count; i++)
            {
                best = Math.Max(best, circles[i].Radius - _facade.Level.Distance(circles[i].Center, tile));
            }

            return best;
        }

        /// <summary>What an own wielder uncovered on the way, which the game explores for every point of
        /// its path at once (<c>MoveCommanderCommand</c>) while the wielder itself already stands at the
        /// end.</summary>
        public static void AddTrail(List<VisionCircle> trail, ICommanderState commander, PathNode[] path)
        {
            if (trail == null || commander == null || commander.Stats == null || path == null)
            {
                return;
            }

            int radius = (int)commander.Stats.ViewRadius.GetValue();
            for (int i = 0; i < path.Length; i++)
            {
                trail.Add(new VisionCircle(new Vector2Int(path[i].point.x, path[i].point.y), radius));
            }
        }

        private void ReadWielders()
        {
            _wielders.Clear();
            ICommanderState[] commanders = _facade.Commanders != null
                ? _facade.Commanders.GetForTeam(_team, false, true)
                : null;
            if (commanders == null)
            {
                return;
            }

            for (int i = 0; i < commanders.Length; i++)
            {
                ICommanderState commander = commanders[i];
                if (commander != null
                    && commander.Stats != null
                    && commander.InternalState == SongsOfConquest.Common.Gamestate.Commander.CommanderInternalState.Default)
                {
                    AddCircle(_wielders, commander.Position, (int)commander.Stats.ViewRadius.GetValue());
                }
            }
        }

        private void ReadStructures()
        {
            _structures.Clear();
            _structuresUncover.Clear();
            _structureScouts.Clear();
            IEnumerable<IMapEntity> entities = _facade.MapEntities != null
                ? _facade.MapEntities.GetAllOwnedEntities(_team)
                : null;
            if (entities == null)
            {
                return;
            }

            foreach (IMapEntity entity in entities)
            {
                int radius = ViewRadius(entity);
                if (radius <= 0)
                {
                    continue;
                }

                ILocationComponent location;
                entity.TryGetComponent<ILocationComponent>(out location);
                AddCircle(
                    _structures,
                    FootprintCenter.GetTile(entity.Position, location != null ? location.Footprint : null),
                    radius);
                if (entity.IsVisibleInGame)
                {
                    AddCircle(_structureScouts, entity.Position, radius);
                }

                if (location == null || location.CalculatedBlockingPoints == null)
                {
                    continue;
                }

                for (int i = 0; i < location.CalculatedBlockingPoints.Length; i++)
                {
                    AddCircle(_structuresUncover, location.CalculatedBlockingPoints[i], radius);
                }
            }
        }

        private static int ViewRadius(IMapEntity entity)
        {
            IIsChildComponent child;
            if (entity.TryGetComponent<IIsChildComponent>(out child))
            {
                return child.ViewRadius;
            }

            IClaimableComponent claimable;
            return entity.TryGetComponent<IClaimableComponent>(out claimable) ? claimable.ViewRadius : 0;
        }

        private static void AddCircle(List<VisionCircle> circles, Vector2Int center, int radius)
        {
            if (radius > 0)
            {
                circles.Add(new VisionCircle(center, radius));
            }
        }

        private static bool AnyCovers(List<VisionCircle> circles, Vector2Int tile)
        {
            if (circles == null)
            {
                return false;
            }

            for (int i = 0; i < circles.Count; i++)
            {
                if (circles[i].Covers(tile))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The tiles one source sees: the game's own circle test (<c>FogRenderer.DrawCircle</c>,
    /// <c>MapExploration.DrawCircle</c>).</summary>
    public struct VisionCircle
    {
        private readonly Vector2Int _center;
        private readonly int _radius;

        public Vector2Int Center
        {
            get { return _center; }
        }

        public int Radius
        {
            get { return _radius; }
        }

        public VisionCircle(Vector2Int center, int radius)
        {
            _center = center;
            _radius = radius;
        }

        public bool Covers(Vector2Int tile)
        {
            int x = tile.x - _center.x;
            int y = tile.y - _center.y;
            return (x * x) + (y * y) <= _radius * _radius;
        }
    }
}
