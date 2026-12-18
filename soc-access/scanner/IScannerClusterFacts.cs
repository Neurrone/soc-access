using System.Collections.Generic;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// The game facts the clusters are built from, asked of the adapter once per snapshot
    /// (clusters-plan.md). Nothing here knows about clusters: ids are the scanner results' stable
    /// references, the game's own ids for map entities and commanders.
    /// </summary>
    public interface IScannerClusterFacts
    {
        /// <summary>The tiles a map entity is interacted through, and its origin tile; false for an
        /// id that is no map entity the game has, a commander included.</summary>
        bool TryGetInteractionTiles(int id, List<Vector2Int> tiles, out Vector2Int origin);

        /// <summary>The commander guarding this thing by the game's tooltip rule, a commander that can
        /// guard answering its own id, or <see cref="ScannerClusterPoint.NoGuard"/>.</summary>
        int GetGuard(int id);

        /// <summary>The name a guarding commander is spoken under.</summary>
        string GetGuardName(int commanderId);

        /// <summary>Whether the tile is explored and its terrain and objects let a wielder cross it.</summary>
        bool IsWalkable(Vector2Int tile);

        /// <summary>Whether the thing is still worth a visit from the selected wielder.</summary>
        bool IsRelevant(int id);
    }
}
