using System.Collections.Generic;
using HarmonyLib;
using SongsOfConquest;
using SongsOfConquest.Client.Menu.Popup;
using SongsOfConquest.Client.UI;
using SongsOfConquest.Common.Localization;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using UnityEngine;

namespace SongsOfConquestAccess.Adapters
{
    /// <summary>The report-player popup read as native facts. Subjects are null under test, which the
    /// screen answers with a synthetic node.</summary>
    public interface IReportPlayerAdapter : IPresent
    {
        string Header { get; }

        /// <summary>The line that names the reported player, in the game's words ("Player: Foo").</summary>
        string PlayerText { get; }

        /// <summary>The reason dropdown; its value is -1 until a reason is chosen.</summary>
        MenuRowDropdown Reason { get; }
        Component ReasonSubject { get; }

        BugReportField Description { get; }
        BugReportButton Confirm { get; }
        BugReportButton Cancel { get; }
    }

    /// <summary>
    /// Reads one live <c>ReportPlayerPopup</c>. The header, the reason prompt, the description prompt
    /// and the send button's text are written by the prefab's own localizers, not held by the popup,
    /// so the first three are read by their localization keys.
    /// </summary>
    public sealed class ReportPlayerAdapter : IReportPlayerAdapter
    {
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, UITextMesh> PlayerNameRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, UITextMesh>("_playerName");
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, UITextMeshDropdown> ReasonRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, UITextMeshDropdown>("_reasonDropdown");
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, UITextMeshInputField> DescriptionRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, UITextMeshInputField>("_reasonInputText");
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, UIButton> ConfirmRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, UIButton>("_confirmButton");
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, UIButton> CancelRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, UIButton>("_cancelButton");
        private static readonly AccessTools.FieldRef<ReportPlayerPopup, ILocalizationHandler> LocalizationRef =
            AccessTools.FieldRefAccess<ReportPlayerPopup, ILocalizationHandler>("_localizationHandler");

        private readonly ReportPlayerPopup _popup;
        private readonly ILocalizationHandler _localization;
        private readonly UITextMesh _playerName;
        private readonly UITextMeshDropdown _reason;
        private readonly UITextMeshInputField _description;
        private readonly UIButton _confirm;
        private readonly UIButton _cancel;
        private readonly BugReportField _descriptionRecord;
        private readonly BugReportButton _confirmRecord;
        private readonly BugReportButton _cancelRecord;

        public ReportPlayerAdapter(ReportPlayerPopup popup)
        {
            _popup = popup;
            _localization = LocalizationRef(popup);
            _playerName = PlayerNameRef(popup);
            _reason = ReasonRef(popup);
            _description = DescriptionRef(popup);
            _confirm = ConfirmRef(popup);
            _cancel = CancelRef(popup);

            Reason = new MenuRowDropdown(
                "reason",
                () => Text("Common/ReportPlayerPopup/ReasonPlaceholder"),
                ReasonOptions,
                // Not MenuRows.DropdownValue, which answers the first entry for the popup's -1.
                () => _reason.DropdownValue,
                value => MenuRows.SetDropdownValue(_reason, value),
                () => NativeSelectionUtility.Select(_reason.GetSelectable()),
                () => _reason.Active && _reason.Interactable,
                () => GameObjects.IsLive(_reason),
                () => null,
                () => DropdownPopup.Show(_reason),
                () => DropdownPopup.Hide(_reason),
                () => DropdownPopup.IsOpen(_reason),
                index => DropdownPopup.FocusOption(_reason, index));
            _descriptionRecord = new BugReportField
            {
                Value = () => _description.InputFieldValue ?? string.Empty,
                Field = _description,
            };
            _confirmRecord = Record(_confirm);
            _cancelRecord = Record(_cancel);
        }

        public bool IsPresent()
        {
            return GameObjects.IsLive(_popup);
        }

        public string Header
        {
            get { return Text("Common/ReportPlayerPopup/Header"); }
        }

        public string PlayerText
        {
            get { return UITextMeshTextUtility.Spoken(_playerName); }
        }

        public MenuRowDropdown Reason { get; private set; }

        public Component ReasonSubject
        {
            get { return _reason; }
        }

        public BugReportField Description
        {
            get
            {
                _descriptionRecord.Label = Text("Common/ReportPlayerPopup/DescriptionPlaceholder");
                _descriptionRecord.Enabled = _description.Interactable;
                _descriptionRecord.Visible = _description.Active;
                return _descriptionRecord;
            }
        }

        public BugReportButton Confirm
        {
            get { return Refresh(_confirmRecord, _confirm, "Common/ReportPlayerPopup/SendReportButton"); }
        }

        public BugReportButton Cancel
        {
            get { return Refresh(_cancelRecord, _cancel, "Common/Cancel"); }
        }

        private static BugReportButton Record(UIButton button)
        {
            return new BugReportButton
            {
                Enabled = () => button.Interactable,
                Subject = button,
                Click = () => NativeSelectionUtility.Click(button),
            };
        }

        private BugReportButton Refresh(BugReportButton record, UIButton button, string fallbackKey)
        {
            string label = MenuButtonTextUtility.GetStandardButtonLabel(button);
            record.Label = string.IsNullOrWhiteSpace(label) ? Text(fallbackKey) : label;
            record.Visible = MenuButtonAdapterBase.IsButtonVisible(button);
            return record;
        }

        // The game fills the list when the popup is made, before its texts are loaded, so every option is
        // left as its bare localization key, on screen too.
        private IReadOnlyList<string> ReasonOptions()
        {
            List<string> options = new List<string>(MenuRows.DropdownOptions(_reason));
            for (int i = 0; i < options.Count; i++)
            {
                string text = Text(options[i]);
                if (!string.IsNullOrEmpty(text))
                {
                    options[i] = text;
                }
            }

            return options;
        }

        private string Text(string key)
        {
            return SpokenLines.Clean(GameText.Get(_localization, key, string.Empty));
        }
    }
}
