using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// What ONE PLAYER has seen in one adventure game, for the clusters (clusters-plan.md,
    /// Stability), held in a <see cref="PlayerScope{T}"/>: every point each scope has held, where it
    /// was and which of its tiles were blocked then. A looted pile is no longer in the snapshot but
    /// is still a point here, standing where it stood, so its cluster keeps the shape it had: looting
    /// and visiting never split a cluster. Guards are not remembered: a remembered point that is gone
    /// is unguarded. Memory only, so a hot reload clusters what is visible again.
    ///
    /// A scope remembers under the stamp of what it matched (<see cref="ScannerCategory.MembershipStamp"/>):
    /// when a custom category's definition is edited, the stamp read with the next snapshot differs,
    /// and that scope's remembered points and blocked tiles are dropped and gathered again from what
    /// it matches now.
    /// </summary>
    [Scoped(ContextPart.Player)]
    public sealed class ScannerClusterMemory
    {
        private readonly Dictionary<string, Dictionary<string, ScannerClusterPoint>> _scopes =
            new Dictionary<string, Dictionary<string, ScannerClusterPoint>>(StringComparer.Ordinal);

        // The membership stamp each scope's remembered points were gathered under.
        private readonly Dictionary<string, string> _stamps = new Dictionary<string, string>(StringComparer.Ordinal);

        // Per scope, every tile a point the scope remembers stood on as an obstacle when it was
        // seen. The fill keeps treating them as blocked after the thing is gone, so the ground
        // between two members does not open up under a cluster when the pile between them is taken.
        // A thing still on the map blocks its tiles through the live walkability anyway.
        private readonly Dictionary<string, HashSet<Vector2Int>> _blockedWhenSeen =
            new Dictionary<string, HashSet<Vector2Int>>(StringComparer.Ordinal);

        /// <summary>How many points the scope remembers, for tests and probes.</summary>
        public int Count(string scope)
        {
            Dictionary<string, ScannerClusterPoint> remembered;
            return scope != null && _scopes.TryGetValue(scope, out remembered) ? remembered.Count : 0;
        }

        /// <summary>Whether a point the scope remembers stood on this tile as an obstacle when it was seen.</summary>
        public bool WasBlocked(string scope, Vector2Int tile)
        {
            HashSet<Vector2Int> blocked;
            return _blockedWhenSeen.TryGetValue(scope ?? string.Empty, out blocked) && blocked.Contains(tile);
        }

        /// <summary>
        /// Remembers the points the scope holds now and answers them with every point the scope held
        /// before and does not now, unguarded. <paramref name="walkable"/> is asked about the present
        /// points' tiles, to remember which of them are obstacles. A <paramref name="stamp"/> other
        /// than the one the scope remembered under forgets what the scope held before.
        /// </summary>
        public List<ScannerClusterPoint> Recall(string scope, string stamp, IReadOnlyList<ScannerClusterPoint> present, Func<Vector2Int, bool> walkable)
        {
            scope = scope ?? string.Empty;
            Dictionary<string, ScannerClusterPoint> remembered;
            HashSet<Vector2Int> blocked;
            string rememberedStamp;
            if (!_scopes.TryGetValue(scope, out remembered)
                || !_blockedWhenSeen.TryGetValue(scope, out blocked)
                || !_stamps.TryGetValue(scope, out rememberedStamp)
                || !string.Equals(rememberedStamp, stamp, StringComparison.Ordinal))
            {
                remembered = new Dictionary<string, ScannerClusterPoint>(StringComparer.Ordinal);
                blocked = new HashSet<Vector2Int>();
                _scopes[scope] = remembered;
                _blockedWhenSeen[scope] = blocked;
                _stamps[scope] = stamp;
            }

            List<ScannerClusterPoint> points = new List<ScannerClusterPoint>();
            HashSet<string> here = new HashSet<string>(StringComparer.Ordinal);
            if (present != null)
            {
                for (int i = 0; i < present.Count; i++)
                {
                    ScannerClusterPoint point = present[i];
                    if (point == null || !here.Add(point.Key))
                    {
                        continue;
                    }

                    points.Add(point);
                    remembered[point.Key] = new ScannerClusterPoint(point.Key, point.Id, point.Position, point.Tiles, ScannerClusterPoint.NoGuard);
                    for (int t = 0; walkable != null && t < point.Tiles.Count; t++)
                    {
                        if (!walkable(point.Tiles[t]))
                        {
                            blocked.Add(point.Tiles[t]);
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, ScannerClusterPoint> entry in remembered)
            {
                if (!here.Contains(entry.Key))
                {
                    points.Add(entry.Value);
                }
            }

            return points;
        }

        /// <summary>
        /// The clusters of one scope: the points it holds now and the ones it remembers, over the
        /// ground as it was when the remembered ones were seen. The present points come back as the
        /// same objects, so a caller finds its own results by key.
        /// </summary>
        public List<ScannerClusterShape> Cluster(
            string scope,
            string stamp,
            IReadOnlyList<ScannerClusterPoint> present,
            Func<Vector2Int, bool> walkable,
            Dictionary<string, HashSet<Vector2Int>> fills)
        {
            List<ScannerClusterPoint> points = Recall(scope, stamp, present, walkable);
            HashSet<Vector2Int> blocked = _blockedWhenSeen[scope ?? string.Empty];
            Func<Vector2Int, bool> ground = tile => !blocked.Contains(tile) && walkable(tile);
            return ScannerClusterRule.Build(points, ground, ScannerClusterRule.Radius, fills);
        }
    }
}
