using System.Collections.Generic;
using SongsOfConquest.Client.Menu.Popup;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The popup that switches the game to another Steam branch, opened from the main menu's footer.
    /// Read top to bottom as drawn: the branch dropdown, what the game says about that branch, the
    /// warning that switching closes the game, and the two buttons.
    ///
    /// The heading names the dropdown, which draws no label of its own, so the screen has no name
    /// besides. ESCAPE is the game's: <c>SwitchBetaBranchPopup.Show</c> registers
    /// <c>UI.ExitMenu</c> on its cancel.
    /// </summary>
    public sealed class SwitchVersionPopupScreen : LiveScreen<SwitchVersionPopupAdapter>
    {
        private const string DialogStop = "switch-version";

        protected override object ResolveMenu()
        {
            return MainMenuSources.SwitchVersion.Current;
        }

        protected override SwitchVersionPopupAdapter Adapt(object menu)
        {
            return new SwitchVersionPopupAdapter((SwitchBetaBranchPopup)menu);
        }

        /// <summary>One adapter per opening and per language (adapter-lifetime-plan.md, Phase 5): the
        /// popup is held by the version button in the scene every main-menu page is loaded over. No
        /// subject token: it offers the same branches every time.</summary>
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
            get { return "switch-version"; }
        }

        /// <summary>Layer 100: a dialog.</summary>
        public override int Layer
        {
            get { return 100; }
        }

        public override string ScreenName
        {
            get { return null; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(DialogStop);
            SwitchVersionPopupAdapter.BranchDropdown branches = Live.Branches;
            if (branches.IsVisible())
            {
                NodeVtable combo = GraphNodes.ComboBox(
                    () => Live.Title,
                    () => CurrentOption(branches),
                    () => DropListScreen.Open(branches, Live.Title, index => branches.SetValue(index)),
                    branches.IsEnabled);
                combo.OnFocusVisual = branches.Focus;
                builder.AddItem(new DrawnNode(
                    ControlId.For(branches.Subject, "switch-version:" + branches.Key),
                    combo,
                    branches.Subject));
            }

            AddBody(builder, "switch-version:branch-description", Live.BranchDescriptionLines);
            AddBody(builder, "switch-version:description", Live.DescriptionLines);
            AddButton(builder, "switch-version:cancel", Live.CancelButton);
            AddButton(builder, "switch-version:confirm", Live.ConfirmButton);
        }

        private static void AddBody(GraphBuilder builder, string key, IList<string> lines)
        {
            if (lines.Count > 0)
            {
                builder.AddItem(new SyntheticNode(ControlId.Structural(key), GraphNodes.Paragraphs(() => lines)));
            }
        }

        private static void AddButton(GraphBuilder builder, string key, UIButton button)
        {
            if (!MenuButtonAdapterBase.IsButtonDrawn(button))
            {
                return;
            }

            NodeVtable vtable = GraphNodes.Button(
                () => MenuButtonTextUtility.GetDirectButtonText(button),
                () => NativeSelectionUtility.Click(button),
                () => button.Interactable);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(button);
            builder.AddItem(new DrawnNode(ControlId.For(button, key), vtable, button));
        }

        private static string CurrentOption(SwitchVersionPopupAdapter.BranchDropdown branches)
        {
            IReadOnlyList<string> options = branches.GetOptions();
            int value = branches.GetValue();
            return value >= 0 && value < options.Count ? options[value] : string.Empty;
        }
    }
}
