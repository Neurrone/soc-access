using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// A town list row as spoken: the town's name, the level the row writes, then whatever icon
    /// the row draws. The game draws at most one claim icon and, only without one, the hammer and
    /// the upgrade and build-site icons (<c>TownListHUDEntry.Refresh</c>), so saying what is drawn
    /// in that order is the game's own priority.
    /// </summary>
    public static class TownListRow
    {
        public static string Label(
            string name,
            string level,
            TownListClaimIcon claim,
            bool constructing,
            bool upgrade,
            bool buildSite)
        {
            List<string> parts = new List<string> { name };
            if (!string.IsNullOrEmpty(level))
            {
                parts.Add(GameText.Get("Common/Level", "Level {0}", level));
            }

            parts.Add(ClaimText(claim));
            if (constructing)
            {
                parts.Add(GameText.Get("Adventure/Tooltips/Build/BuildQueueFull", "Build queue full"));
            }

            if (upgrade)
            {
                parts.Add(GameText.Get("Adventure/AdvancedEndTurnBehaviour/Settlement/Upgrade", "Can upgrade"));
            }

            if (buildSite)
            {
                parts.Add(GameText.Get("Adventure/TownListHUD/AvailableBuildSites", "Available build sites"));
            }

            return ModText.JoinListWithCommas(parts);
        }

        private static string ClaimText(TownListClaimIcon claim)
        {
            switch (claim)
            {
                case TownListClaimIcon.BeingRazed: return ModText.Get(ModStrings.Screens.TownBeingRazed);
                case TownListClaimIcon.Razing: return ModText.Get(ModStrings.Screens.TownRazing);
                case TownListClaimIcon.BeingOccupied: return ModText.Get(ModStrings.Screens.TownBeingOccupied);
                case TownListClaimIcon.Occupying: return ModText.Get(ModStrings.Screens.TownOccupying);
                case TownListClaimIcon.BeingConverted: return ModText.Get(ModStrings.Screens.TownBeingConverted);
                case TownListClaimIcon.Converting: return ModText.Get(ModStrings.Screens.TownConverting);
                default: return string.Empty;
            }
        }
    }
}
