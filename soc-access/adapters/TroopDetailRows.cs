using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The game's own headings for rows of a troop's details block, for a control that
    /// says one of those facts in its own label and wants the row left out of the spoken tooltip
    /// (<see cref="Tooltip.WithRowsSaidElsewhere"/>).</summary>
    public static class TroopDetailRows
    {
        // Drawn by TroopDetails, AdventureTroopDetails and BattlegroundsTroopDetails as the stack's
        // size.
        private const string TroopSizeKey = "Common/Troop size";

        // Drawn by BattleTroopDetails as the top creature's current health over its maximum - the
        // same fact a battle stack's label gives - and by the other troop details blocks as the
        // maximum alone, which no label says.
        // Drawn by the same three as the most a stack of the troop can hold.
        private const string MaxTroopSizeKey = "Units/Tooltip/MaxTroopSize";

        private const string HealthKey = "Units/Tooltip/Health";

        public static string TroopSize()
        {
            return GameText.Get(TroopSizeKey, null);
        }

        public static string MaxTroopSize()
        {
            return GameText.Get(MaxTroopSizeKey, null);
        }

        public static string Health()
        {
            return GameText.Get(HealthKey, null);
        }
    }
}
