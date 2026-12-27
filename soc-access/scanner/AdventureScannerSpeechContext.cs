using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess.Scanner
{
    public sealed class AdventureScannerSpeechContext : ScannerSpeechContext
    {
        public AdventureScannerSpeechContext(
            ScannerResult result,
            AdventureMapTile tile,
            byte originElevation,
            IReadOnlyList<ScannerDirectionStep> directions,
            int resultIndex,
            int resultCount,
            bool includeItemName)
            : base(
                result,
                AdventureMapAnnouncementDefinitions.ScannerContent,
                BuildTileParts(tile, directions, result, originElevation),
                () => new AdventureMapTileSpeechFormatter().DescribeCoordinates(tile),
                directions,
                resultIndex,
                resultCount,
                includeItemName)
        {
        }

        /// <summary>
        /// Whether the selected wielder can get there, and what the route
        /// costs, decide what the player would do with a result, so the scanner
        /// keeps them even though the rest of the tile belongs to the cursor.
        /// This is the adventure map's counterpart to combat reachability.
        /// </summary>
        public static IEnumerable<AnnouncementPart> BuildTileParts(AdventureMapTile tile)
        {
            return BuildTileParts(tile, null, null);
        }

        /// <summary>The tile parts, with why no route reaches the result from
        /// <paramref name="directions"/> leading the reachability part, and the height of the
        /// result's tile above 0, worded as combat's scanner and the tile reading word it. Unlike
        /// combat, an impassable tile keeps its height: an object's own tile is always impassable
        /// on the map, and how high it stands decides whether a wielder can climb to it. A
        /// terrain result names the ground itself, so it is not given a height. With
        /// <paramref name="originElevation"/>, the height of the cursor's tile the scanner looks
        /// from, the height is said only where it differs from it, and "ground level" for height 0
        /// below it, as a cursor step says it.</summary>
        public static IEnumerable<AnnouncementPart> BuildTileParts(AdventureMapTile tile, IReadOnlyList<ScannerDirectionStep> directions, ScannerResult result, byte? originElevation = null)
        {
            List<string> reach = new List<string>();
            string blocked = ScannerSpeechUtility.FormatBlocked(directions);
            if (!string.IsNullOrWhiteSpace(blocked))
            {
                reach.Add(blocked);
            }

            string preview = AdventureMapTileSpeechFormatter.DescribeReachabilityOrRoutePreview(tile);
            if (!string.IsNullOrWhiteSpace(preview))
            {
                reach.Add(preview);
            }

            string route = reach.Count > 0 ? ModText.JoinListWithCommas(reach) : string.Empty;
            if (!string.IsNullOrWhiteSpace(route))
            {
                yield return new AnnouncementPart(
                    AdventureMapAnnouncementDefinitions.TileKeys.ReachabilityOrRoutePreview,
                    route);
            }

            string elevation = tile != null && tile.IsExplored && (result == null || result.Kind != ScannerResultKind.TerrainPoint)
                ? AdventureMapTileSpeechFormatter.DescribeElevation(tile.Elevation, originElevation)
                : string.Empty;
            if (!string.IsNullOrWhiteSpace(elevation))
            {
                yield return new AnnouncementPart(AdventureMapAnnouncementDefinitions.TileKeys.Elevation, elevation);
            }

            string movementCost = AdventureMapTileSpeechFormatter.DescribeMovementCost(tile);
            if (!string.IsNullOrWhiteSpace(movementCost))
            {
                yield return new AnnouncementPart(
                    AdventureMapAnnouncementDefinitions.TileKeys.MovementCost,
                    movementCost);
            }
        }
    }
}
