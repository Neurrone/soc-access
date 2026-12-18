using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Speech.Spatial
{
    public static class ScannerAnnouncementDefinitions
    {
        public static readonly AnnouncementGroupDefinition Result = new AnnouncementGroupDefinition(
            "scanner_result",
            "Scanner Result Announcements",
            ModStrings.Screens.ScannerResultAnnouncements,
            new AnnouncementElementDefinition(ResultKeys.Item, ModStrings.Screens.AnnouncementItem),
            new AnnouncementElementDefinition(ResultKeys.Content, ModStrings.Screens.AnnouncementContent),
            new AnnouncementElementDefinition(ResultKeys.Direction, ModStrings.Screens.AnnouncementDirection),
            new AnnouncementElementDefinition(ResultKeys.Coordinates, ModStrings.Screens.AnnouncementCoordinates),
            new AnnouncementElementDefinition(ResultKeys.ResultPosition, ModStrings.Screens.AnnouncementResultPosition));

        /// <summary>
        /// What a cluster sounds like when a slot key or the Clusters subcategory lands on it
        /// (clusters-plan.md): the guard's zone of control, the member landed on, read from the same
        /// facts as a scanner result, and the other members. Stepping between members reads each
        /// as a scanner result instead. Nearby follows the name, so whether there is anything else
        /// here is heard before the directions.
        /// </summary>
        public static readonly AnnouncementGroupDefinition Cluster = new AnnouncementGroupDefinition(
            "scanner_cluster",
            "Cluster Announcements",
            ModStrings.Screens.ClusterAnnouncements,
            new AnnouncementElementDefinition(ClusterKeys.ZoneOfControl, ModStrings.Screens.AnnouncementZoneOfControl),
            new AnnouncementElementDefinition(ContentKeys.Name, ModStrings.Screens.AnnouncementName),
            new AnnouncementElementDefinition(ClusterKeys.Nearby, ModStrings.Screens.AnnouncementNearby),
            new AnnouncementElementDefinition(ContentKeys.Owner, ModStrings.Screens.AnnouncementOwner, defaultEnabled: false),
            new AnnouncementElementDefinition(ContentKeys.Status, ModStrings.Screens.AnnouncementStatus, defaultEnabled: false),
            new AnnouncementElementDefinition(AdventureMapAnnouncementDefinitions.TileKeys.ReachabilityOrRoutePreview, ModStrings.Screens.AnnouncementReachabilityOrRoutePreview, defaultEnabled: false),
            new AnnouncementElementDefinition(AdventureMapAnnouncementDefinitions.TileKeys.Elevation, ModStrings.Screens.AnnouncementElevation, defaultEnabled: false),
            new AnnouncementElementDefinition(AdventureMapAnnouncementDefinitions.TileKeys.MovementCost, ModStrings.Screens.AnnouncementMovementCost),
            new AnnouncementElementDefinition(ResultKeys.Direction, ModStrings.Screens.AnnouncementDirection),
            new AnnouncementElementDefinition(ResultKeys.Coordinates, ModStrings.Screens.AnnouncementCoordinates),
            new AnnouncementElementDefinition(ResultKeys.ResultPosition, ModStrings.Screens.AnnouncementResultPosition));

        public static readonly AnnouncementGroupDefinition[] All =
        {
            Result,
            Cluster
        };

        public static class ClusterKeys
        {
            public const string ZoneOfControl = "zone_of_control";
            public const string Nearby = "nearby";
        }

        public static class ResultKeys
        {
            public const string Item = "item";
            public const string Content = "content";
            public const string Direction = "direction";
            public const string Coordinates = "coordinates";
            public const string ResultPosition = "result_position";
        }

        /// <summary>
        /// The parts of the scanned thing itself. Shared by the adventure map,
        /// combat and troop deployment content groups, which describe the same
        /// three facts and only differ in what the player is allowed to reorder
        /// per screen.
        /// </summary>
        public static class ContentKeys
        {
            public const string Name = "name";
            public const string Owner = "owner";
            public const string Status = "status";
            public const string Attackable = "attackable";
        }
    }
}
