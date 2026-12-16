using HarmonyLib;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.Menu.Main;
using SongsOfConquest.Client.Menu.Popup;
using SongsOfConquest.ClientView.Menu.Main;
using SongsOfConquest.Credits;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// Where the main-menu pages and the shared footer are found, and the names of the scenes they live in.
    ///
    /// The main menu loads each of its pages as an ADDITIVE scene of its own and unloads the
    /// previous one (<c>MainMenuSceneLoader.GetSceneName</c>), so every source here is gated to one
    /// scene name and costs nothing while that scene is not loaded. The scene set is what the
    /// sources' memo is keyed on, so entering and leaving a page is the only event any of them
    /// needs.
    ///
    /// Each shape was checked in the REPL on 2026-09-09:
    ///
    /// - <c>MainMenu</c> is a component on the SceneContext's own ROOT object of
    ///   <c>MainMenuContentScene</c>, so a <c>GetComponent</c> per root finds it.
    /// - <c>CampaignMenu</c> (object <c>CampaignSelectMenu</c>) and
    ///   <c>TaleButtonLayoutCoordinator</c> (object <c>LayoutContainer</c>) are unbound
    ///   <c>MonoBehaviour</c>s under their scene's root, so each is one gated walk of that scene's
    ///   roots.
    /// - <c>CustomCampaignSelectMenuBehavior</c> and <c>CampaignMapSelectMenu</c> are plain classes
    ///   bound <c>NonLazy</c> into a <c>GameObjectContext</c>'s own sub-container, which neither the
    ///   scene nor the project container can see into, so both come from
    ///   <see cref="SceneSubContainers"/>.
    /// - The campaign map page's information view is bound LAZILY, so resolving it would construct
    ///   it; it is read off the menu's own field instead. The menu is <c>NonLazy</c> and takes the
    ///   view as a constructor argument, so the field is filled by the time the menu exists.
    /// </summary>
    public static class MainMenuSources
    {
        /// <summary>The scene every main-menu page is loaded over; it holds the shared footer.</summary>
        public const string StartScene = "MainMenuStartScene";

        /// <summary>The main menu itself.</summary>
        public const string MainMenuScene = "MainMenuContentScene";

        /// <summary>The campaign and tale select page.</summary>
        public const string CampaignSelectScene = "CampaignSelectScene";

        /// <summary>The tale select page.</summary>
        public const string TaleSelectScene = "TaleSelectScene";

        /// <summary>The community campaigns page.</summary>
        public const string CustomCampaignSelectScene = "CustomCampaignSelectScene";

        /// <summary>A campaign's mission map.</summary>
        public const string CampaignMapSelectScene = "CampaignMapSelectScene";

        /// <summary>The credits, the base game's or a finished campaign's.</summary>
        public const string CreditsScene = "CreditsScene";

        private static readonly AccessTools.FieldRef<CampaignMapSelectMenu, ICampaignMapSelectedInformationView> InformationViewRef =
            AccessTools.FieldRefAccess<CampaignMapSelectMenu, ICampaignMapSelectedInformationView>("_informationView");

        private static readonly AccessTools.FieldRef<BetaBranchButton, SwitchBetaBranchPopup> SwitchVersionRef =
            AccessTools.FieldRefAccess<BetaBranchButton, SwitchBetaBranchPopup>("_switchBetaBranchPopup");

        public static readonly ScreenSource<MainMenu> Main =
            ScreenSource<MainMenu>.FromSceneRoot(MainMenuScene);

        /// <summary>The Discord link, the only <c>OpenURL</c> in the main menu's own scene.</summary>
        public static readonly ScreenSource<OpenURL> Discord =
            ScreenSource<OpenURL>.FromRootWalk(MainMenuScene);

        /// <summary>The DLC pages and their buttons, off the component of the main menu's popup canvas
        /// that creates them.</summary>
        public static readonly AdaptedSource<MainMenuDLCMenuAddressableLoader, DlcMenus> Dlc =
            new AdaptedSource<MainMenuDLCMenuAddressableLoader, DlcMenus>(
                ScreenSource<MainMenuDLCMenuAddressableLoader>.FromRootWalk(MainMenuScene),
                loader => new DlcMenus(loader));

        /// <summary>The changelog's button and text, and the way to its window.</summary>
        public static readonly ScreenSource<ReadURL> Changelog =
            ScreenSource<ReadURL>.FromRootWalk(StartScene);

        public static readonly ScreenSource<MainMenuBuildInfo> BuildInfo =
            ScreenSource<MainMenuBuildInfo>.FromRootWalk(StartScene);

        public static readonly ScreenSource<BetaBranchButton> BetaBranch =
            ScreenSource<BetaBranchButton>.FromRootWalk(StartScene);

        /// <summary>The popup the version button opens, held by that button.</summary>
        public static readonly ScreenSource<SwitchBetaBranchPopup> SwitchVersion =
            ScreenSource<SwitchBetaBranchPopup>.FromOwner(BetaBranch, button => SwitchVersionRef(button));

        public static readonly ScreenSource<CampaignMenu> Campaign =
            ScreenSource<CampaignMenu>.FromRootWalk(CampaignSelectScene);

        public static readonly ScreenSource<TaleButtonLayoutCoordinator> TaleSelect =
            ScreenSource<TaleButtonLayoutCoordinator>.FromRootWalk(TaleSelectScene);

        public static readonly ScreenSource<CustomCampaignSelectMenuBehavior> CustomCampaignSelect =
            ScreenSource<CustomCampaignSelectMenuBehavior>.FromSubContainer(CustomCampaignSelectScene);

        public static readonly ScreenSource<CampaignMapSelectMenu> CampaignMapSelect =
            ScreenSource<CampaignMapSelectMenu>.FromSubContainer(CampaignMapSelectScene);

        /// <summary>The credits' scrolling text, an unbound object under its scene's canvas.</summary>
        public static readonly ScreenSource<CreditsMenu> Credits =
            ScreenSource<CreditsMenu>.FromRootWalk(CreditsScene);

        /// <summary>The way to the running main menu's header (Back, Options), for a page that holds no
        /// reference to it. A project singleton the main menu's own manager is built with, so it exists
        /// whenever a main-menu page does.</summary>
        public static readonly ScreenSource<MainMenuManagerContainer> ManagerContainer =
            ScreenSource<MainMenuManagerContainer>.FromProject();

        /// <summary>The information panel down the right of the campaign map page, read off the
        /// menu that owns it rather than resolved, because its binding is lazy.</summary>
        public static readonly ScreenSource<CampaignMapSelectedInformationView> CampaignMapSelectInformation =
            ScreenSource<CampaignMapSelectedInformationView>.FromOwner(
                CampaignMapSelect,
                menu => InformationViewRef(menu) as CampaignMapSelectedInformationView);
    }
}
