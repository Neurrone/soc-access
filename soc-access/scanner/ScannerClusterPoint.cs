using System.Collections.Generic;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// One thing the cluster rule places (clusters-plan.md): the scanner result's key, the game's id
    /// for it, the tile that orders ties, the tiles it is interacted through, which the path steps are
    /// counted from, and the commander guarding it. A commander that can guard is its own guard.
    /// </summary>
    public sealed class ScannerClusterPoint
    {
        public const int NoGuard = -1;

        public ScannerClusterPoint(string key, int id, Vector2Int position, IReadOnlyList<Vector2Int> tiles, int guard)
        {
            Key = key ?? string.Empty;
            Id = id;
            Position = position;
            Tiles = tiles != null && tiles.Count > 0 ? tiles : new[] { position };
            Guard = guard;
        }

        public string Key { get; private set; }

        public int Id { get; private set; }

        public Vector2Int Position { get; private set; }

        public IReadOnlyList<Vector2Int> Tiles { get; private set; }

        public int Guard { get; private set; }

        /// <summary>Whether this point is the commander that guards its cluster.</summary>
        public bool IsGuard
        {
            get { return Guard != NoGuard && Guard == Id; }
        }

        /// <summary>
        /// The point a scanner result stands for, where it is one thing on one spot the game names
        /// by id: a map entity through its interaction tiles, a commander through the tile the result
        /// places it on, which out of sight is where the team last saw it. Terrain, zones of control
        /// and unexplored ground are not points.
        /// </summary>
        public static bool TryFrom(ScannerResult result, IScannerClusterFacts facts, out ScannerClusterPoint point)
        {
            point = null;
            if (result == null || facts == null || result.Kind != ScannerResultKind.Point || !(result.StableReference is int))
            {
                return false;
            }

            int id = (int)result.StableReference;
            List<Vector2Int> tiles = new List<Vector2Int>();
            Vector2Int origin;
            if (!facts.TryGetInteractionTiles(id, tiles, out origin))
            {
                tiles.Clear();
                origin = result.Position;
                tiles.Add(origin);
            }

            point = new ScannerClusterPoint(result.Key, id, origin, tiles, facts.GetGuard(id));
            return true;
        }
    }

    /// <summary>One cluster: its centre, every member (the centre first), and the commander guarding
    /// all of them, or <see cref="ScannerClusterPoint.NoGuard"/>.</summary>
    public sealed class ScannerClusterShape
    {
        public ScannerClusterShape(ScannerClusterPoint centre, IReadOnlyList<ScannerClusterPoint> members, int guard)
        {
            Centre = centre;
            Members = members;
            Guard = guard;
        }

        public ScannerClusterPoint Centre { get; private set; }

        public IReadOnlyList<ScannerClusterPoint> Members { get; private set; }

        public int Guard { get; private set; }
    }
}
