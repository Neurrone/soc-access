using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Lavapotion.Pathfinding;
using SongsOfConquest.Common.Entities;
using SongsOfConquest.Common.Gamestate;
using SongsOfConquest.Common.Gamestate.Facade;
using SongsOfConquest.Common.Map.Cache;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>What a blocker on a refused route is.</summary>
    public enum PathBlockerKind
    {
        /// <summary>A wielder the team in control can see now.</summary>
        Wielder,
        /// <summary>A map object: a building, a pickup, a gate, a keystone.</summary>
        MapObject
    }

    /// <summary>One wielder or map object a refused route would have to pass through.</summary>
    public sealed class PathBlocker
    {
        public PathBlocker(PathBlockerKind kind, int id, Vector2Int tile, string name)
        {
            Kind = kind;
            Id = id;
            Tile = tile;
            Name = name ?? string.Empty;
        }

        public PathBlockerKind Kind { get; private set; }

        /// <summary>The game id of the wielder or map object, so two of one name are told apart;
        /// negative for an object the game gives none.</summary>
        public int Id { get; private set; }

        public Vector2Int Tile { get; private set; }

        /// <summary>The game's name for it; empty for an unseen wielder.</summary>
        public string Name { get; private set; }
    }

    /// <summary>
    /// Why the game refused a destination with "No available path". The game itself never knows:
    /// it asks its pathfinder whether a route exists and says no. These are the facts found by
    /// asking the SAME pathfinder again with one kind of obstacle lifted at a time.
    /// </summary>
    public sealed class NoPathReport
    {
        public NoPathReport(Vector2Int from, Vector2Int to)
        {
            From = from;
            To = to;
            Blockers = new List<PathBlocker>();
        }

        public Vector2Int From { get; private set; }

        public Vector2Int To { get; private set; }

        /// <summary>The wielders and map objects in the way, in route order.</summary>
        public List<PathBlocker> Blockers { get; private set; }

        /// <summary>Where the cause is something the team cannot see (a wielder out of sight, or
        /// ground it has not explored), the reachable tile closest to the destination instead.</summary>
        public Vector2Int? NearestReachable { get; set; }

        /// <summary>No route without climbing a step of more than the game's traversable elevation.</summary>
        public bool CutOffByCliffs { get; set; }

        /// <summary>No route without crossing ground nothing can walk on (water, rock, forest).</summary>
        public bool CutOffByGround { get; set; }

        public bool IsEmpty
        {
            get { return Blockers.Count == 0 && !NearestReachable.HasValue && !CutOffByCliffs && !CutOffByGround; }
        }

        /// <summary>The relaxation that found the route, for the dev server.</summary>
        public string FoundBy { get; set; }

        /// <summary>Each search tried and what it found, for the dev server.</summary>
        public string Trace { get; set; }

        /// <summary>How long the search took, for the dev server.</summary>
        public double Milliseconds { get; set; }
    }

    /// <summary>
    /// NO PATH, EXPLAINED. The game's pathfinder sees, for each tile, one travel cost that is the sum
    /// of four layers (AbstractPathfinderCache.CalculateTravelCost): the ground (static map cache),
    /// the map objects (map-entity cache, per team), the wielders (dynamic id cache, per team) and
    /// the team's fog (infinite on unexplored ground for a human player). A neighbour whose height
    /// differs by more than the pathfinder's traversable elevation cannot be stepped to at all.
    ///
    /// This rebuilds that grid from its layers, checks that it still refuses the route exactly as
    /// the game's own grid does, then runs a private instance of the game's own
    /// <see cref="Pathfinder"/> (built with the live pathfinder's neighbours and settings) over
    /// copies with one layer lifted at a time. Nothing about routing is reimplemented here: which
    /// tiles a route may use is still the game's search. A lifted tile costs a penalty rather than
    /// nothing, so the route found crosses as few of them as the search can manage, and the lifted
    /// tiles it crosses are the answer. The destination keeps its real cost, since the game already
    /// lets a route end on an object or a wielder it walks up to.
    ///
    /// Only what the team can see is ever lifted: a wielder in sight, the map objects and the ground
    /// and heights of explored land, fogged or not. A wielder out of sight and unexplored ground stay
    /// as blocked as the game has them, so nothing about them is ever said. Where no lifting of what
    /// the team can see opens a route, the cause is something it cannot, and the answer is instead
    /// the reachable tile nearest the destination, which the player could find by trying tiles.
    /// An unexplored destination always gets that answer: whether it can be stood on or climbed to
    /// is part of the ground the team has not seen.
    ///
    /// Two callers: the event path, once when the game refuses a destination, and the scanner, when
    /// a result no route reaches is read. Never per frame.
    /// </summary>
    public sealed partial class AdventureMapAdapter
    {
        // What a lifted tile costs the search, against 1 for open ground and 0.5 on a road.
        private const float LiftedTilePenalty = 6f;

        // A step that no map has: lifting the height rule.
        private const int AnyElevation = 127;

        // At most this many wielders and objects are named.
        private const int MaxNamedBlockers = 3;

        private static readonly FieldInfo LevelPathfinderField =
            AccessTools.Field(typeof(CommonLevelFacade), "_pathfinder");

        private static readonly FieldInfo PathfinderPointsInPathField =
            AccessTools.Field(typeof(Pathfinder), "_pointsInPath");

        [Flags]
        private enum Layer
        {
            None = 0,
            Wielders = 1,
            Objects = 2,
            Ground = 4
        }

        /// <summary>The refusal the game just made: the selected wielder to the controller's current
        /// destination tile, which is what the game's NoPath branch paths between. Null when the
        /// cause could not be found.</summary>
        public NoPathReport ExplainNoPath()
        {
            ICommanderState selected = _selectionHandler != null ? _selectionHandler.SelectedCommander : null;
            if (selected == null || _humanAdventureControllerFacade == null)
            {
                return null;
            }

            return ExplainNoPath(selected.Position, new[] { _humanAdventureControllerFacade.CurrentDestinationTile });
        }

        /// <summary>Why the team in control has no route from one tile to any of the given ones, the
        /// tiles a wielder would stop on to reach one thing. Null when the game has a route after all,
        /// or when the cause could not be found. <paramref name="ownWielder"/> and
        /// <paramref name="ownObject"/> are the game id of the thing itself, which is never named as
        /// what blocks the way to it.</summary>
        public NoPathReport ExplainNoPath(Vector2Int from, IReadOnlyList<Vector2Int> to, int? ownWielder = null, int? ownObject = null)
        {
            if (_facade == null || _facade.Level == null || _facade.Teams == null || to.Count == 0 || to.Contains(from))
            {
                return null;
            }

            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                NoPathReport report = Explain(from, to, ownWielder, ownObject);
                if (report != null)
                {
                    report.Milliseconds = watch.Elapsed.TotalMilliseconds;
                }

                return report;
            }
            catch (Exception exception)
            {
                LogFailureOnce("explaining a refused route", exception);
                return null;
            }
        }

        private NoPathReport Explain(Vector2Int from, IReadOnlyList<Vector2Int> to, int? ownWielder, int? ownObject)
        {
            int team = GetLocalTeamId();
            ICacheManager manager = _facade.Level is CommonLevelFacade && LevelCacheManagerField != null
                ? LevelCacheManagerField.GetValue(_facade.Level) as ICacheManager
                : null;
            Pathfinder live = LevelPathfinderField != null ? LevelPathfinderField.GetValue(_facade.Level) as Pathfinder : null;
            Func<Vector2Int, int, float> objectCost = GetMapEntityCost();
            if (manager == null || live == null || objectCost == null || team < 0)
            {
                return null;
            }

            // The grid the game just searched, through the same provider call its pathfinder makes.
            PathfinderCache gameGrid = manager.GetCache(team, PathfinderCacheType.Default);
            PathfinderCache groundGrid = manager.GetCache(team, (PathfinderCacheType)2);
            IDynamicIdCache wielders = manager.GetDynamicIdCache(team);
            if (!gameGrid.isValid || !groundGrid.isValid || wielders == null
                || !math.all(gameGrid.Dimensions == groundGrid.Dimensions))
            {
                return null;
            }

            int width = gameGrid.Dimensions.x;
            int count = gameGrid.Array.Length;
            if (!InGrid(from, gameGrid.Dimensions) || !to.All(point => InGrid(point, gameGrid.Dimensions)))
            {
                return null;
            }

            Layers layers = new Layers(count);
            Dictionary<int, bool> seen = new Dictionary<int, bool>();
            for (int i = 0; i < count; i++)
            {
                Vector2Int point = new Vector2Int(i % width, i / width);
                CachePoint cell = gameGrid.Array[i];
                layers.Elevation[i] = cell.elevation;
                layers.CanEndMoveAt[i] = cell.canEndMoveAt;
                layers.Ground[i] = groundGrid.Array[i].travelCost;
                layers.Objects[i] = objectCost(point, team);
                layers.Wielders[i] = wielders.GetCost(new int2(point.x, point.y));
                layers.Unexplored[i] = float.IsPositiveInfinity(cell.travelCost) && !_facade.Level.GetIsPointExplored(team, point);
                layers.WieldersSeen[i] = wielders.HasAt(point) && AllSeen(wielders.GetAt(new int2(point.x, point.y)), seen);
            }

            List<Destination> ends = to
                .Select(point => new Destination(point, point.y * width + point.x, gameGrid.Array[point.y * width + point.x]))
                .ToList();
            Neighbor[] neighbours;
            Pathfinder.Settings settings;
            if (!TryReadPathfinderSetup(live, gameGrid.Dimensions, out neighbours, out settings))
            {
                return null;
            }

            PathfinderCache grid = new PathfinderCache(gameGrid.Dimensions.x, gameGrid.Dimensions.y);
            FixedGridProvider provider = new FixedGridProvider(grid);
            Pathfinder strict = new Pathfinder(provider, neighbours, settings);
            settings.traversableElevation = AnyElevation;
            Pathfinder climbing = new Pathfinder(provider, neighbours, settings);
            try
            {
                int2 start = new int2(from.x, from.y);

                // The layers must refuse the route as the game's grid did, or what lifting one says
                // is about some other grid.
                Destination reached;
                Fill(grid, layers, Layer.None);
                if (Route(strict, grid, start, ends, out reached) != null)
                {
                    SocAccessMod.Instance?.LogWarning("ExplainNoPath: the rebuilt grid has a route the game refused, " + from + " to " + reached.Point);
                    return null;
                }

                List<string> trace = new List<string>();
                NoPathReport cutOff = new NoPathReport(from, to[0]);
                List<Destination> explored = ends.Where(end => _facade.Level.GetIsPointExplored(team, end.Point)).ToList();
                if (explored.Count == 0)
                {
                    trace.Add("destination unexplored");
                    return Nearest(cutOff, trace, strict, start, to, grid, layers, width);
                }

                Layer[] attempts =
                {
                    Layer.Wielders,
                    Layer.Objects,
                    Layer.Wielders | Layer.Objects
                };
                for (int i = 0; i < attempts.Length; i++)
                {
                    Fill(grid, layers, attempts[i]);
                    PathNode[] route = Route(strict, grid, start, explored, out reached);
                    trace.Add(attempts[i] + ":" + (route == null ? "none" : string.Join(">", route.Select(n => n.point.x + "," + n.point.y).ToArray())));
                    if (route != null)
                    {
                        NoPathReport found = Describe(from, reached.Point, route, layers, attempts[i], width, neighbours, wielders, ownWielder, ownObject);
                        found.Trace = string.Join(" ", trace.ToArray());
                        return found;
                    }
                }

                Layer everything = Layer.Wielders | Layer.Objects;
                Fill(grid, layers, everything);
                bool byCliffs = Route(climbing, grid, start, explored, out reached) != null;
                Fill(grid, layers, everything | Layer.Ground);
                bool byGround = Route(strict, grid, start, explored, out reached) != null;
                bool byBoth = !byCliffs && !byGround && Route(climbing, grid, start, explored, out reached) != null;
                trace.Add("cliffs:" + byCliffs + " ground:" + byGround + " both:" + byBoth);
                if (!byCliffs && !byGround && !byBoth)
                {
                    // Nothing the team can see explains it.
                    return Nearest(cutOff, trace, strict, start, to, grid, layers, width);
                }

                // Name one cause where lifting it alone opens a route; both only where neither does.
                cutOff.Trace = string.Join(" ", trace.ToArray());
                cutOff.CutOffByCliffs = byCliffs || byBoth;
                cutOff.CutOffByGround = (byGround && !byCliffs) || byBoth;
                cutOff.FoundBy = byBoth ? "cliffs+ground" : byCliffs ? "cliffs" : "ground";
                return cutOff;
            }
            finally
            {
                strict.Dispose();
                climbing.Dispose();
                grid.Dispose();
            }
        }

        /// <summary>Whether every wielder on a tile is one the team in control can see now.</summary>
        private bool AllSeen(DynamicIdCacheResult[] at, Dictionary<int, bool> seen)
        {
            if (at == null || at.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < at.Length; i++)
            {
                bool visible;
                if (!seen.TryGetValue(at[i].id, out visible))
                {
                    ICommanderState commander = _facade.Commanders != null ? _facade.Commanders.Get(at[i].id) : null;
                    visible = commander != null && IsCommanderVisibleNow(commander);
                    seen[at[i].id] = visible;
                }

                if (!visible)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Fills the report with the nearest reachable tile, over the grid as the game has it.</summary>
        private NoPathReport Nearest(NoPathReport report, List<string> trace, Pathfinder strict, int2 start, IReadOnlyList<Vector2Int> to, PathfinderCache grid, Layers layers, int width)
        {
            Fill(grid, layers, Layer.None);
            report.NearestReachable = NearestReachable(strict, start, to, layers, width);
            report.FoundBy = report.NearestReachable.HasValue ? "nearest" : "nothing";
            report.Trace = string.Join(" ", trace.ToArray());
            return report;
        }

        /// <summary>The tile the wielder can reach, by the game's own reach search over the real
        /// grid, that is nearest a destination by the game's distance; the cheaper to reach on a
        /// tie. Every such tile is explored, since unexplored ground is never reachable.</summary>
        private Vector2Int? NearestReachable(Pathfinder strict, int2 start, IReadOnlyList<Vector2Int> to, Layers layers, int width)
        {
            IEnumerable<PathNode> reach = strict.PointsInReach(0, start, float.MaxValue / 4f, PathfinderCacheType.Default);
            Vector2Int? best = null;
            int bestDistance = int.MaxValue;
            float bestCost = float.MaxValue;
            foreach (PathNode node in reach ?? Enumerable.Empty<PathNode>())
            {
                int index = node.point.y * width + node.point.x;
                if (index < 0 || index >= layers.CanEndMoveAt.Length || (!layers.CanEndMoveAt[index] && !math.all(node.point == start)))
                {
                    continue;
                }

                Vector2Int tile = new Vector2Int(node.point.x, node.point.y);
                int distance = to.Min(point => _facade.Level.Distance(tile, point));
                if (distance < bestDistance || (distance == bestDistance && node.travelCost < bestCost))
                {
                    best = tile;
                    bestDistance = distance;
                    bestCost = node.travelCost;
                }
            }

            return best;
        }

        private static bool InGrid(Vector2Int point, int2 dimensions)
        {
            return point.x >= 0 && point.y >= 0 && point.x < dimensions.x && point.y < dimensions.y;
        }

        /// <summary>The live adventure pathfinder's neighbours, traversable elevation and heuristic,
        /// so the private instance searches as the game's does. Its own result cache is off: each
        /// search allocates and frees its own scratch, and nothing of the game's is shared.</summary>
        private static bool TryReadPathfinderSetup(
            Pathfinder live,
            int2 dimensions,
            out Neighbor[] neighbours,
            out Pathfinder.Settings settings)
        {
            neighbours = null;
            settings = default(Pathfinder.Settings);
            object pointsInPath = PathfinderPointsInPathField != null ? PathfinderPointsInPathField.GetValue(live) : null;
            if (pointsInPath == null)
            {
                return false;
            }

            Type type = pointsInPath.GetType();
            object neighbourArray = AccessTools.Field(type, "_neighbours")?.GetValue(pointsInPath);
            object elevation = AccessTools.Field(type, "_traversableElevation")?.GetValue(pointsInPath);
            object square = AccessTools.Field(type, "_useSquareHeuristic")?.GetValue(pointsInPath);
            object multiplier = AccessTools.Field(type, "_squareHeuristicDistanceMultiplier")?.GetValue(pointsInPath);
            if (!(neighbourArray is NativeArray<Neighbor>) || !(elevation is int) || !(square is bool) || !(multiplier is float))
            {
                return false;
            }

            NativeArray<Neighbor> native = (NativeArray<Neighbor>)neighbourArray;
            if (!native.IsCreated || native.Length == 0)
            {
                return false;
            }

            neighbours = native.ToArray();
            settings = new Pathfinder.Settings
            {
                maxDimensions = dimensions,
                traversableElevation = (int)elevation,
                useCache = false,
                useSquareHeuristic = (bool)square,
                squareHeuristicDistanceMultiplier = (float)multiplier
            };
            return true;
        }

        /// <summary>The cheapest route to any of the destinations, and which one it reaches; null
        /// where there is none. While it is searched for, a destination keeps the game's own cost and
        /// end rule, whatever is lifted.</summary>
        private static PathNode[] Route(Pathfinder pathfinder, PathfinderCache grid, int2 start, List<Destination> ends, out Destination reached)
        {
            NativeArray<CachePoint> cells = grid.Array;
            PathNode[] best = null;
            float bestCost = float.PositiveInfinity;
            reached = null;
            for (int i = 0; i < ends.Count; i++)
            {
                Destination end = ends[i];
                CachePoint filled = cells[end.Index];
                cells[end.Index] = end.Cell;
                IEnumerable<PathNode> nodes = pathfinder.PointsInPath(0, start, new int2(end.Point.x, end.Point.y), PathfinderCacheType.Default);
                PathNode[] route = nodes != null ? nodes.ToArray() : null;
                cells[end.Index] = filled;
                if (route == null || route.Length == 0)
                {
                    continue;
                }

                float cost;
                TryGetLastFinitePathCost(route, out cost);
                if (best == null || cost < bestCost)
                {
                    best = route;
                    bestCost = cost;
                    reached = end;
                }
            }

            return best;
        }

        /// <summary>Writes the grid with the given layers lifted. A lifted layer that would have
        /// blocked a tile costs the penalty instead; one that only slowed it is kept.</summary>
        private static void Fill(PathfinderCache grid, Layers layers, Layer lifted)
        {
            NativeArray<CachePoint> cells = grid.Array;
            for (int i = 0; i < cells.Length; i++)
            {
                // Wielders are lifted only from a tile where every one of them is in sight.
                bool liftWielders = (lifted & Layer.Wielders) != 0 && layers.WieldersSeen[i];
                float cost = Part(layers.Ground[i], (lifted & Layer.Ground) != 0)
                    + Part(layers.Objects[i], (lifted & Layer.Objects) != 0)
                    + Part(layers.Wielders[i], liftWielders)
                    + (layers.Unexplored[i] ? float.PositiveInfinity : 0f);
                // The game's grid lets a move end anywhere no wielder stands (AbstractPathfinderCache.Reset).
                bool canEnd = liftWielders || layers.CanEndMoveAt[i];
                cells[i] = new CachePoint
                {
                    travelCost = cost,
                    elevation = layers.Elevation[i],
                    canEndMoveAt = canEnd
                };
            }
        }

        private static float Part(float cost, bool lifted)
        {
            return float.IsPositiveInfinity(cost) && lifted ? LiftedTilePenalty : cost;
        }

        /// <summary>The lifted tiles the route crosses, named, in route order. A tile that is also
        /// unexplored is reported as unexplored ground only: whatever stands there is not the team's
        /// to know. Empty where only the thing being walked to is in the way.</summary>
        private NoPathReport Describe(
            Vector2Int from,
            Vector2Int to,
            PathNode[] route,
            Layers layers,
            Layer lifted,
            int width,
            Neighbor[] neighbours,
            IDynamicIdCache wielders,
            int? ownWielder,
            int? ownObject)
        {
            Naming naming = new Naming(new NoPathReport(from, to), layers, lifted, width, wielders);
            if (ownWielder.HasValue)
            {
                naming.WielderIds.Add(ownWielder.Value);
            }

            if (ownObject.HasValue)
            {
                naming.Objects.Add(ownObject.Value);
            }

            naming.Report.FoundBy = lifted.ToString();
            List<Vector2Int[]> crossed = CrossedTiles(route, neighbours, layers, width);
            for (int i = 0; i < crossed.Count; i++)
            {
                Vector2Int[] step = crossed[i];
                if (step.Length == 1)
                {
                    if (step[0] != from && step[0] != to)
                    {
                        Name(naming, step[0]);
                    }

                    continue;
                }

                // A squeeze past two blocked corners: the blocker already named on one of them is
                // enough, or else the corner whose ground is open.
                if (!IsNamed(naming, step[0]) && !IsNamed(naming, step[1]))
                {
                    Name(naming, step[0]);
                }
            }

            return naming.Report;
        }

        /// <summary>What one explanation has named so far.</summary>
        private sealed class Naming
        {
            public Naming(NoPathReport report, Layers layers, Layer lifted, int width, IDynamicIdCache wielders)
            {
                Report = report;
                Layers = layers;
                Lifted = lifted;
                Width = width;
                Wielders = wielders;
                Objects = new HashSet<int>();
                ObjectNames = new HashSet<string>();
                WielderIds = new HashSet<int>();
            }

            public readonly NoPathReport Report;
            public readonly Layers Layers;
            public readonly Layer Lifted;
            public readonly int Width;
            public readonly IDynamicIdCache Wielders;
            public readonly HashSet<int> Objects;
            // A barrier or a wall is several objects of one name: it is named once.
            public readonly HashSet<string> ObjectNames;
            public readonly HashSet<int> WielderIds;
        }

        private int ObjectKey(Vector2Int tile, int index)
        {
            IMapEntity entity = _facade.MapEntities != null ? _facade.MapEntities.GetAt(tile) : null;
            return entity != null ? entity.Id : -1 - index;
        }

        private string ObjectName(Vector2Int tile)
        {
            IMapEntity entity = _facade.MapEntities != null ? _facade.MapEntities.GetAt(tile) : null;
            return entity != null ? GetMapEntityName(entity) ?? string.Empty : string.Empty;
        }

        private bool IsNamed(Naming naming, Vector2Int tile)
        {
            int index = tile.y * naming.Width + tile.x;
            if ((naming.Lifted & Layer.Objects) != 0 && float.IsPositiveInfinity(naming.Layers.Objects[index])
                && (naming.Objects.Contains(ObjectKey(tile, index)) || naming.ObjectNames.Contains(ObjectName(tile))))
            {
                return true;
            }

            DynamicIdCacheResult[] at = (naming.Lifted & Layer.Wielders) != 0 && float.IsPositiveInfinity(naming.Layers.Wielders[index])
                ? naming.Wielders.GetAt(new int2(tile.x, tile.y))
                : null;
            for (int j = 0; at != null && j < at.Length; j++)
            {
                if (naming.WielderIds.Contains(at[j].id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Names what a lifted layer put on this tile. Unexplored ground is never lifted,
        /// so a route never crosses it; the check is kept so nothing on it could ever be named.</summary>
        private void Name(Naming naming, Vector2Int tile)
        {
            NoPathReport report = naming.Report;
            int index = tile.y * naming.Width + tile.x;
            if (naming.Layers.Unexplored[index])
            {
                return;
            }

            if ((naming.Lifted & Layer.Objects) != 0 && float.IsPositiveInfinity(naming.Layers.Objects[index]))
            {
                int key = ObjectKey(tile, index);
                string name = ObjectName(tile);
                bool sameName = !string.IsNullOrEmpty(name) && !naming.ObjectNames.Add(name);
                if (naming.Objects.Add(key) && !sameName && report.Blockers.Count < MaxNamedBlockers)
                {
                    report.Blockers.Add(new PathBlocker(PathBlockerKind.MapObject, key, tile, name));
                }
            }

            if ((naming.Lifted & Layer.Wielders) != 0 && float.IsPositiveInfinity(naming.Layers.Wielders[index]))
            {
                DynamicIdCacheResult[] at = naming.Wielders.GetAt(new int2(tile.x, tile.y));
                for (int j = 0; at != null && j < at.Length; j++)
                {
                    if (!naming.WielderIds.Add(at[j].id) || report.Blockers.Count >= MaxNamedBlockers)
                    {
                        continue;
                    }

                    // Only a tile whose wielders are all in sight is ever lifted; the check keeps it so.
                    ICommanderState commander = _facade.Commanders != null ? _facade.Commanders.Get(at[j].id) : null;
                    if (commander == null || !IsCommanderVisibleNow(commander))
                    {
                        continue;
                    }

                    // A wielder blocks the tiles around it as well as its own: it is placed where it stands.
                    report.Blockers.Add(new PathBlocker(PathBlockerKind.Wielder, commander.Id, commander.Position, _facade.Commanders.GetName(commander.Id)));
                }
            }
        }

        /// <summary>
        /// The tiles a route passes through, in order, each step one tile, or the two corners a
        /// diagonal step squeezed between. The adventure map moves diagonally only where one of the
        /// two tiles beside the step is open (the neighbour's narrow passes,
        /// PathfinderJobContainer.TryCreateNeighbourNode), so a diagonal between two blocked corners
        /// crossed a blocker that is not on the route itself. The corner whose ground is open comes
        /// first: it is the one a lifted layer opened.
        /// </summary>
        private static List<Vector2Int[]> CrossedTiles(PathNode[] route, Neighbor[] neighbours, Layers layers, int width)
        {
            List<Vector2Int[]> steps = new List<Vector2Int[]>();
            for (int i = 0; i < route.Length; i++)
            {
                int2 point = route[i].point;
                if (i > 0)
                {
                    int2 previous = route[i - 1].point;
                    for (int n = 0; n < neighbours.Length; n++)
                    {
                        Neighbor neighbour = neighbours[n];
                        int2 shift = neighbour.EnableHexShift == 1 ? new int2(previous.y % 2 != 0 ? 1 : 0, 0) : int2.zero;
                        if (!math.all(previous + neighbour.Offset + shift == point)
                            || !math.any(neighbour.NarrowPass1) || !math.any(neighbour.NarrowPass2))
                        {
                            continue;
                        }

                        int2 first = previous + neighbour.NarrowPass1;
                        int2 second = previous + neighbour.NarrowPass2;
                        if (Blocked(first, layers, width) && Blocked(second, layers, width))
                        {
                            bool firstGroundOpen = !float.IsPositiveInfinity(layers.Ground[first.y * width + first.x]);
                            steps.Add(firstGroundOpen
                                ? new[] { new Vector2Int(first.x, first.y), new Vector2Int(second.x, second.y) }
                                : new[] { new Vector2Int(second.x, second.y), new Vector2Int(first.x, first.y) });
                        }

                        break;
                    }
                }

                steps.Add(new[] { new Vector2Int(point.x, point.y) });
            }

            return steps;
        }

        /// <summary>Whether the team's real grid blocks this tile, from its layers.</summary>
        private static bool Blocked(int2 point, Layers layers, int width)
        {
            int index = point.y * width + point.x;
            return index < 0 || index >= layers.Ground.Length
                || layers.Unexplored[index]
                || float.IsPositiveInfinity(layers.Ground[index] + layers.Objects[index] + layers.Wielders[index]);
        }

        /// <summary>A tile a route may end on, with what the game's own grid says of it.</summary>
        private sealed class Destination
        {
            public Destination(Vector2Int point, int index, CachePoint cell)
            {
                Point = point;
                Index = index;
                Cell = cell;
            }

            public readonly Vector2Int Point;
            public readonly int Index;
            public readonly CachePoint Cell;
        }

        /// <summary>The four layers of the team's grid, read once per explanation.</summary>
        private sealed class Layers
        {
            public Layers(int count)
            {
                Ground = new float[count];
                Objects = new float[count];
                Wielders = new float[count];
                Unexplored = new bool[count];
                WieldersSeen = new bool[count];
                Elevation = new sbyte[count];
                CanEndMoveAt = new bool[count];
            }

            public readonly float[] Ground;
            public readonly float[] Objects;
            public readonly float[] Wielders;
            public readonly bool[] Unexplored;
            // A wielder stands on the tile and every wielder there is in sight.
            public readonly bool[] WieldersSeen;
            public readonly sbyte[] Elevation;
            public readonly bool[] CanEndMoveAt;
        }

        /// <summary>Hands the private pathfinder the one grid being searched.</summary>
        private sealed class FixedGridProvider : IPathfinderCacheProvider
        {
            private readonly PathfinderCache _grid;

            public FixedGridProvider(PathfinderCache grid)
            {
                _grid = grid;
            }

            public PathfinderCache GetCache(int cacheId, PathfinderCacheType type)
            {
                return _grid;
            }

            public sbyte GetElevation(Vector2Int point)
            {
                return 0;
            }
        }
    }
}
