using System.Collections.Generic;
using SongsOfConquest.Client.Menu.Popup;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The popup that reports another player to the developers, opened by Report in the player actions
    /// menu (<see cref="PlatformUserMenuScreen"/>), which the game closes as it opens this one. Read as
    /// drawn: the player, the reason dropdown, the description, then the buttons from left to right.
    ///
    /// CONFIRM SENDS A REAL REPORT, so only activating its own node presses it. The popup registers
    /// nothing on the description's submit, and this screen adds nothing to it, so Enter in the box
    /// only ends the edit. The game's selection is cleared, not moved to the button, while the cursor
    /// is on Confirm: a selected button is pressed by the game's own submit key.
    ///
    /// While the game sends, its blocking message covers the popup: the form is replaced by that
    /// message, which also takes Confirm away until the answer is in. A failure raises a system popup
    /// with Try Again and Cancel, which <see cref="MessageDialogScreen"/> reads; success closes the
    /// popup without a word from the game.
    ///
    /// ESCAPE is the game's: <c>ReportPlayerPopup.Show</c> registers <c>UI.Cancel</c>, which is Escape
    /// on the keyboard (multiplayer-plan.md, A0), on its <c>Close</c>.
    /// </summary>
    public sealed class ReportPlayerScreen : LiveScreen<IReportPlayerAdapter>
    {
        private const string Stop = "report-player";

        private static readonly ScreenSource<ReportPlayerPopup> Source =
            ScreenSource<ReportPlayerPopup>.FromProject();

        private readonly GameTextEditor _editor = new GameTextEditor();

        protected override object ResolveMenu()
        {
            return Source.Current;
        }

        protected override IReportPlayerAdapter Adapt(object menu)
        {
            return new ReportPlayerAdapter((ReportPlayerPopup)menu);
        }

        /// <summary>One popup for the whole process, so the adapter is built again for each opening and
        /// each language.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        public override string Key
        {
            get { return "report-player"; }
        }

        /// <summary>Layer 48: over the player actions menu and everything that opens it, under the
        /// system popup the game raises when sending fails.</summary>
        public override int Layer
        {
            get { return 48; }
        }

        public override string ScreenName
        {
            get
            {
                string header = Live != null ? Live.Header : null;
                return string.IsNullOrWhiteSpace(header) ? null : header;
            }
        }

        public override GameTextEditor Editor
        {
            get { return _editor; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (IsActive())
            {
                BuildInto(builder, Live);
            }
        }

        /// <summary>The build proper, over any adapter: the production path passes <c>Live</c>, a test
        /// passes a stub.</summary>
        public void BuildInto(GraphBuilder builder, IReportPlayerAdapter live)
        {
            builder.BeginStop(Stop);

            if (live.WaitingLines.Count > 0)
            {
                builder.AddItem(new SyntheticNode(
                    ControlId.For(Marker("report-player:waiting"), "report-player:waiting"),
                    GraphNodes.Paragraphs(() => live.WaitingLines)));
                return;
            }

            ControlId player = ControlId.For(Marker("report-player:player"), "report-player:player");
            builder.AddItem(new SyntheticNode(player, GraphNodes.Text(() => live.PlayerText)));
            builder.SetStart(player);

            MenuRowDropdown reason = live.Reason;
            if (reason.IsVisible())
            {
                NodeVtable combo = GraphNodes.ComboBox(
                    reason.GetLabel,
                    () => CurrentReason(reason),
                    () => DropListScreen.Open(reason, reason.GetLabel(), index => reason.SetValue(index)),
                    reason.IsEnabled);
                combo.OnFocusVisual = reason.Focus;
                Place(builder, "report-player:reason", combo, live.ReasonSubject);
            }

            BugReportField description = live.Description;
            if (description.Visible)
            {
                NodeVtable field = GraphNodes.EditField(
                    () => description.Label,
                    // Nothing while the game holds the keyboard: the echo is already speaking the keys.
                    () => _editor.Editing ? null : description.Value(),
                    () => _editor.Request(description.Field),
                    () => description.Enabled);
                Component subject = description.Field != null ? description.Field.MonoTransform : null;
                if (subject != null)
                {
                    field.OnFocusVisual = () => NativeSelectionUtility.Select(subject);
                }

                Place(builder, "report-player:description", field, subject);
            }

            BugReportButton confirm = live.Confirm;
            BugReportButton cancel = live.Cancel;
            List<BugReportButton> buttons = new List<BugReportButton>(2) { confirm, cancel };
            DrawnOrder.SortByLeft(buttons, button => button.Subject);
            foreach (BugReportButton button in buttons)
            {
                if (!button.Visible)
                {
                    continue;
                }

                BugReportButton it = button;
                NodeVtable vtable = GraphNodes.Button(() => it.Label, () => it.Click(), it.Enabled);
                if (ReferenceEquals(it, confirm))
                {
                    vtable.OnFocusVisual = ClearNativeSelection;
                    Place(builder, "report-player:confirm", vtable, it.Subject);
                }
                else
                {
                    vtable.OnFocusVisual = () => NativeSelectionUtility.Select(it.Subject);
                    Place(builder, "report-player:cancel", vtable, it.Subject);
                }
            }
        }

        private static string CurrentReason(MenuRowDropdown reason)
        {
            IReadOnlyList<string> options = reason.GetOptions();
            int value = reason.GetValue();
            return value >= 0 && value < options.Count ? options[value] : ModText.Get(ModStrings.Screens.None);
        }

        private static void ClearNativeSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void Place(GraphBuilder builder, string key, NodeVtable vtable, Component subject)
        {
            builder.AddItem(subject != null
                ? (NodeDeclaration)new DrawnNode(ControlId.For(subject, key), vtable, subject)
                : new SyntheticNode(ControlId.For(Marker(key), key), vtable));
        }
    }
}
