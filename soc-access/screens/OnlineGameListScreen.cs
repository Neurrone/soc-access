using System;
using System.Collections.Generic;
using System.Text;
using SongsOfConquest.Client.Adventure.Menu;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;

namespace SongsOfConquestAccess.Screens
{
    /// <summary>
    /// The online game list, made navigable as a graph. Three stops: the region the list is fetched
    /// for, the list itself, and the commands under it.
    ///
    /// Measured 2026-09-06 at 1280x800 through `/gui/unity`: the window at [196,104,889,593]; the
    /// Region dropdown at [803,125,238,27] above everything; the drawn heading band `TitleBar` at
    /// [237,157,795,26] with a status icon (x 237, no caption of its own), "Game name" (x 309) and
    /// "Players" (x 837); the games as `GameListEntry(Clone)` rows 36 px tall at x 237, each drawing
    /// a status icon (x 256), the game's name (x 312) and its player count (x 839); and the commands
    /// along the bottom at y 632 - Host Game (x 233), Load and Host Game (416), Join With Game Code
    /// (689) and Join Game (873). Back ("Main Menu", x 21) and Options (x 1233) are the main menu's
    /// header band.
    ///
    /// The list is a <see cref="GraphSheet"/> of one region with Game name as the primary column. The
    /// heading band is drawn and so is declared as a row above the first game - as read-only text,
    /// because these headings are images the game wires no click to: this table does not sort.
    ///
    /// Two lines appear only while the game draws them. The STATUS ("Looking for games", "Connecting")
    /// is an overlay the game puts over the whole list area, so it reads at the top of the list's own
    /// stop and an empty list is then the band and that one line. The SELECTED GAME line names what
    /// Join Game would take, and reads at the head of the commands.
    ///
    /// Escape: `GameListMenu.ReregisterDefaultInput` registers a gamepad button and nothing else
    /// (decompiled, line 251), so the key would do nothing here; the screen claims it and presses the
    /// drawn Main Menu button, as the widget screen did.
    /// </summary>
    public sealed class OnlineGameListScreen : LiveScreen<OnlineGameListAdapter>
    {
        private const string RegionStop = "online-game-region";
        private const string TableStop = "online-game-table";
        private const string ButtonsStop = "online-game-buttons";
        private const string SheetKey = "online-game:";

        // Subjects of their own for the two lines the game draws no widget the mod can key on, kept
        // across rebuilds so the reconciler seats the cursor on the same line.
        private readonly object _statusMarker = new object();
        private readonly object _selectedMarker = new object();
        private readonly object[] _bandMarkers = { new object(), new object(), new object() };

        // Mod-owned: what the last build of the list declared, handed back while the keys it was
        // recorded under still answer the same. Keyed on what the game owns, so a new page answers
        // with new identities and the block is minted again; there is no reset hook and none is
        // needed.
        private readonly SheetSnapshot _table = new SheetSnapshot();

        /// <summary>The one game list menu of the online game list scene, shared with the host-game
        /// popup drawn over it (<see cref="MenuSceneSources"/>).</summary>
        protected override object ResolveMenu()
        {
            return MenuSceneSources.GameList.Current;
        }

        protected override OnlineGameListAdapter Adapt(object menu)
        {
            return new OnlineGameListAdapter((GameListMenu)menu);
        }

        /// <summary>One adapter per opening and per language (adapter-lifetime-plan.md, Phase 5): the page
        /// is a scene of its own, loaded for each visit. No subject token: the games are read from the
        /// game every frame.</summary>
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
            get { return "online-game-list"; }
        }

        /// <summary>Layer 1: a main-menu page, over the main menu.</summary>
        public override int Layer
        {
            get { return 1; }
        }

        /// <summary>The page's own drawn title ("Game List").</summary>
        public override string ScreenName
        {
            get { return Live != null ? Live.Title : null; }
        }

        public override object InitialFocusStop
        {
            get { return TableStop; }
        }

        public override IMenuButtonAdapter BackButton
        {
            get { return Live != null ? Live.BackButton : null; }
        }

        public override void Build(GraphBuilder builder)
        {
            if (!IsActive())
            {
                return;
            }

            builder.BeginStop(RegionStop);
            BuildRegion(builder);

            builder.BeginStop(TableStop);
            BuildTable(builder);

            builder.BeginStop(ButtonsStop);
            BuildButtons(builder);
        }

