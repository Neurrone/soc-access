using SongsOfConquest.Client.Adventure;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The hot-seat hand-over: the new-round popup that waits for a confirm before the incoming player
    /// sees the map (multiplayer-plan.md A1). Its name is what the popup draws, "Your turn" and the
    /// player's name, and its one node is the Confirm button, whose click is the popup's own
    /// <c>Hide</c>. While it is up it covers the map, so the map's per-frame speech for the incoming
    /// player waits for the confirm.
    ///
    /// ESCAPE is the game's: <c>AdventureNewRoundPopup.Show</c> registers <c>UI.Cancel</c> on
    /// <c>Hide</c> as well. The timed form of the popup has no screen; it is announced by
    /// <c>AdventureNotificationPatches</c>.
    /// </summary>
    public sealed class HandOverPopupScreen : LiveScreen<HandOverPopup>
    {
        private const string DialogStop = "hand-over";

        /// <summary>The one popup the adventure scene builds on first use and keeps for the game.</summary>
        private readonly ScreenSource<AdventureNewRoundPopup> _source =
            LazyMenus.FromScene<AdventureNewRoundPopup>(LoadedScenes.AdventureScene);

        protected override object ResolveMenu()
        {
            return _source.Current;
        }

        protected override HandOverPopup Adapt(object menu)
        {
            return new HandOverPopup((AdventureNewRoundPopup)menu);
        }

        /// <summary>One adapter per showing: the same popup object greets every player.</summary>
        protected override bool TracksPresence
        {
            get { return true; }
        }

        protected override bool TracksLanguage
        {
            get { return true; }
        }

        /// <summary>A hand-over is a new player: shown again for another one is another subject.</summary>
        protected override bool TracksPlayer
        {
            get { return true; }
        }

        public override string Key
        {
            get { return "hand-over"; }
        }

        /// <summary>Layer 30: over the map and its HUD menus.</summary>
        public override int Layer
        {
            get { return 30; }
        }

        /// <summary>What the popup draws, "Your turn, Neurrone (1)".</summary>
        public override string ScreenName
        {
            get
            {
                string name = Live != null ? ModText.JoinList(ModStrings.Common.ListSeparator, Live.Lines) : null;
                return string.IsNullOrWhiteSpace(name) ? null : name;
            }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            SongsOfConquest.Client.UI.UIButton button = Live.ConfirmButton;
            if (!MenuButtonAdapterBase.IsButtonDrawn(button))
            {
                return;
            }

            builder.BeginStop(DialogStop);
            NodeVtable vtable = GraphNodes.Button(
                () => MenuButtonTextUtility.GetDirectButtonText(button),
                () => NativeSelectionUtility.Click(button),
                () => button.Interactable);
            vtable.OnFocusVisual = () => NativeSelectionUtility.Select(button);
            builder.AddItem(new DrawnNode(ControlId.For(button, "hand-over:confirm"), vtable, button));
        }
    }
}
