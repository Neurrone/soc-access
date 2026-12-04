using System;
using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest.Client.Menu.Popup;
using SongsOfConquest.Client.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The popup that switches the game to another Steam branch.</summary>
    public sealed class SwitchVersionPopupAdapter : IPresent
    {
        private static readonly AccessTools.FieldRef<SwitchBetaBranchPopup, SwitchBetaBranchPopup.Settings> SettingsRef =
            AccessTools.FieldRefAccess<SwitchBetaBranchPopup, SwitchBetaBranchPopup.Settings>("_settings");

        private readonly SwitchBetaBranchPopup _popup;
        private readonly SwitchBetaBranchPopup.Settings _settings;
        private readonly BodyText _branchDescription = new BodyText();
        private readonly BodyText _description = new BodyText();

        public SwitchVersionPopupAdapter(SwitchBetaBranchPopup popup)
        {
            _popup = popup;
            _settings = SettingsRef(popup);
            Branches = new BranchDropdown(_settings.BranchDropdown);
        }

        public string Title
        {
            get { return UITextMeshTextUtility.Spoken(_settings.Title); }
        }

        public BranchDropdown Branches { get; private set; }

        /// <summary>What the game says about the branch the dropdown is on.</summary>
        public IList<string> BranchDescriptionLines
        {
            get { return _branchDescription.Lines(UITextMeshTextUtility.GetEffectiveText(_settings.BranchDescription)); }
        }

        /// <summary>The warning that switching closes the game.</summary>
        public IList<string> DescriptionLines
        {
            get { return _description.Lines(UITextMeshTextUtility.GetEffectiveText(_settings.Description)); }
        }

        public UIButton ConfirmButton
        {
            get { return _settings.ConfirmButton; }
        }

        public UIButton CancelButton
        {
            get { return _settings.CancelButton; }
        }

        public bool IsPresent()
        {
            return GameObjects.IsLive(_popup) && _popup.Active;
        }

        public sealed class BranchDropdown : IDropList
        {
            private readonly UITextMeshDropdown _dropdown;

            public BranchDropdown(UITextMeshDropdown dropdown)
            {
                _dropdown = dropdown;
                GetOptions = () => MenuRows.DropdownOptions(_dropdown);
                GetValue = () => MenuRows.DropdownValue(_dropdown);
                IsEnabled = () => _dropdown != null && _dropdown.Active && _dropdown.Interactable;
                IsVisible = () => GameObjects.IsLive(_dropdown);
                OpenPopup = () => DropdownPopup.Show(_dropdown);
                ClosePopup = () => DropdownPopup.Hide(_dropdown);
                IsPopupOpen = () => DropdownPopup.IsOpen(_dropdown);
                FocusOption = index => DropdownPopup.FocusOption(_dropdown, index);
            }

            public string Key
            {
                get { return "branch"; }
            }

            public Component Subject
            {
                get { return _dropdown; }
            }

            public Func<IReadOnlyList<string>> GetOptions { get; private set; }
            public Func<int> GetValue { get; private set; }
            public Func<bool> IsEnabled { get; private set; }
            public Func<bool> IsVisible { get; private set; }
            public Func<bool> OpenPopup { get; private set; }
            public Func<bool> ClosePopup { get; private set; }
            public Func<bool> IsPopupOpen { get; private set; }
            public Func<int, bool> FocusOption { get; private set; }

            public bool SetValue(int value)
            {
                return MenuRows.SetDropdownValue(_dropdown, value);
            }

            public void Focus()
            {
                NativeSelectionUtility.Select(_dropdown.GetSelectable());
            }
        }
    }
}
