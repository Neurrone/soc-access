using System;
using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Menu.Main;
using SongsOfConquest.Client.UI;
using SongsOfConquest.ClientView.Menu.Main;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The main menu's DLC pages and the buttons that open them. The game has a menu, a button and a
    /// map link class per DLC, the same code with the same field names each time, so they are read by
    /// name through one <see cref="DlcPage"/> here.
    /// </summary>
    public sealed class DlcMenus
    {
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, GameObject> VanirRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, GameObject>("_vanirInstance");
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, GameObject> RootsRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, GameObject>("_rootsInstance");
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, GameObject> YulanRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, GameObject>("_yulanInstance");
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, MainMenuVanirDLCButton[]> VanirButtonsRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, MainMenuVanirDLCButton[]>("_vanirButtons");
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, MainMenuRootsDLCButton[]> RootsButtonsRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, MainMenuRootsDLCButton[]>("_rootsButtons");
        private static readonly AccessTools.FieldRef<MainMenuDLCMenuAddressableLoader, MainMenuYulanDLCButton[]> YulanButtonsRef =
            AccessTools.FieldRefAccess<MainMenuDLCMenuAddressableLoader, MainMenuYulanDLCButton[]>("_yulanButtons");

        private readonly List<DlcPage> _pages = new List<DlcPage>();

        /// <param name="loader">Its <c>Awake</c> instantiates the three pages, closed, and waits for
        /// them, so they are all there once the scene is loaded.</param>
        public DlcMenus(MainMenuDLCMenuAddressableLoader loader)
        {
            Add<VanirDLCMenu, VanirMapLinkButton>(VanirRef(loader), VanirButtonsRef(loader), "MainMenu/VanirDLC/Title", "Vanir", menu => menu.DoPlayerOwnDlc());
            Add<RootsDLCMenu, RootsMapLinkButton>(RootsRef(loader), RootsButtonsRef(loader), "MainMenu/RootsDLC/Title", "Roots", menu => menu.DoPlayerOwnDlc());
            Add<YulanDLCMenu, YulanMapLinkButton>(YulanRef(loader), YulanButtonsRef(loader), "MainMenu/YulanDLC/Title", "Yulan", menu => menu.DoPlayerOwnDlc());
        }

        /// <summary>The pages in the order their buttons are drawn, left to right.</summary>
        public IReadOnlyList<DlcPage> Pages
        {
            get { return _pages; }
        }

        /// <summary>The page that is open, or null.</summary>
        public DlcPage Open
        {
            get
            {
                foreach (DlcPage page in _pages)
                {
                    if (page.IsOpen)
                    {
                        return page;
                    }
                }

                return null;
            }
        }

        private void Add<TMenu, TLink>(GameObject instance, Component[] buttons, string titleKey, string fallback, Func<TMenu, bool> owns)
            where TMenu : Component
            where TLink : Component
        {
            TMenu menu = instance != null ? instance.GetComponent<TMenu>() : null;
            if (menu != null)
            {
                _pages.Add(new DlcPage(menu, typeof(TLink), SmallButton(buttons), titleKey, fallback, () => owns(menu)));
            }
        }

        /// <summary>The main menu draws two buttons for each page: an icon beside the logo, coloured
        /// or grey by whether the DLC is owned, and a banner in the corner. The icon is the one read.
        /// </summary>
        private static UIButton SmallButton(Component[] buttons)
        {
            foreach (Component button in buttons ?? new Component[0])
            {
                if (button != null && button.GetComponent<ShowImageDependingOnAddonOwnership>() != null)
                {
                    return DlcPage.Read<UIButton>(button, "_button");
                }
            }

            return null;
        }
    }

    /// <summary>One DLC's page, open or closed, and the main menu's button for it.</summary>
    public sealed class DlcPage
    {
        private readonly string _titleKey;
        private readonly string _titleFallback;
        private readonly Func<bool> _owns;
        private readonly Type _linkType;
        private readonly GameObject _container;

        public DlcPage(Component menu, Type linkType, UIButton button, string titleKey, string titleFallback, Func<bool> owns)
        {
            Menu = menu;
            Button = button;
            _linkType = linkType;
            _titleKey = titleKey;
            _titleFallback = titleFallback;
            _owns = owns;
            _container = Read<GameObject>(menu, "_container");
        }

        public Component Menu { get; private set; }

        /// <summary>The main menu's button. A click opens this page whether or not the DLC is owned;
        /// only on the consoles does it go to the store instead.</summary>
        public UIButton Button { get; private set; }

        public string Title
        {
            get { return SpokenText.Get(_titleKey, _titleFallback); }
        }

        public bool IsOpen
        {
            get { return Menu != null && GameObjects.IsLive(_container); }
        }

        public bool IsOwned()
        {
            return Menu != null && _owns();
        }

        /// <summary>The map links, in the order the page draws them.</summary>
        public List<DlcMapLink> FindLinks()
        {
            List<DlcMapLink> links = new List<DlcMapLink>();
            foreach (Component link in _container.GetComponentsInChildren(_linkType, true))
            {
                links.Add(new DlcMapLink(link));
            }

            return links;
        }

        public static T Read<T>(object from, string field) where T : class
        {
            return AccessTools.Field(from.GetType(), field).GetValue(from) as T;
        }
    }

    public interface IDlcMapLink
    {
        string Name { get; }

        /// <summary>What kind of map it is, in the game's words: Story, Conquest, Challenge.</summary>
        string Kind { get; }

        /// <summary>The padlock is drawn: the DLC is not owned, and a click does nothing.</summary>
        bool IsLocked { get; }

        /// <summary>The tick is drawn, with the game's word for it, or null. A map has it once won, a
        /// tale once any of its levels is.</summary>
        string PlayedText { get; }

        Tooltip Tooltip { get; }

        bool Activate();
    }

    /// <summary>One map or tale on a DLC's page.</summary>
    public sealed class DlcMapLink : IDlcMapLink
    {
        private readonly Component _link;
        private readonly UITextMesh _name;
        private readonly UITextMesh _kind;
        private readonly GameObject _padlock;
        private readonly GameObject _played;
        private readonly CanvasGroup _playedGroup;
        private readonly bool _isTale;

        public DlcMapLink(Component link)
        {
            _link = link;
            _name = DlcPage.Read<UITextMesh>(link, "_mapNameLabel");
            _kind = DlcPage.Read<UITextMesh>(link, "_subtitleLabel");
            _padlock = DlcPage.Read<GameObject>(link, "_padLockObject");
            _played = DlcPage.Read<GameObject>(link, "_playedObject");
            _playedGroup = _played != null ? _played.GetComponent<CanvasGroup>() : null;
            _isTale = (bool)AccessTools.Field(link.GetType(), "_isTale").GetValue(link);
            Button = DlcPage.Read<UIButton>(link, "_button");
            Tooltip = Tooltip.ForComponent(Button, GlobalLocalizationVariables.LocalizationHandler);
        }

        public UIButton Button { get; private set; }

        public Tooltip Tooltip { get; private set; }

        public string Name
        {
            get { return UITextMeshTextUtility.Spoken(_name); }
        }

        public string Kind
        {
            get { return UITextMeshTextUtility.Spoken(_kind); }
        }

        public bool IsLocked
        {
            get { return GameObjects.IsLive(_padlock); }
        }

        public string PlayedText
        {
            get
            {
                // Yulan's tale keeps its tick active and drawn at no opacity, played or not.
                if (!GameObjects.IsLive(_played) || (_playedGroup != null && _playedGroup.alpha <= 0f))
                {
                    return null;
                }

                return _isTale
                    ? SpokenText.Get("Lobby/MapSelect/Filter/FilterButton/Played", "Played")
                    : SpokenText.Get("Lobby/MapSelect/Filter/FilterButton/Completed", "Completed");
            }
        }

        public bool IsVisible
        {
            get { return GameObjects.IsLive(_link); }
        }

        /// <summary>The game's own click: the campaign page for a tale, the lobby for a map, nothing
        /// for a locked one.</summary>
        public bool Activate()
        {
            return NativeSelectionUtility.Click(Button);
        }
    }

    /// <summary>A DLC's page while it is open.</summary>
    public sealed class DlcMenuAdapter : IPresent
    {
        private readonly DlcPage _page;

        public DlcMenuAdapter(DlcPage page)
        {
            _page = page;
            Links = page.FindLinks();
            StoreButton = DlcPage.Read<UIButton>(page.Menu, "_notOwningDLCContainer");
            CloseButton = DlcPage.Read<UIButton>(page.Menu, "_closeButton");
        }

        public IReadOnlyList<DlcMapLink> Links { get; private set; }

        /// <summary>The bar drawn over the page of a DLC that is not owned. A click opens the store.
        /// </summary>
        public UIButton StoreButton { get; private set; }

        /// <summary>"Buy DLC (external link)". The bar itself draws "Buy DLC" and the external link as
        /// an icon; this is the game's own text for the two, which it has for Vanir and Roots and not for
        /// Yulan; the Vanir one names no DLC, as the bar's own label does not.</summary>
        public string StoreLabel
        {
            get { return SpokenText.Get("MainMenu/VanirDLC/BuyLinkTooltip", "Buy DLC (external link)"); }
        }

        public UIButton CloseButton { get; private set; }

        public string Title
        {
            get { return _page.Title; }
        }

        public bool IsPresent()
        {
            return _page.IsOpen;
        }

        public bool Close()
        {
            return NativeSelectionUtility.Click(CloseButton);
        }
    }
}
