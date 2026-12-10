using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class TutorialSlideshowAdapter : IPresent
    {
        private static readonly AccessTools.FieldRef<TutorialMenu, GameObject> TopContainerRef =
            AccessTools.FieldRefAccess<TutorialMenu, GameObject>("_topContainer");
        private static readonly AccessTools.FieldRef<TutorialMenu, RectTransform> PanelRectRef =
            AccessTools.FieldRefAccess<TutorialMenu, RectTransform>("_panelRect");
        private static readonly AccessTools.FieldRef<TutorialMenu, UITextMesh> HeaderTextRef =
            AccessTools.FieldRefAccess<TutorialMenu, UITextMesh>("_tutorialEntryHeaderText");
        private static readonly AccessTools.FieldRef<TutorialMenu, UITextMesh> DescriptionTextRef =
            AccessTools.FieldRefAccess<TutorialMenu, UITextMesh>("_tutorialEntryDescriptionText");
        private static readonly AccessTools.FieldRef<TutorialMenu, UIToggle> TutorialsToggleRef =
            AccessTools.FieldRefAccess<TutorialMenu, UIToggle>("_tutorialsToggle");
        private static readonly AccessTools.FieldRef<TutorialMenu, UIButton> CloseButtonRef =
            AccessTools.FieldRefAccess<TutorialMenu, UIButton>("_closeButton");
        private static readonly AccessTools.FieldRef<TutorialMenu, TutorialSimplePopup> SimplePopupRef =
            AccessTools.FieldRefAccess<TutorialMenu, TutorialSimplePopup>("_simplePopup");
        private static readonly AccessTools.FieldRef<TutorialMenu, int> CurrentPageRef =
            AccessTools.FieldRefAccess<TutorialMenu, int>("_currentPage");
        private static readonly AccessTools.FieldRef<TutorialMenu, ITutorialEntry> CurrentTutorialRef =
            AccessTools.FieldRefAccess<TutorialMenu, ITutorialEntry>("_currentTutorial");
        private static readonly AccessTools.FieldRef<TutorialMenu, ILocalizationHandler> LocalizationRef =
            AccessTools.FieldRefAccess<TutorialMenu, ILocalizationHandler>("_localization");
        private static readonly MethodInfo UpdatePageMethod =
            AccessTools.Method(typeof(TutorialMenu), "UpdatePage");

        private readonly TutorialMenu _menu;

        // Each page's paragraphs, read once: an adapter lives for one tutorial in one language.
        private IList<string>[] _pageLines;

        public TutorialSlideshowAdapter(TutorialMenu menu)
        {
            _menu = menu;
        }

        public object SourceKey
        {
            get { return _menu; }
        }

        public bool IsPresent()
        {
            if (_menu == null)
            {
                return false;
            }

            GameObject top = TopContainerRef(_menu);
            RectTransform panel = PanelRectRef(_menu);
            TutorialSimplePopup simplePopup = SimplePopupRef(_menu);
            return GameObjects.IsLive(top)
                && panel != null
                && panel.gameObject != null
                && panel.gameObject.activeInHierarchy
                && (simplePopup == null || !simplePopup.gameObject.activeInHierarchy);
        }

        public string Header
        {
            get { return SpokenLines.Clean(UITextMeshTextUtility.GetEffectiveText(HeaderTextRef(_menu))); }
        }

        /// <summary>The paragraphs of <paramref name="page"/>, read from the localized text the game
        /// writes into the description box when it turns to that page (<c>UpdatePage</c>), so a page
        /// reads its own words before the panel has been turned to it.</summary>
        public IList<string> PageLines(int page)
        {
            ITutorialEntry tutorial = CurrentTutorial;
            if (tutorial == null || tutorial.SlideShowPages == null || page < 0 || page >= tutorial.SlideShowPages.Count)
            {
                return null;
            }

            if (_pageLines == null || _pageLines.Length != tutorial.SlideShowPages.Count)
            {
                _pageLines = new IList<string>[tutorial.SlideShowPages.Count];
            }

            if (_pageLines[page] == null)
            {
                ILocalizationHandler localization = LocalizationRef(_menu);
                TutorialPage tutorialPage = tutorial.SlideShowPages[page];
                if (localization == null)
                {
                    return null;
                }

                _pageLines[page] = SpokenLines.Of(new[] { localization.GetText(tutorialPage.DescriptionKey) });
            }

            return _pageLines[page];
        }

        public string TutorialsToggleLabel
        {
            get { return SpokenText.Get("Tutorial/TutorialPopup/ShowTutorialCheckbox", ModText.Get(ModStrings.Screens.ShowTutorials)); }
        }

        /// <summary>The text mesh the panel writes each page's description into - one viewer the game
        /// rewrites per page, and the only thing on screen that draws a page at all.</summary>
        public Component DescriptionBox
        {
            get { return _menu != null ? DescriptionTextRef(_menu) : null; }
        }

        /// <summary>The component the game draws the show-tutorials checkbox with, or null.</summary>
        public Component TutorialsToggle
        {
            get { return _menu != null ? TutorialsToggleRef(_menu) : null; }
        }

        /// <summary>The component the game draws the closing button with, or null.</summary>
        public Component CloseButton
        {
            get { return _menu != null ? CloseButtonRef(_menu) : null; }
        }

        /// <summary>What the game writes on the closing button ("Got it!").</summary>
        public string CloseLabel
        {
            get { return MenuButtonTextUtility.GetStandardButtonLabel(_menu != null ? CloseButtonRef(_menu) : null); }
        }

        /// <summary>How many pages the tutorial the panel is showing has.</summary>
        public int PageCount
        {
            get
            {
                ITutorialEntry tutorial = CurrentTutorial;
                return tutorial != null && tutorial.SlideShowPages != null ? tutorial.SlideShowPages.Count : 0;
            }
        }

        /// <summary>Which page the panel is showing, counted from zero.</summary>
        public int CurrentPage
        {
            get { return _menu != null ? CurrentPageRef(_menu) : 0; }
        }

        /// <summary>
        /// Turn the panel to <paramref name="page"/>. The menu offers no page-by-index call of its
        /// own - <c>HandleOnHorizontal</c> steps one page at a time off the arrow clicks - so this
        /// sets the page index the menu keeps and calls its own redraw, which is what the arrows do
        /// after they have moved the index (owner's choice 2026-09-07 over replaying arrow clicks).
        /// <c>UpdatePage</c> is also what records that the last page has been seen, so a turn to the
        /// end enables the closing button exactly as clicking through would.
        /// </summary>
        public bool ShowPage(int page)
        {
            if (_menu == null || UpdatePageMethod == null || page < 0 || page >= PageCount)
            {
                return false;
            }

            try
            {
                CurrentPageRef(_menu) = page;
                UpdatePageMethod.Invoke(_menu, null);
                return true;
            }
            catch (System.Exception exception)
            {
                SocAccessMod.Instance?.LogWarning("Failed to turn the tutorial to page " + page + ": " + exception.Message);
                return false;
            }
        }

        /// <summary>Whether the game is drawing the closing button at all.</summary>
        public bool IsCloseVisible()
        {
            UIButton button = _menu != null ? CloseButtonRef(_menu) : null;
            return button != null && button.Active;
        }

        /// <summary>Whether the game is taking a press of the closing button - it enables it once the
        /// last page has been shown.</summary>
        public bool IsCloseEnabled()
        {
            UIButton button = _menu != null ? CloseButtonRef(_menu) : null;
            return button != null && button.Interactable;
        }

        public bool IsTutorialsChecked()
        {
            UIToggle toggle = TutorialsToggleRef(_menu);
            return toggle != null && toggle.ToggleValue;
        }

        public bool ActivateClose()
        {
            return NativeSelectionUtility.Click(CloseButtonRef(_menu));
        }

        public void ToggleTutorials()
        {
            UIToggle toggle = TutorialsToggleRef(_menu);
            if (toggle != null)
            {
                toggle.ToggleValue = !toggle.ToggleValue;
            }
        }

        /// <summary>The tutorial the menu is showing. Its identity is how a tutorial REPLACED IN
        /// PLACE is told from the one before it: <c>TutorialManager.ShowTutorialInternal</c> closes
        /// and re-opens the menu in one call, so neither the menu object nor the panel ever
        /// changes. Read off the menu before any adapter is built, as the screen's subject.</summary>
        public static ITutorialEntry CurrentTutorialOf(TutorialMenu menu)
        {
            return menu != null ? CurrentTutorialRef(menu) : null;
        }

        public ITutorialEntry CurrentTutorial
        {
            get { return CurrentTutorialOf(_menu); }
        }
    }
}