        private void BuildRegion(GraphBuilder builder)
        {
            OnlineGameListAdapter.RegionDropList region = Live.Region;
            Component subject = region != null ? region.Subject : null;
            if (subject == null || !region.IsVisible())
            {
                return;
            }

            OnlineGameListAdapter.RegionDropList it = region;
            Func<string> label = () => Live.RegionLabel;
            NodeVtable vtable = GraphNodes.ComboBox(
                label,
                () => CurrentOption(it),
                () => DropListScreen.Open(it, label(), index => it.SetValue(index)),
                it.IsEnabled);
            vtable.OnFocusVisual = it.Focus;
            builder.AddItem(new DrawnNode(ControlId.For(subject, "online-game:region"), vtable, subject));
        }

        private static string CurrentOption(OnlineGameListAdapter.RegionDropList region)
        {
            IReadOnlyList<string> options = region.GetOptions();
            int value = region.GetValue();
            return options != null && value >= 0 && value < options.Count ? options[value] : string.Empty;
        }

        private void BuildTable(GraphBuilder builder)
        {
            if (Live.IsStatusVisible)
            {
                builder.AddItem(new SyntheticNode(
                    ControlId.For(_statusMarker, "online-game:status"),
                    GraphNodes.Text(() => Live.StatusText)));
            }

            string[] captions =
            {
                // Neither column is captioned by the game - the list draws no headings at all and
                // neither key appears in the decompiled source - so the mod names them.
                ModText.Get(ModStrings.UI.ColumnGameName),
                ModText.Get(ModStrings.UI.Status),
                ModText.Get(ModStrings.UI.ColumnPlayers)
            };
            BuildHeadingBand(builder, captions);

            IReadOnlyList<OnlineGameListAdapter.GameRow> rows = Live.GetRows();
            GraphSheet sheet = new GraphSheet(builder, SheetKey);
            // The adapter hands back the same row list while the game is drawing the same entries in
            // the same order. That alone would not notice an entry the list REBOUND to another game
            // in place, which renames the row, so the ids - which carry the game's own id - are read
            // every frame beside it. The captions are the mod's words, so a language change is a new
            // key, and the title is the page's.
            object[] keys = { rows, Live.Title, SheetSnapshot.Words(captions), Ids(rows) };
            if (!_table.TryReplay(sheet, keys))
            {
                _table.Record(sheet, keys);
                sheet.Region(Live.Title, captions);
                for (int i = 0; i < rows.Count; i++)
                {
                    OnlineGameListAdapter.GameRow row = rows[i];
                    if (row == null || row.Entry == null)
                    {
                        continue;
                    }

                    sheet.RowAt(Primary(row), row.Id, Cells(row, captions), row.Entry);
                }

                sheet.Finish();
                _table.Keep();
            }
            else
            {
                sheet.Finish();
            }

            if (sheet.FirstRow != null)
            {
                builder.LandStopOn(sheet.FirstRow);
            }
        }

        /// <summary>Which game each row stands for, as one key: an entry the list rebound to another
        /// game keeps its object and its place, and only its id says so.</summary>
        private static string Ids(IReadOnlyList<OnlineGameListAdapter.GameRow> rows)
        {
            StringBuilder ids = new StringBuilder();
            for (int i = 0; i < rows.Count; i++)
            {
                OnlineGameListAdapter.GameRow row = rows[i];
                if (row == null || row.Entry == null)
                {
                    continue;
                }

                ids.Append(row.Id).Append('\u0001');
            }

            return ids.ToString();
        }

        /// <summary>
        /// The heading band the game draws over the list, as a row above the first game so that Up out
        /// of a row reaches its own column's heading. Read-only: the headings are images
        /// (`TitleStatus`, `TitleEntryGameName`, `TitleEntryPlayers`) with no click on them, this list
        /// having no sorting at all. The status column's heading draws an icon and no words, so it
        /// takes the mod's own word for it, as the widget table did.
        /// </summary>
        private void BuildHeadingBand(GraphBuilder builder, IReadOnlyList<string> captions)
        {
            // One row object shared by the whole band, so Ctrl+Alt+Left/Right walk the headings as
            // they walk a game's cells. It is left unnumbered (index and count 0) because the band is
            // one row of its own and "1 of 1" is nothing to say; the vertical corner keys stop at the
            // first game, the band's region not being the table's.
            TableRow band = new TableRow { Key = SheetKey + "band" };
            builder.StartRow(positions: false);
            for (int column = 0; column < captions.Count; column++)
            {
                string caption = captions[column];
                NodeVtable vtable = GraphNodes.Text(() => caption);
                vtable.Column = column;
                vtable.Row = band;
                // A heading is not a cell of the row below it, so the sheet's one-result-per-row
                // filter would otherwise drop every heading past the first from type-ahead.
                vtable.SearchesAsItself = true;
                builder.AddItem(new SyntheticNode(
                    ControlId.For(_bandMarkers[column], "online-game:heading/" + column),
                    vtable));
            }

            builder.EndRow();
        }

