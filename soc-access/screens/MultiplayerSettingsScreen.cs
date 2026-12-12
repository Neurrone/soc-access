using SongsOfConquest.Client.Adventure.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The host's in-game multiplayer settings, opened by the button beside End Turn
    /// (multiplayer-plan.md A2). Two stops: the rows the menu draws, read by the same form reader as
    /// the lobby's game settings (a combo box, checkboxes, and a minutes and a seconds field per time
    /// row), followed by the menu's own note that changes apply next round; and the Close button.
    ///
    /// Every change goes through the game's own control, whose handler writes the menu's copy of the
    /// map settings; the game sends that copy at the next round. ESCAPE is the game's:
    /// <c>MultiplayerSettingsMenu.Show</c> registers <c>UI.Cancel</c> on <c>Hide</c>.
    /// </summary>
    public sealed class MultiplayerSettingsScreen : LiveScreen<MultiplayerSettings>
    {
        private const string RowsStop = "mp-settings-rows";
        private const string ButtonsStop = "mp-settings-buttons";

        private readonly MenuFormNodes _rows = new MenuFormNodes("mp-settings", "mp-settings:", false);

        protected override object ResolveMenu()
        {
            return HudSources.MultiplayerSettings.Current;
        }

        protected override MultiplayerSettings Adapt(object menu)
        {
            return new MultiplayerSettings((MultiplayerSettingsMenu)menu);
        }

        /// <summary>One adapter per opening and per language: the menu object lives for the game.
        /// Not per player: only the host opens it, and a new turn closes it (<c>HandleNewTurn</c>).
        /// </summary>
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
            get { return "multiplayer-settings"; }
        }

        /// <summary>Layer 20: an in-game panel over the map.</summary>
        public override int Layer
        {
            get { return 20; }
        }

        /// <summary>The menu's drawn title, "Multiplayer settings".</summary>
        public override string ScreenName
        {
            get { return Live != null ? Live.Title : null; }
        }

        public override object InitialFocusStop
        {
            get { return RowsStop; }
        }

        public override GameTextEditor Editor
        {
            get { return _rows.Editor; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            MultiplayerSettings menu = Live;
            builder.BeginStop(RowsStop);
            _rows.BuildRows(builder, menu.Rows);
            if (!string.IsNullOrWhiteSpace(menu.AppliedNote))
            {
                builder.AddItem(new SyntheticNode(
                    ControlId.Structural("mp-settings:applied-note"),
                    GraphNodes.Text(() => menu.AppliedNote)));
            }

            builder.BeginStop(ButtonsStop);
            _rows.AddWindowButton(builder, menu.Close);
        }
    }
}
