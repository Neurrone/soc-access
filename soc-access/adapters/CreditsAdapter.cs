using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using SongsOfConquest.Client.Menu.Main;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Credits;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>
    /// The game's credits page, with the base game's credits or a campaign's.
    ///
    /// THE PAGE IS HELD STILL while this adapter lives. <c>CreditsMenu.Update</c> is what scrolls it,
    /// by itself and by the mouse wheel, and what starts it over once it has scrolled past the end, so
    /// the component is disabled and <see cref="Reveal"/> scrolls instead. The coroutine that places
    /// the text and fades it in is started by the loading of the text and runs on a disabled component.
    /// </summary>
    public sealed class CreditsAdapter : IPresent, IDisposable
    {
        private static readonly AccessTools.FieldRef<CreditsMenu, RectTransform> ContentRef =
            AccessTools.FieldRefAccess<CreditsMenu, RectTransform>("_child");
        private static readonly AccessTools.FieldRef<CreditsMenu, CreditsParser.LoadedSettings> SettingsRef =
            AccessTools.FieldRefAccess<CreditsMenu, CreditsParser.LoadedSettings>("_loadedCreditsParserSettings");
        private static readonly AccessTools.FieldRef<MainMenuManager, MainMenuManager.Settings> MainMenuSettingsRef =
            AccessTools.FieldRefAccess<MainMenuManager, MainMenuManager.Settings>("_settings");

        // The parser wraps a role in the highlight tag; the text mesh can hand it back as a colour.
        private static readonly Regex Highlight = new Regex(@"^\s*<(color=|hl>)", RegexOptions.Compiled);

        // How much of the screen's height, at the top and at the bottom, the line being read is kept
        // out of: the main menu draws its Back and Options buttons and its footer over the page there.
        private const float Margin = 0.15f;

        private readonly CreditsMenu _menu;
        private readonly MainMenuManagerContainer _managerContainer;

        // Hundreds of lines, so read when the game has built the page and not per frame.
        private RectTransform _rowsContent;
        private IReadOnlyList<CreditsRow> _rows = new CreditsRow[0];

        private IMenuButtonAdapter _backButton;
        private IMenuButtonAdapter _optionsButton;

        public CreditsAdapter(CreditsMenu menu, MainMenuManagerContainer managerContainer)
        {
            _menu = menu;
            _managerContainer = managerContainer;
            _menu.enabled = false;
        }

        /// <summary>The main menu's own word for the page, which draws no title.</summary>
        public string Title
        {
            get { return SpokenLines.Clean(GameText.Get("MainMenu/Credits", "Credits")); }
        }

        public IMenuButtonAdapter BackButton
        {
            get
            {
                SyncHeader();
                return _backButton;
            }
        }

        public IMenuButtonAdapter OptionsButton
        {
            get
            {
                SyncHeader();
                return _optionsButton;
            }
        }

        /// <summary>The credits, line by line. The same list for as long as the page shows the same
        /// text.</summary>
        public IReadOnlyList<CreditsRow> Rows
        {
            get
            {
                RectTransform content = ContentRef(_menu);
                if (!ReferenceEquals(content, _rowsContent))
                {
                    _rowsContent = content;
                    _rows = content != null ? CreditsRow.Of(Read(content, SettingsRef(_menu))) : new List<CreditsRow>();
                }

                return _rows;
            }
        }

        /// <summary>The page is drawn and its text, which loads after it, is written.</summary>
        public bool IsPresent()
        {
            return GameObjects.IsLive(_menu) && ContentRef(_menu) != null;
        }

        /// <summary>Scroll the page so that this line is on the screen.</summary>
        public void Reveal(CreditsRow row)
        {
            if (_menu == null)
            {
                return;
            }

            foreach (object source in row.Sources)
            {
                ScrollView.RevealByMoving(_menu.transform as RectTransform, source as RectTransform, Margin);
            }
        }

        public void Dispose()
        {
            if (_menu != null)
            {
                _menu.enabled = true;
            }
        }

        private static CreditsBlock Read(Transform box, CreditsParser.LoadedSettings loaded)
        {
            CreditsBlock block = new CreditsBlock { IsHorizontal = box.GetComponent<HorizontalLayoutGroup>() != null };
            for (int i = 0; i < box.childCount; i++)
            {
                Transform child = box.GetChild(i);
                UITextMesh text = child.GetComponent<UITextMesh>();
                if (text == null)
                {
                    string logo = CreditsLogos.NameOf(child.GetComponent<UIImage>());
                    block.Children.Add(logo != null
                        ? new CreditsBlock { LogoName = logo, Source = child }
                        : Read(child, loaded));
                    continue;
                }

                block.Children.Add(new CreditsBlock
                {
                    Text = UITextMeshTextUtility.Spoken(text) ?? string.Empty,
                    IsHighlighted = Highlight.IsMatch(UITextMeshTextUtility.GetEffectiveText(text)),
                    IsHeading = loaded != null && IsHeading(child, loaded.Settings),
                    Source = child
                });
            }

            return block;
        }

        /// <summary>Which of the parser's prefabs the text is a copy of. Names and roles are copies of
        /// the Text one.</summary>
        private static bool IsHeading(Transform text, CreditsParser.Settings prefabs)
        {
            return IsCopyOf(text, prefabs.Header) || IsCopyOf(text, prefabs.Highlight) || IsCopyOf(text, prefabs.Caption);
        }

        private static bool IsCopyOf(Transform text, Component prefab)
        {
            return prefab != null && text.name == prefab.name + "(Clone)";
        }

        private void SyncHeader()
        {
            if (_backButton != null)
            {
                return;
            }

            MainMenuManager manager = _managerContainer != null ? _managerContainer.CurrentManager as MainMenuManager : null;
            MainMenuManager.Settings settings = manager != null ? MainMenuSettingsRef(manager) : null;
            if (settings == null)
            {
                return;
            }

            _backButton = new StandardMenuButtonAdapter(settings.BackButton);
            _optionsButton = new OptionsMenuButtonAdapter(settings.OptionsButton);
        }
    }
}