        /// <summary>The game's own cell: its name and the game's own click, which is what selects it
        /// for Join Game and fills the selected-game line.</summary>
        private static NodeVtable Primary(OnlineGameListAdapter.GameRow row)
        {
            OnlineGameListAdapter.GameRow it = row;
            return new NodeVtable
            {
                ControlType = ControlTypes.Text,
                Announcements = new List<NodeAnnouncement> { GraphNodes.LabelPart(() => CellText.Plain(it.Name)) },
                OnActivate = () => it.Activate(),
                OnFocusVisual = it.FocusNative,
            };
        }

        private static List<GraphSheet.SheetCell> Cells(
            OnlineGameListAdapter.GameRow row,
            IReadOnlyList<string> captions)
        {
            OnlineGameListAdapter.GameRow it = row;
            return new List<GraphSheet.SheetCell>
            {
                new GraphSheet.SheetCell(1, 0, Cell(captions, 1, row, () => StatusText(it), it.GetCellTooltip("status"))),
                new GraphSheet.SheetCell(2, 0, Cell(captions, 2, row, () => it.Players, null)),
            };
        }

        /// <summary>What a row's status column says: what the game says about the game - the join
        /// command's words, or the reason its tooltip gives - and, for a game that cannot be joined
        /// and gives no reason, the mod's own word for that.</summary>
        private static string StatusText(OnlineGameListAdapter.GameRow row)
        {
            string status = row.Status;
            if (!string.IsNullOrWhiteSpace(status))
            {
                return status;
            }

            return row.CanJoin ? string.Empty : ModText.Get(ModStrings.UI.StatusUnavailable);
        }

        /// <summary>One read-only cell: the drawn value alone, the column's caption being spoken as the
        /// edge crossed into it, with the caption and the value as the buffer's head. Every cell carries
        /// the row's click, as the map select table's do: Enter anywhere along a row means that row.
        /// </summary>
        private static NodeVtable Cell(
            IReadOnlyList<string> captions,
            int column,
            OnlineGameListAdapter.GameRow row,
            Func<string> value,
            Tooltip tooltip)
        {
            OnlineGameListAdapter.GameRow it = row;
            string caption = captions != null && column < captions.Count ? captions[column] : string.Empty;
            Func<string> text = () => CellText.Filled(CellText.Plain(value()));
            NodeVtable vtable = new NodeVtable
            {
                ControlType = ControlTypes.Text,
                Announcements = new List<NodeAnnouncement> { GraphNodes.ValuePart(text) },
                Sections = GraphNodes.Sections(null, tooltip),
                SearchText = () => CellText.Plain(it.Name),
                BufferHead = () => ModText.Get(ModStrings.Common.ListSeparator, caption, text()),
                OnActivate = () => it.Activate(),
            };
            GraphNodes.Aim(vtable, tooltip);
            return vtable;
        }

        private void BuildButtons(GraphBuilder builder)
        {
            if (Live.IsSelectedEntryTextVisible)
            {
                builder.AddItem(new SyntheticNode(
                    ControlId.For(_selectedMarker, "online-game:selected"),
                    GraphNodes.Text(() => Live.SelectedEntryText)));
            }

            AddButton(builder, "online-game:host", Live.HostGameButton);
            AddButton(builder, "online-game:load-and-host", Live.HostSavedGameButton);
            AddButton(builder, "online-game:join-with-code", Live.JoinWithCodeButton);
            AddButton(builder, "online-game:join", Live.JoinSelectedButton);
            AddButton(builder, "online-game:options", Live.OptionsButton);
            AddButton(builder, "online-game:back", Live.BackButton);
        }

        private void AddButton(GraphBuilder builder, string key, IMenuButtonAdapter button)
        {
            // Guarded here too, so a button the page is not drawing is never asked for a tooltip.
            if (button != null && button.Button != null && button.IsVisible())
            {
                GraphNodes.MenuButton(builder, key, button, Live.GetButtonTooltip(button));
            }
        }
    }
}
