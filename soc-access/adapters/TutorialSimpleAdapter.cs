using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Menu;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    public sealed class TutorialSimpleAdapter : IPresent
    {
        private static readonly AccessTools.FieldRef<TutorialMenu, GameObject> TopContainerRef =
            AccessTools.FieldRefAccess<TutorialMenu, GameObject>("_topContainer");
        private static readonly AccessTools.FieldRef<TutorialMenu, RectTransform> PanelRectRef =
            AccessTools.FieldRefAccess<TutorialMenu, RectTransform>("_panelRect");
        private static readonly AccessTools.FieldRef<TutorialMenu, TutorialSimplePopup> SimplePopupRef =
            AccessTools.FieldRefAccess<TutorialMenu, TutorialSimplePopup>("_simplePopup");
        private static readonly AccessTools.FieldRef<TutorialSimplePopup, UITextMesh> TitleTextRef =
            AccessTools.FieldRefAccess<TutorialSimplePopup, UITextMesh>("_titleText");
        private static readonly AccessTools.FieldRef<TutorialSimplePopup, UITextMesh> BodyTextRef =
            AccessTools.FieldRefAccess<TutorialSimplePopup, UITextMesh>("_text");
        private static readonly AccessTools.FieldRef<TutorialSimplePopup, UIButton> OkButtonRef =
            AccessTools.FieldRefAccess<TutorialSimplePopup, UIButton>("_okButton");
        private static readonly AccessTools.FieldRef<TutorialSimplePopup, UIToggle> ToggleRef =
            AccessTools.FieldRefAccess<TutorialSimplePopup, UIToggle>("_uiToggle");
        private static readonly AccessTools.FieldRef<TutorialMenu, ITutorialEntry> CurrentTutorialRef =
            AccessTools.FieldRefAccess<TutorialMenu, ITutorialEntry>("_currentTutorial");

        private readonly TutorialMenu _menu;

        public TutorialSimpleAdapter(TutorialMenu menu)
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
            TutorialSimplePopup simplePopup = SimplePopup;
            return top != null
                && top.activeInHierarchy
                && simplePopup != null
                && simplePopup.gameObject.activeInHierarchy
                && (panel == null || !panel.gameObject.activeInHierarchy);
        }

        public string Header
        {
            get { return SpokenLines.Clean(UITextMeshTextUtility.GetEffectiveText(TitleTextRef(SimplePopup))); }
        }

        public string Description
        {
            get { return _description.Joined(RawDescription); }
        }

        /// <summary>The paragraphs the game broke the tutorial's text into, kept apart rather than
        /// collapsed: the popup reads a paragraph at a time.</summary>
        public IList<string> DescriptionLines
        {
            get { return _description.Lines(RawDescription); }
        }

        // The text, split at most once a frame: the guard, the node and the screen's own name all
        // ask for it (AGENTS.md, Performance).
        private readonly BodyText _description = new BodyText();

        private string RawDescription
        {
            get { return UITextMeshTextUtility.GetEffectiveText(BodyTextRef(SimplePopup)); }
        }

        public string TutorialsToggleLabel
        {
            get { return SpokenText.Get("Tutorial/TutorialPopup/ShowTutorialCheckbox", ModText.Get(ModStrings.Screens.ShowTutorials)); }
        }

        /// <summary>The component the game draws the OK button with, or null where the popup has
        /// none.</summary>
        public Component OkButton
        {
            get { return OkButtonRef(SimplePopup); }
        }

        /// <summary>The component the game draws the show-tutorials checkbox with, or null.</summary>
        public Component TutorialsToggle
        {
            get { return ToggleRef(SimplePopup); }
        }

        /// <summary>Whether the game is drawing the OK button at all.</summary>
        public bool IsOkVisible()
        {
            UIButton button = OkButtonRef(SimplePopup);
            return button != null && button.Active;
        }

        /// <summary>Whether the game is taking a press of the OK button.</summary>
        public bool IsOkEnabled()
        {
            UIButton button = OkButtonRef(SimplePopup);
            return button != null && button.Interactable;
        }

        public bool IsTutorialsChecked()
        {
            UIToggle toggle = ToggleRef(SimplePopup);
            return toggle != null && toggle.ToggleValue;
        }

        public bool ActivateOk()
        {
            return NativeSelectionUtility.Click(OkButtonRef(SimplePopup));
        }

        public void ToggleTutorials()
        {
            UIToggle toggle = ToggleRef(SimplePopup);
            if (toggle != null)
            {
                toggle.ToggleValue = !toggle.ToggleValue;
            }
        }

        /// <summary>The tutorial the popup is showing. Its identity is how a tutorial REPLACED IN
        /// PLACE is told from the one before it: <c>TutorialManager.ShowTutorialInternal</c> closes
        /// and re-opens the menu in one call, so neither the menu object nor the popup ever
        /// changes. Read off the menu before any adapter is built, as the screen's subject.</summary>
        public static ITutorialEntry CurrentTutorialOf(TutorialMenu menu)
        {
            return menu != null ? CurrentTutorialRef(menu) : null;
        }

        private TutorialSimplePopup SimplePopup
        {
            get { return _menu != null ? SimplePopupRef(_menu) : null; }
        }
    }
}
