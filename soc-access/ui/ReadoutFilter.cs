using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// Which parts of a control reach the focus readout, installed as the engine's
    /// <see cref="GraphAnnouncer.PartFilter"/> by <see cref="GraphNavigator.InstallWiring"/>: the
    /// player's Interface settings for the role word ("button", and "table" on a sheet's own level)
    /// and the position ("3 of 12", the announcer's automatic one included), and the usage hints'
    /// own setting (<see cref="UsageHints"/>). Everything else passes.
    /// </summary>
    public static class ReadoutFilter
    {
        public static bool Speaks(ControlType type, NodeAnnouncement part)
        {
            if (part == null)
            {
                return true;
            }

            if (part.Kind == AnnouncementKinds.Role)
            {
                return ModSettings.ReadControlTypes;
            }

            if (part.Kind == AnnouncementKinds.Position)
            {
                return ModSettings.ReadPositions;
            }

            return UsageHints.Speaks(type, part);
        }
    }
}
