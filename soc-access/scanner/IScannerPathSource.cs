using SongsOfConquestAccess.Adapters;
using UnityEngine;

namespace SongsOfConquestAccess.Scanner
{
    /// <summary>
    /// What the game answers about walking from the cursor to a scanner result. A surface without
    /// a pathfinder behind it supplies none, and the scanner then orders by the straight line and
    /// names no blocker.
    /// </summary>
    public interface IScannerPathSource
    {
        /// <summary>Why no route reaches a result: what is in the way, or an empty report where that
        /// has no name to give. Null where the cause could not be found, which the readout says
        /// nothing about. Asked when a result whose <see cref="GetPathCost"/> is infinite is read, in
        /// either order mode.</summary>
        NoPathReport ExplainNoPath(Vector2Int origin, ScannerResult result);

        /// <summary>What walking from <paramref name="origin"/> to the result costs the wielder
        /// today, or <see cref="float.PositiveInfinity"/> where an army or something built on the
        /// map stands in the way. Answered out of one whole-map sweep, so the scanner can ask it
        /// for every result in a snapshot.</summary>
        float GetPathCost(Vector2Int origin, ScannerResult result);

        /// <summary>What the same walk would cost over the terrain alone, with nothing standing in
        /// it, or <see cref="float.PositiveInfinity"/> where the ground itself is the answer. The
        /// order ranks a blocked result by this, so it sits where the walk to it would put it
        /// rather than at the back. One whole-map sweep too.</summary>
        float GetTerrainPathCost(Vector2Int origin, ScannerResult result);
    }
}
