using HarmonyLib;
using SongsOfConquest.Client.Adventure;
using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquest.Client.UI;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The two adventure HUDs the menus of this scene hang off, and the fields they hold them in.
    ///
    /// Neither HUD is visible from the scene container: <c>KingdomInformationHUDInstaller</c> and
    /// <c>CommanderHUDInstaller</c> install into a <c>GameObjectContext</c> of their own, so both are
    /// resolved from the sub-containers (<see cref="SceneSubContainers"/>). The kingdom HUD's menus
    /// are built on first use and read through their providers (<see cref="LazyMenus"/>); the
    /// commander HUD's are on its <c>Settings</c>, which is bound plainly in its sub-container.
    /// </summary>
    public static class HudSources
    {
        private static readonly AccessTools.FieldRef<AdventurePlayerMenu, SendResourcePopup> SendResourceRef =
            AccessTools.FieldRefAccess<AdventurePlayerMenu, SendResourcePopup>("_sendResourcePopup");
        private static readonly AccessTools.FieldRef<AdventurePlayerMenu, GiftTownPopup> GiftTownRef =
            AccessTools.FieldRefAccess<AdventurePlayerMenu, GiftTownPopup>("_giftTownPopup");
        private static readonly AccessTools.FieldRef<AdventureSpellbookOpener, SpellBook> SpellBookRef =
            AccessTools.FieldRefAccess<AdventureSpellbookOpener, SpellBook>("_spellBook");

        /// <summary>The kingdom HUD's menus. Their providers are bound plainly in the HUD's own
        /// sub-container; the HUD's fields hold proxies that are never the menu itself.</summary>
        public static readonly ScreenSource<ResearchMenu> Research =
            ScreenSource<ResearchMenu>.FromOwner(Kingdom<IResearchMenu>(), menu => menu as ResearchMenu);
        public static readonly ScreenSource<KingdomTroopOverviewMenu> TroopOverview =
            ScreenSource<KingdomTroopOverviewMenu>.FromOwner(Kingdom<IKingdomTroopOverviewMenu>(), menu => menu as KingdomTroopOverviewMenu);
        public static readonly ScreenSource<KingdomEntityOverviewMenu> EntityOverview =
            ScreenSource<KingdomEntityOverviewMenu>.FromOwner(Kingdom<IKingdomEntityOverviewMenu>(), menu => menu as KingdomEntityOverviewMenu);
        public static readonly ScreenSource<MarketplaceMenu> Marketplace =
            ScreenSource<MarketplaceMenu>.FromOwner(Kingdom<IMarketplaceMenu>(), menu => menu as MarketplaceMenu);

        /// <summary>The commander HUD's settings: the wielder sheet and the spellbook's opener. The
        /// SETTINGS rather than the HUD, because they are bound plainly and the HUD holds nothing
        /// else the mod reads.</summary>
        public static readonly ScreenSource<CommanderHUD.Settings> Commander =
            ScreenSource<CommanderHUD.Settings>.FromSubContainer(LoadedScenes.AdventureScene);

        /// <summary>The end-turn HUD's settings, bound in its installer's own sub-container, and the
        /// host's multiplayer settings menu they hold (destroyed by the game outside hot-seat and
        /// online games, which reads as a miss).</summary>
        public static readonly ScreenSource<EndTurnHUD.Settings> EndTurn =
            ScreenSource<EndTurnHUD.Settings>.FromSubContainer(LoadedScenes.AdventureScene);
        public static readonly ScreenSource<MultiplayerSettingsMenu> MultiplayerSettings =
            ScreenSource<MultiplayerSettingsMenu>.FromOwner(EndTurn, settings => settings.MultiplayerSettingsMenu);

        /// <summary>The player menu, which the two ally popups hang off in turn.</summary>
        public static readonly ScreenSource<AdventurePlayerMenu> PlayerMenu =
            ScreenSource<AdventurePlayerMenu>.FromOwner(Kingdom<IAdventurePlayerMenu>(), menu => menu as AdventurePlayerMenu);

        private static ScreenSource<T> Kingdom<T>() where T : class
        {
            return LazyMenus.FromSubContainer<T>(LoadedScenes.AdventureScene);
        }

        public static SendResourcePopup SendResource(AdventurePlayerMenu menu)
        {
            return SendResourceRef(menu);
        }

        public static GiftTownPopup GiftTown(AdventurePlayerMenu menu)
        {
            return GiftTownRef(menu);
        }

        public static CommanderSheet Sheet(CommanderHUD.Settings settings)
        {
            return settings.Inventory;
        }

        public static SpellBook Spellbook(CommanderHUD.Settings settings)
        {
            AdventureSpellbookOpener opener = settings.SpellbookOpener;
            return opener == null ? null : SpellBookRef(opener);
        }
    }
}
