using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// Where on a map tile to click. The centre is not always the tile's own: the camera looks at
    /// the map from the south, so a tall object, a wielder or a cliff in front of a tile can cover
    /// it on screen, and the game gives such a click to what is in front. A mouse player clicks a
    /// part of the tile, or of what stands on it, that still shows; these are the points tried.
    /// </summary>
    public static class TileClickPoints
    {
        private const float Step = 0.15f;

        // Half a tile to each side and to the south, and further north, where what stands on the
        // tile shows above whatever covers its foot.
        private const int StepsAside = 3;
        private const int StepsSouth = 3;
        private const int StepsNorth = 7;

        /// <summary>Offsets from the tile's centre in tiles, x east and y north, nearest first.</summary>
        public static readonly IReadOnlyList<Vector2> Offsets = Enumerable
            .Range(-StepsAside, StepsAside * 2 + 1)
            .SelectMany(x => Enumerable
                .Range(-StepsSouth, StepsSouth + StepsNorth + 1)
                .Select(y => new Vector2(x * Step, y * Step)))
            .OrderBy(offset => offset.sqrMagnitude)
            .ToArray();

        /// <summary>The offset nearest the centre whose click lands on the tile, or null when the
        /// tile is covered everywhere.</summary>
        public static Vector2? Find(Func<Vector2, bool> landsOnTile)
        {
            foreach (Vector2 offset in Offsets)
            {
                if (landsOnTile(offset))
                {
                    return offset;
                }
            }

            return null;
        }
    }
}
