using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Buffers;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.UI.Graph;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// Drives the key graph from the player's keys and says what happened. The engine in
    /// <see cref="KeyGraph"/> only moves a cursor and reports the outcome; every spoken word of a
    /// graph screen originates here.
    ///
    /// The design rule that makes it predictable: <b>one place announces a focus change, whatever
    /// caused it</b>. <see cref="EnsureFocus"/> runs once a frame, compares where focus is against
    /// what was last spoken, and reads the difference. An arrow key, a screen choosing its landing
    /// spot, a rebuild that had to recover onto a surviving control - all of them arrive at the same
    /// comparison, so nothing is announced twice and nothing is silently skipped. Handlers that want
    /// to speak immediately (so a held arrow reads the item you land on rather than queueing behind
    /// the previous one) do so and then write the differ's memory themselves.
    ///
    /// The same comparison feeds the UI review buffer and the game's native tooltip window: whatever
    /// the focus readout says, the buffer is refilled with the long form of it, and the tooltip the
    /// focused node points at is drawn. Both only when something actually changed - the screen
    /// rebuilds every frame, and a review cursor that reset on every rebuild would be unusable.
    ///
    /// One <see cref="GraphState"/> is kept per live screen, so returning to a page returns to where
    /// you were on it. Imitated from Endless Space 2 Access's navigator, trimmed to what this game's
    /// ported screens need so far.
    /// </summary>
    public sealed partial class GraphNavigator
    {
        // The cursor kept for each screen: dropped when the screen closes or its slot names another
        // subject (ForgetState), which for a screen describing the player's own things includes the
        // player. A screen that keeps one per player keeps it in the player's store instead
        // (PlayerGraphStates), so these are never another player's.
        [Scoped(ContextPart.Subject)]
        private readonly Dictionary<GraphScreen, GraphState> _states = new Dictionary<GraphScreen, GraphState>();

        [ModOwned("the screen the navigator is attached to")]
        private GraphScreen _screen;

        // The attached screen's kept state, from one of the two above; compared with the player's own
        // every frame for a screen that keeps one per player (StateFollowedThePlayer).
        [Scoped(ContextPart.Subject)]
        private GraphState _state;
        [ModOwned("the graph being navigated, built every frame")]
        private KeyGraph _graph;

        // Whether the attached screen has had an Update of its own yet (HasTicked).
        [ModOwned("a frame baseline")]
        private bool _ticked;

        // What the differ last read out, by identity and by node (the node carries the parent chain
        // the next readout is diffed against).
        [ModOwned("a said-text baseline")]
        private ControlId _lastSpokenKey;
        [ModOwned("a said-text baseline")]
        private GraphNode _lastSpokenNode;

        // An arrival held back for the screen (GraphScreen.ArrivalHoldFrames): the readout it would
        // have said when the hold began, and the frame the hold gives up at. Reset by Attach.
        [ModOwned("a said-text baseline")]
        private string _holdText;
        [ModOwned("a frame baseline")]
        private int _holdUntil;

        // A return to the screen whose name and arrival wait a few frames (GraphScreen.ArrivalSettleFrames):
        // the frame they are said at, 0 when none waits; past it they still wait while the screen says
        // so (GraphScreen.ArrivalWaits). Reset by Attach, which drops the name with it.
        [ModOwned("a frame baseline")]
        private int _settleUntil;


        // A requested landing, applied on the next EnsureFocus - and kept across the frames a branch
        // takes to open where the control asked for is inside a collapsed one (see FocusRequest).
        [ModOwned("a cursor intent")]
        private FocusRequest _pendingFocus;

        // Whether the landing asked for is to be READ even where the cursor is already on it, and
        // what is said in front of it. Cleared with the request that carries them.
        [ModOwned("a cursor intent")]
        private bool _pendingArrival;
        [ModOwned("a cursor intent")]
        private string _pendingArrivalLabel;

        // The live-part watch: the focus it is baselined against, and the last resolved text of each
        // effective announcement part (index-parallel, with nulls where a part is not live).
        [ModOwned("a said-text baseline: the live watch")]
        private ControlId _liveKey;
        [ModOwned("a said-text baseline: the live watch")]
        private readonly List<string> _liveValues = new List<string>();

        // The node the player last activated, until the cursor moves: its availability flipping
        // afterwards is the consequence of the press and is not read by the watch.
        [ModOwned("the node the person last pressed, until the cursor moves")]
        private ControlId _actedKey;

        // What the player is holding, if anything. Owned here because the carry keys are dispatched
        // here and because a carry is scoped to the page it started on, which is what this class
        // already tracks. One per navigator, so a hot reload takes it with the rest of the mod.
        // Kept for one turn of one player: it is released when the context it was picked up in
        // (_carryContext) names another game, team or turn (CarryFollowedTheTurn).
        [Scoped(ContextPart.Turn)]
        private readonly CarryState _carry = new CarryState();

        // The context the carry was picked up in, compared with the context every frame: a turn end,
        // forced or not, and a hot-seat hand-over both end the turn the cargo belonged to, and the
        // next player's troop bar must not take a drop of it (adapter-lifetime-plan.md, Phase 7).
        // While nothing is carried it follows the context, so a pick-up is made in this frame's.
        [Scoped(ContextPart.Turn)]
        private GameContext _carryContext;

        // What the UI review buffer currently holds: the buffer itself (the player's own while a game
        // is readable), the control it was filled from, the readout it was filled at, and the lines.
        [ModOwned("the UI review buffer, filled from the focused control")]
        private ReviewBuffer _bufferTarget;
        [ModOwned("the UI review buffer, filled from the focused control")]
        private ControlId _bufferKey;
        [ModOwned("the UI review buffer, filled from the focused control")]
        private string _bufferReadout;
        [ModOwned("the UI review buffer, filled from the focused control")]
        private List<string> _bufferLines;

        // Which control the game is currently being made to look focused on (its tooltip drawn), and
        // the node whose blur hook undoes it. Kept by id: the graph is rebuilt every frame.
        [ModOwned("where the game's highlight was put")]
        private ControlId _visualKey;
        [ModOwned("where the game's highlight was put")]
        private GraphNode _visualNode;
        [ModOwned("where the game's highlight was put")]
        private object _visualAim;

        /// <summary>
        /// Install the engine's static injection points: the localized wording the announcer and the
        /// sheet compose with. Once per mod load; <see cref="ResetWiring"/> drops them on Stop, because
        /// they are delegates over this assembly.
        /// </summary>
        public static void InstallWiring()
        {
            GraphAnnouncer.PositionText = (index, count) => ModText.Get(ModStrings.Common.CountOf, index, count);
            GraphAnnouncer.ExpandedStateText = expanded =>
                ModText.Get(expanded ? ModStrings.UI.StatusExpanded : ModStrings.UI.StatusCollapsed);
            GraphSheet.BlankText = () => ModText.Get(ModStrings.UI.Blank);
            // "table", the word ES2 uses, not the widget tree's "grid": a sheet is a table of rows and
            // columns, and a grid is the map.
            GraphSheet.TableRoleText = () => ModText.Get(ModStrings.UI.RoleTable);
            GraphSheet.TextCellType = ControlTypes.Text;

            // How a USAGE HINT spells the gesture it names. The engine is game-free and cannot see
            // the action table, so the renderer is injected here and reads the LIVE bindings: a
            // re-bound gesture re-words every hint that names it, with nothing to keep in step.
            NodeHints.Chord = ChordNames.Of;

            // Whether a hint, a role word or a position is SAID. One stable delegate for the whole
            // mod load: the announcer's per-node memo has the filter reference in its key, so
            // re-assigning this when a setting changes would throw away every memo instead of
            // changing one answer.
            GraphAnnouncer.PartFilter = ReadoutFilter.Speaks;

            // The carry's three gestures, named to the engine so its pick-up announcement and its
            // two derived hints spell whatever chords those actions are bound to now.
            CarryState.PickUpAction = AccessibilityActions.UiCarry.Key;
            CarryState.DropAction = AccessibilityActions.UiLeftClick.Key;
            CarryState.CancelAction = AccessibilityActions.UiBack.Key;

            // One render per frame: a key press asks for one where it acts and the screen tick asks
            // for another as it seats the cursor, and nothing the game owns has moved between them.
            KeyGraph.FrameCounter = () => UnityEngine.Time.frameCount;
        }

        public static void ResetWiring()
        {
            GraphAnnouncer.Reset();
            GraphSheet.Reset();
            NodeHints.Reset();
            KeyGraph.Reset();
            CarrySounds.Reset();
        }

        public GraphNavigator()
        {
            _typeAhead.OnLand = LandOnSearchResult;
            _typeAhead.OnNoMatch = SayNoMatch;
            // The announcer derives the "draggable" and "drop target" words, and the buffer the two
            // drag hints, from THIS carry: one live drag per navigator, dropped again by
            // GraphAnnouncer.Reset in ResetWiring.
            GraphAnnouncer.Carry = _carry;
            // And the game's own drag noises, so the keyboard's carry sounds like the mouse's drag.
            // Which cargo has a sound at all is a screen's answer (ui/CarrySounds.cs), never this
            // file's: nothing is wired to a sound here.
            _carry.Started = CarrySounds.Started;
            _carry.Ended = CarrySounds.Ended;
        }

        /// <summary>What the player is carrying - see <see cref="CarryState"/>. Never null; an empty
        /// carry is the normal state.</summary>
        public CarryState Carry
        {
            get { return _carry; }
        }

        public GraphScreen Screen
        {
            get { return _screen; }
        }

        public GraphNode CurrentNode
        {
            get { return _graph == null ? null : _graph.CurrentNode; }
        }

        /// <summary>Where the cursor is, without needing the render it points into.</summary>
        public ControlId FocusedKey
        {
            get { return _state == null ? null : _state.CurKey; }
        }

        /// <summary>
        /// The index the focused node's structural key carries after <paramref name="prefix"/>, or -1
        /// when the cursor is anywhere else.
        ///
        /// A screen that acts on "the row the player is on" reads it off the key rather than off a
        /// remembered index, because the cursor moves for reasons the screen never hears about: a
        /// type-ahead landing, a rebuild that renumbered nothing, a jump from another feature. It is
        /// also the guard that keeps a graph dump or a search pass from choosing something nobody
        /// asked for (the tutorial pager turns the game's page from the row's label resolver, and only
        /// when that row is the focused one).
        ///
        /// The remainder is trimmed at the first <c>/</c>, so a cursor on something NESTED under the
        /// row - the row's own button, one of its entries - still answers the row's index.
        /// </summary>
        public int FocusedIndex(string prefix)
        {
            return IndexAfter(FocusedKey, prefix);
        }

        /// <summary>
        /// The index a Tab-stop REMEMBERS under <paramref name="prefix"/>, or -1 where no stop's
        /// remembered position is one of those rows - where the cursor would return to in a band it is
        /// not standing in right now.
        ///
        /// A screen that wires a jump INTO somebody else's rows (Left and Right between the two armies
        /// of a troop exchange) reads the landing here rather than keeping a row number of its own: the
        /// engine already remembers where the player was in every stop, and a field of the screen's
        /// would be a second answer to go stale.
        /// </summary>
        public int RememberedIndex(string prefix)
        {
            if (_state == null || string.IsNullOrEmpty(prefix))
            {
                return -1;
            }

            foreach (KeyValuePair<object, ControlId> memory in _state.StopMemory)
            {
                int index = IndexAfter(memory.Value, prefix);
                if (index >= 0)
                {
                    return index;
                }
            }

            return -1;
        }

        private static int IndexAfter(ControlId key, string prefix)
        {
            string structural = key == null ? null : key.StructuralKey as string;
            if (structural == null || string.IsNullOrEmpty(prefix) || !structural.StartsWith(prefix, StringComparison.Ordinal))
            {
                return -1;
            }

            string rest = structural.Substring(prefix.Length);
            int slash = rest.IndexOf('/');
            if (slash >= 0)
            {
                rest = rest.Substring(0, slash);
            }

            int index;
            return int.TryParse(rest, out index) ? index : -1;
        }

        /// <summary>The tooltip the focused node points at, or null - what the tooltip actions menu
        /// opens on, read the way the widget engine's <c>CurrentWidget.GetTooltip()</c> is.</summary>
        public Tooltip FocusedTooltip
        {
            get { return Aim(CurrentNode) as Tooltip; }
        }

        /// <summary>
        /// A render of the focused screen built purely to be READ - the dev server's accessible-tree
        /// dump. Exactly the build path navigation uses, so what the dump shows is what navigation
        /// sees; and nothing else, so reading the screen cannot change it: the cursor is untouched, no
        /// focus visual runs, and the render goes away with the caller.
        /// </summary>
        public GraphRender InspectRender()
        {
            return _screen == null ? null : BuildRender(_screen, _state);
        }

        /// <summary>The same for a screen nobody is on: built over a THROWAWAY state, so a screen the
        /// player has never opened can be read and neither its cursor nor the focused screen's is
        /// touched (<c>/gui/graph?screen=KEY</c>).</summary>
        public GraphRender InspectRender(GraphScreen screen)
        {
            if (screen == null)
            {
                return null;
            }

            return ReferenceEquals(screen, _screen)
                ? BuildRender(_screen, _state)
                : BuildRender(screen, new GraphState());
        }

        /// <summary>Point the navigator at a screen (null when none is focused). The screen's cursor
        /// is restored if it has one, and the differ starts fresh so the arrival reads in full.</summary>
        public void Attach(GraphScreen screen)
        {
            if (ReferenceEquals(screen, _screen))
            {
                return;
            }

            _screen = screen;
            _ticked = false;
            _settleUntil = 0;
            CarryFollowedThePage();
            ClearSearch();
            _lastSpokenKey = null;
            _lastSpokenNode = null;
            _holdText = null;
            _actedKey = null;
            _liveKey = null;
            _liveValues.Clear();
            _bufferKey = null;
            _bufferReadout = null;
            _bufferLines = null;
            ClearVisual();

            if (screen == null)
            {
                _state = null;
                _graph = null;
                return;
            }

            Dictionary<GraphScreen, GraphState> states = StatesFor(screen) ?? _states;
            if (!states.TryGetValue(screen, out _state))
            {
                _state = new GraphState();
                states.Add(screen, _state);
            }

            GraphScreen built = screen;
            GraphState state = _state;
            _graph = new KeyGraph(() => BuildRender(built, state), state);
        }

        /// <summary>Whether a cursor is being kept for this screen - what the manager's
        /// <c>KeepStateOnPop</c> decides, read back.</summary>
        public bool HasState(GraphScreen screen)
        {
            return screen != null && (StatesFor(screen) ?? _states).ContainsKey(screen);
        }

        /// <summary>Where the cursor kept for this screen stands, whether or not the navigator is on
        /// it; null when nothing is kept.</summary>
        public ControlId KeptFocus(GraphScreen screen)
        {
            GraphState state;
            return screen != null && (StatesFor(screen) ?? _states).TryGetValue(screen, out state) ? state.CurKey : null;
        }

        /// <summary>Forget a closed screen's cursor, so re-opening it starts at the top - and with it
        /// any landing that screen was still waiting to make.</summary>
        public void ScreenClosed(GraphScreen screen)
        {
            if (screen == null)
            {
                return;
            }

            _states.Remove(screen);
            StatesFor(screen)?.Remove(screen);
            if (_pendingFocus != null && ReferenceEquals(_pendingFocus.Owner, screen))
            {
                _pendingFocus = null;
            }

            CarryFollowedThePage();

            if (ReferenceEquals(screen, _screen))
            {
                Attach(null);
            }
        }

        /// <summary>
        /// The screen is now describing something else (a new subject, opening or menu object;
        /// <c>adapter-lifetime-plan.md</c>, Phase 4): drop everything kept for it, so it starts as a
        /// fresh opening does - the cursor, the position remembered in every Tab-stop, the expanded
        /// groups and any landing it was still waiting to make. A screen the navigator is not on loses
        /// its kept state as a closed one does. The focused screen keeps the navigator and has its state
        /// emptied IN PLACE, because the subject can be seen to change from inside a build the graph is
        /// running; the next <see cref="EnsureFocus"/> seats the cursor on the screen's landing and
        /// reads it.
        /// </summary>
        public void ForgetState(GraphScreen screen)
        {
            if (screen == null)
            {
                return;
            }

            if (!ReferenceEquals(screen, _screen))
            {
                ScreenClosed(screen);
                return;
            }

            if (_pendingFocus != null && ReferenceEquals(_pendingFocus.Owner, screen))
            {
                _pendingFocus = null;
                _pendingArrival = false;
                _pendingArrivalLabel = null;
            }

            if (_state != null)
            {
                _state.NextSuggestedMove = null;
                _state.StopMemory.Clear();
                _state.Expanded.Clear();
            }

            if (_graph != null)
            {
                _graph.Invalidate();
            }

            Blur();
        }

        /// <summary>
        /// Read the focused control out again on the next <see cref="EnsureFocus"/>, exactly as a
        /// landing on it does - tooltip mode, sections and usage hints included.
        ///
        /// It exists for a control whose CONTENT the player moved within rather than moved off: a
        /// tile grid's cursor (<see cref="CombatHexGrid"/>, <see cref="AdventureMapGrid"/>,
        /// <see cref="TroopPlacementHexGrid"/>) walks a whole board inside ONE node, so the node's
        /// identity never changes, the differ below has nothing to compare, and nothing is
        /// announced. The grids used to say the tile themselves, which went round the single
        /// announcement site and with it the node's tooltip and hints: a step onto an enemy read
        /// less than pressing Escape back onto the very same tile did. Handing the readout back
        /// here is the only way the whole of it reaches the player from the one place that
        /// composes it.
        ///
        /// The node last spoken is KEPT, so the readout is diffed against the same chain as
        /// before and reads as a landing within the same stop reads: the leaf alone, with no stop
        /// context in front of it. The buffer and the live watch lose their baselines with the
        /// readout, so both are taken again from what is about to be said.
        /// </summary>
        public void ReannounceFocused()
        {
            // "Re-read it now" is asked by a caller that has just changed something by its own
            // route, which no graph operation invalidated: the next build is always a fresh one.
            if (_graph != null) _graph.Invalidate();
            _lastSpokenKey = null;
            _bufferKey = null;
            _bufferReadout = null;
            _bufferLines = null;
            _liveKey = null;
            _liveValues.Clear();
        }

        /// <summary>
        /// The screen just focused says its name with its arrival, <paramref name="frames"/> frames
        /// from now, instead of at once (<see cref="GraphScreen.ArrivalSettleFrames"/>): the page the
        /// player closed may have started something the game finishes a frame later, which can make
        /// the arrival no one's (<see cref="GraphScreen.ArrivesSilently"/>), and then neither is said.
        /// Another screen or another player's state attached meanwhile drops the name.
        /// </summary>
        public void SettleArrival(int frames)
        {
            _settleUntil = UnityEngine.Time.frameCount + frames;
        }

        /// <summary>Give up the cursor entirely; the next EnsureFocus seats it again.</summary>
        public void Blur()
        {
            if (_state != null)
            {
                _state.CurKey = null;
            }

            ClearSearch();
            _lastSpokenKey = null;
            _lastSpokenNode = null;
            _actedKey = null;
            _liveKey = null;
            _liveValues.Clear();
            _bufferKey = null;
            _bufferReadout = null;
            _bufferLines = null;
            ClearVisual();
        }

        /// <summary>
        /// Ask for focus to land on a control (a screen choosing where to put the player). Applied on
        /// the next tick. The control does not have to be in the render: a landing aimed inside a
        /// COLLAPSED branch opens that branch on the way, one level per build (<see cref="FocusRequest"/>).
        /// </summary>
        public void FocusNode(ControlId id, bool announce = true)
        {
            // The caller may have moved the game itself before asking for the cursor to be taken
            // somewhere, so the build that seats it is never a reused one.
            if (_graph != null) _graph.Invalidate();
            _pendingFocus = id == null ? null : new FocusRequest(id, announce, _screen);
            _pendingArrival = false;
            _pendingArrivalLabel = null;
        }

        /// <summary>
        /// The same, READ as an arrival even where the cursor was already standing on that control -
        /// for a screen that redrew its content and moved the thing the cursor is about. The control
        /// is the same control and so is its id, so nothing about the cursor changed and the ordinary
        /// rule would say nothing at all; what changed is what the control now means, which is news.
        ///
        /// <paramref name="label"/> is said in front of the landing, exactly as the label on the
        /// arrow that would have walked there is said: the row's name, for a cell in a table's
        /// metadata column, which is what the player would have heard had they moved onto it
        /// themselves.
        /// </summary>
        public void FocusArrival(ControlId id, string label)
        {
            FocusNode(id);
            _pendingArrival = id != null;
            _pendingArrivalLabel = label;
        }

        private FocusRequest OwnPendingFocus
        {
            get
            {
                return _pendingFocus != null && ReferenceEquals(_pendingFocus.Owner, _screen)
                    ? _pendingFocus
                    : null;
            }
        }

        /// <summary>
        /// Whether the focused graph screen takes this action - asked by the input router BEFORE the
        /// press, for the same reason every claim is: the game reads the same keys, and a key the mod
        /// does not claim is the game's. The navigation set is always ours on a graph screen; the
        /// value, drag and back keys only where the focused node or screen answers them; the letters
        /// only while type-ahead is armed.
        /// </summary>
        public bool Claims(string actionKey)
        {
            if (_screen == null || _graph == null)
            {
                return false;
            }

            if (_typeAhead.IsActive && (actionKey == AccessibilityActions.UiBack.Key
                || actionKey == AccessibilityActions.UiClearSearch.Key))
            {
                return true;
            }

            // A mode of the screen that is driving takes its keys before the tree does
            // (<see cref="GraphScreen.ModeClaims"/>); the search above is innermost still.
            if (_screen.ModeClaims(actionKey))
            {
                return true;
            }

            switch (actionKey)
            {
                case "ui_up":
                case "ui_down":
                case "ui_left":
                case "ui_right":
                case "ui_next":
                case "ui_prev":
                case "ui_home":
                case "ui_end":
                case "ui_left_click":
                    return true;
                case "ui_region_prev":
                case "ui_region_next":
                    return InRegion();
                case "ui_first_column":
                case "ui_last_column":
                case "ui_first_row":
                case "ui_last_row":
                    return InTable();
                case "ui_coarse_increase":
                case "ui_coarse_decrease":
                    return HasAdjust();
                case "ui_right_click":
                    return HasContextual();
                case "ui_carry":
                    return CarryActions.Claims(FocusedVtable(), _carry);
                case "ui_back":
                    // Putting down what is being held is the back key's first meaning, whatever the
                    // screen would otherwise do with it.
                    return _carry.IsCarrying || _screen.ConsumesBack;
                default:
                    // ui_clear_search is claimed above, only while a search is live. Anything else is
                    // the screen's to take or to leave to the game.
                    return _screen.ClaimsAction(actionKey);
            }
        }

        /// <summary>Run an action by name. The input layer calls this; so does the dev server, which is
        /// how navigation is tested without a keyboard.</summary>
        public bool Dispatch(string actionKey)
        {
            if (_screen == null || _graph == null)
            {
                return false;
            }

            if (actionKey == "ui_carry" && _typeAhead.HasBuffer)
            {
                // A space typed into a search is TEXT, and the search takes it in TypeAheadTick.
                // Claimed all the same, so the game does not also act on it.
                return true;
            }

            if (_typeAhead.IsActive && SearchAction(actionKey))
            {
                return true;
            }

            if (_screen.ModeClaims(actionKey))
            {
                return _screen.OnAction(actionKey);
            }

            switch (actionKey)
            {
                case "ui_up":
                    return Arrow(GraphDir.Up);
                case "ui_down":
                    return Arrow(GraphDir.Down);
                case "ui_left":
                    return Arrow(GraphDir.Left);
                case "ui_right":
                    return Arrow(GraphDir.Right);
                case "ui_next":
                    return Stop(1);
                case "ui_prev":
                    return Stop(-1);
                case "ui_home":
                    return JumpEdge(true);
                case "ui_end":
                    return JumpEdge(false);
                case "ui_region_prev":
                    return InRegion() && Region(-1);
                case "ui_region_next":
                    return InRegion() && Region(1);
                case "ui_first_column":
                    return TableEdge(GraphDir.Left);
                case "ui_last_column":
                    return TableEdge(GraphDir.Right);
                case "ui_first_row":
                    return TableEdge(GraphDir.Up);
                case "ui_last_row":
                    return TableEdge(GraphDir.Down);
                case "ui_coarse_increase":
                    return Adjust(1, true);
                case "ui_coarse_decrease":
                    return Adjust(-1, true);
                case "ui_left_click":
                    return Activate();
                case "ui_right_click":
                    return Contextual();
                case "ui_carry":
                    return CarryKey();
                case "ui_back":
                    // Putting down what is being held comes before anything the screen does with the
                    // key: the carry is the mode the player is in, and the screen underneath is not.
                    return CancelCarry() || _screen.Back();
                default:
                    // ui_clear_search only reaches here with no search live, which its claim
                    // never allows.
                    return _screen.OnAction(actionKey);
            }
        }

        /// <summary>The per-frame work for the focused graph screen: take what was typed, then seat,
        /// announce and watch the cursor.</summary>
        public void Update()
        {
            CarryFollowedTheTurn();
            StateFollowedThePlayer();
            TypeAheadTick();
            EnsureFocus();
            _ticked = true;
        }

        /// <summary>The kept states <paramref name="screen"/>'s cursor lives in: the player's own for a
        /// screen that keeps one per player (<see cref="GraphScreen.KeepsStatePerPlayer"/>), null
        /// for such a screen while no player is readable (the frames between two scenes), and the
        /// navigator's own for every other screen.</summary>
        private Dictionary<GraphScreen, GraphState> StatesFor(GraphScreen screen)
        {
            if (screen == null || !screen.KeepsStatePerPlayer)
            {
                return _states;
            }

            PlayerGraphStates player = SocAccessMod.Instance == null ? null : SocAccessMod.Instance.ForPlayer<PlayerGraphStates>();
            return player == null ? null : player.States;
        }

        /// <summary>
        /// A screen that keeps its cursor per player is handed to another player without leaving the
        /// stack (a hot-seat hand-over on the map): the navigator moves onto the incoming player's
        /// kept state, or a fresh one, exactly as arriving on the screen does - the arrival is read
        /// in full - and the outgoing player's stays in their store for their next turn. A frame with
        /// no player readable changes nothing.
        /// </summary>
        private void StateFollowedThePlayer()
        {
            if (_screen == null || !_screen.KeepsStatePerPlayer)
            {
                return;
            }

            Dictionary<GraphScreen, GraphState> states = StatesFor(_screen);
            GraphState kept;
            if (states == null || (states.TryGetValue(_screen, out kept) && ReferenceEquals(kept, _state)))
            {
                return;
            }

            GraphScreen screen = _screen;
            _screen = null;
            Attach(screen);
        }

        /// <summary>Whether this screen has had a frame of its own: false from the moment it is
        /// attached until its first <see cref="Update"/> has run. The input layer asks before it lets
        /// a typed character reach the search, so the key that opened the page is not typed into it.</summary>
        public bool HasTicked(GraphScreen screen)
        {
            return _ticked && ReferenceEquals(screen, _screen);
        }

        /// <summary>Whether the cursor has landed on this screen since it was attached: its first
        /// readout said, and the game's selection moved to match.</summary>
        public bool HasArrived(GraphScreen screen)
        {
            return HasTicked(screen) && _lastSpokenKey != null;
        }

        /// <summary>
        /// Seat the cursor if it needs seating, announce it if it moved, and watch the focused
        /// control's live parts. The single announcement site.
        /// </summary>
        public void EnsureFocus()
        {
            if (_screen == null || _graph == null)
            {
                return;
            }

            FocusRequest pending = OwnPendingFocus;
            bool arrived = false;
            string arrivalLabel = null;
            if (_state.CurKey == null && pending == null)
            {
                // No content yet - a window still animating in. Reconcile will seat the start node
                // as soon as there is something to seat it on.
                if (!_graph.Rerender())
                {
                    return;
                }

                object stop = _screen.InitialFocusStop;
                if (stop != null)
                {
                    GraphNode landing = KeyGraph.StopLanding(_graph.Current, _graph.State, stop);
                    if (landing != null)
                    {
                        _graph.Focus(landing.Id);
                    }
                }
            }
            else
            {
                if (!_graph.Rerender())
                {
                    return;
                }

                if (pending != null)
                {
                    FocusOutcome outcome = PendingOutcome(pending);
                    if (outcome == FocusOutcome.Land)
                    {
                        _graph.Focus(pending.Id);
                        arrived = _pendingArrival;
                        arrivalLabel = _pendingArrivalLabel;
                        if (!pending.Announce)
                        {
                            _lastSpokenKey = pending.Id;
                            _lastSpokenNode = _graph.CurrentNode;
                        }
                    }

                    if (outcome != FocusOutcome.Wait)
                    {
                        _pendingFocus = null;
                        _pendingArrival = false;
                        _pendingArrivalLabel = null;
                    }
                }
            }

            GraphNode node = _graph.CurrentNode;
            if (node == null)
            {
                return;
            }

            SyncVisual(node);

            // A landing of this screen's still in flight: a row the cursor is standing on that nobody
            // asked for is not where the player is going, and is not said.
            bool inFlight = OwnPendingFocus != null;
            bool moved = arrived || _lastSpokenKey == null || !_lastSpokenKey.Equals(node.Id);
            if (!moved && !ReferenceEquals(_lastSpokenKey.Subject, node.Id.Subject) && _screen.ReadsReplacedRow(node.Id))
            {
                // The readout below says the new row whole, so the live watch starts from it.
                moved = true;
                _liveKey = null;
            }

            if (moved && !inFlight && _lastSpokenKey == null && HoldingArrival(node))
            {
                return;
            }

            if (_settleUntil > 0 && moved && !inFlight && _lastSpokenKey == null)
            {
                if (Settling())
                {
                    return;
                }

                _settleUntil = 0;
                if (!ArrivesSilently())
                {
                    _screen.SayName();
                }
            }

            if (moved && !inFlight && _lastSpokenKey == null && ArrivesSilently())
            {
                // An arrival nobody at the keyboard is owed (GraphScreen.ArrivesSilently): adopted
                // without a word, so the readout is not said for the page's next owner either.
                _lastSpokenKey = node.Id;
                _lastSpokenNode = node;
                moved = false;
            }

            if (moved && !inFlight && RecoveredWhileLeaving())
            {
                // The control the player was on vanished because the page is being switched off (a
                // header the game hides as the menu closes) and the cursor fell onto whatever
                // survived. That is not somewhere the player went, so it is not said: the differ
                // adopts it silently and the screen that replaces this one speaks.
                _lastSpokenKey = node.Id;
                _lastSpokenNode = node;
                moved = false;
            }

            if (moved && !inFlight)
            {
                // Queued: an arrival follows the screen name rather than cutting it off. A landing
                // read AS an arrival comes from nowhere, so the whole of it is said - the row's
                // position included, which a landing off the same row would have kept quiet about.
                Say(GraphAnnouncer.Compose(arrived ? null : _lastSpokenNode, node, arrivalLabel), false);
                _lastSpokenKey = node.Id;
                _lastSpokenNode = node;
                _actedKey = null;
            }

            FillBuffer(node);
            WatchLive(node);
        }

        // Whether the arrival on this screen is still being held back: the screen asked for a hold
        // when it was arrived on (a value picked in a dropdown it opened, which the game applies a
        // few frames later), and the readout has not changed since and the frames are not used up.
        // Nothing is said, buffered or baselined while it holds, so the arrival reads the new value.
        private bool HoldingArrival(GraphNode node)
        {
            string text = GraphAnnouncer.LeafText(node);
            if (_holdText == null)
            {
                int frames = _screen.ArrivalHoldFrames;
                if (frames <= 0)
                {
                    return false;
                }

                _holdText = text;
                _holdUntil = UnityEngine.Time.frameCount + frames;
                return true;
            }

            return UnityEngine.Time.frameCount < _holdUntil && string.Equals(text, _holdText);
        }

        // Whether the cursor stands on a node it was RECOVERED onto rather than moved to: the node
        // last spoken is gone from the render, and the screen says it cannot be worked right now. A
        // workable screen keeps announcing recoveries, because there a vanished control (a row the
        // game deleted) is real news.
        private bool RecoveredWhileLeaving()
        {
            return _lastSpokenKey != null
                && _graph.Current != null
                && _graph.Current.NodeAt(_lastSpokenKey) == null
                && !Workable();
        }

        private FocusOutcome PendingOutcome(FocusRequest pending)
        {
            if (_state.CurKey == null)
            {
                return _graph.Current.Nodes.ContainsKey(pending.Id) ? FocusOutcome.Land : FocusOutcome.Drop;
            }

            return pending.Step(_graph.Reach(pending.Id));
        }

        /// <summary>Give up an outstanding landing because the player has moved the cursor themselves.
        /// A request that survived would yank them off wherever they had got to.</summary>
        private void CancelPendingFocus()
        {
            if (OwnPendingFocus != null)
            {
                _pendingFocus = null;
            }
        }

        /// <summary>
        /// Refill the UI review buffer from the focused control - its name, the state words its
        /// readout would append, then its detail lines - and only when something actually changed.
        /// Sitting still on a control keeps the player's place in the buffer, and a control that
        /// changes under them refills with the truth. Mirrors the widget engine's fill.
        /// </summary>
        private void FillBuffer(GraphNode node)
        {
            ReviewBufferManager buffers = SocAccessMod.Instance == null ? null : SocAccessMod.Instance.ReviewBuffers;
            if (buffers == null)
            {
                return;
            }

            string readout = GraphAnnouncer.LeafText(node);
            ReviewBuffer target = buffers.BufferFor(ReviewBufferKind.Ui);
            if (_bufferKey != null
                && _bufferKey.Equals(node.Id)
                && string.Equals(_bufferReadout, readout)
                && ReferenceEquals(_bufferTarget, target))
            {
                return;
            }

            bool sameTarget = ReferenceEquals(_bufferTarget, target);
            _bufferTarget = target;
            _bufferKey = node.Id;
            _bufferReadout = readout;
            List<string> lines = BufferLines(node);
            if (sameTarget && Same(_bufferLines, lines))
            {
                return;
            }

            _bufferLines = lines;
            buffers.ReplaceLines(ReviewBufferKind.Ui, lines);
            buffers.SetCurrentBuffer(ReviewBufferKind.Ui);
        }

        private static bool Same(List<string> left, List<string> right)
        {
            if (left == null || right == null || left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i], right[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The lines a control fills the UI review buffer with - public because the dev
        /// server's graph dump shows what a control has to say without focusing it.</summary>
        public static List<string> BufferLines(GraphNode node)
        {
            return NodeBuffer.Lines(node);
        }

        private static GraphRender BuildRender(GraphScreen screen, GraphState state)
        {
            try
            {
                GraphBuilder builder = new GraphBuilder(state.Expanded);
                screen.Build(builder);
                return builder.Build();
            }
            catch (Exception e)
            {
                SocAccessMod.Instance?.LogWarning("GraphNavigator: " + screen.Key + ".Build threw: " + e);
                return null;
            }
        }

        // Left/right first offer to adjust a value, then to move along a wired edge, and only then
        // fall back on tree semantics - so a slider adjusts, a row steps sideways, and a group
        // expands, each without knowing about the others.
        private bool Arrow(GraphDir dir)
        {
            GraphNode focused = _graph.CurrentNode;
            if (focused == null)
            {
                return false;
            }

            bool horizontal = dir == GraphDir.Left || dir == GraphDir.Right;
            if (horizontal && Adjust(dir == GraphDir.Right ? 1 : -1, false))
            {
                return true;
            }

            MoveResult move = _graph.Move(dir);
            if (move.Moved)
            {
                AnnounceMove(move);
                return true;
            }

            if (horizontal)
            {
                KeyGraph.TreeResult tree = dir == GraphDir.Right ? _graph.TreeRight() : _graph.TreeLeft();
                switch (tree.Kind)
                {
                    case KeyGraph.TreeMove.Collapsed:
                        SpeakFocusedState();
                        return true;
                    case KeyGraph.TreeMove.EmptyGroup:
                        // The branch is OPEN and holds nothing. The cursor stays on the header, which
                        // is the one place left to press Left from to shut it again.
                        Say(ModText.Get(ModStrings.UI.NoDetails), true);
                        return true;
                    case KeyGraph.TreeMove.Descended:
                    case KeyGraph.TreeMove.Ascended:
                        AnnounceMove(tree.Move);
                        return true;
                    case KeyGraph.TreeMove.Followed:
                        // The leaf sent the cursor elsewhere itself; the landing announces once, by
                        // the pending-focus path.
                        return true;
                    case KeyGraph.TreeMove.Leaf:
                        return true;
                }
            }

            // Nothing that way. Inside a tree the key is still ours; on a plain list it is consumed
            // too - the claim already said so - and simply does nothing.
            return true;
        }

        /// <summary>Tab and Shift+Tab, which WRAP: a player who cannot see the panels has no way to
        /// know a page has run out of them. A page with exactly one stop consumes the key silently.</summary>
        private bool Stop(int step)
        {
            MoveResult move = _graph.MoveStop(step, true);
            if (move.Moved)
            {
                AnnounceMove(move);
            }

            return true;
        }

        private bool JumpEdge(bool first)
        {
            GraphNode node = _graph.CurrentNode;
            if (node == null)
            {
                return false;
            }

            MoveResult move = KeyGraph.InTree(node)
                ? _graph.MoveToSiblingEdge(first)
                : _graph.MoveToEdge(EdgeDir(node, first));
            if (move.Moved)
            {
                AnnounceMove(move);
            }

            return true;
        }

        // Which way "the start" and "the end" lie: along whichever axis this stop's nodes are wired.
        private static GraphDir EdgeDir(GraphNode node, bool first)
        {
            bool vertical = Wired(node, GraphDir.Up) || Wired(node, GraphDir.Down);
            if (vertical)
            {
                return first ? GraphDir.Up : GraphDir.Down;
            }

            return first ? GraphDir.Left : GraphDir.Right;
        }

        private static bool Wired(GraphNode node, GraphDir dir)
        {
            Transition transition;
            return node.Transitions != null
                && node.Transitions.TryGetValue(dir, out transition)
                && transition != null;
        }

        private bool InRegion()
        {
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            return node != null && node.RegionKey != null;
        }

        /// <summary>Whether the cursor is standing on a table cell - the only place the four corner
        /// keys have anything to be about.</summary>
        private bool InTable()
        {
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            return node != null && node.Vtable != null && node.Vtable.Row != null;
        }

        /// <summary>
        /// A corner of the table the cursor is standing in: the row's first or last column, the
        /// table's first or last row.
        ///
        /// Not claimed at all outside a table - unlike Home and End, which always mean something on a
        /// panel, these four have nothing to be about there, and a key that does nothing is better
        /// given back to the game than swallowed. Inside a table the press is consumed even when the
        /// cursor is already in the corner asked for, the same silence as Home on the first control.
        /// </summary>
        private bool TableEdge(GraphDir dir)
        {
            if (!InTable())
            {
                return false;
            }

            MoveResult move = _graph.MoveToTableEdge(dir);
            if (move.Moved)
            {
                AnnounceMove(move);
            }

            return true;
        }

        private bool HasAdjust()
        {
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            return node != null && node.Vtable != null && node.Vtable.OnAdjust != null;
        }

        private bool HasContextual()
        {
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            return node != null && node.Vtable != null && node.Vtable.OnContextual != null;
        }

        private bool Region(int step)
        {
            MoveResult move = _graph.MoveRegion(step);
            if (move.Moved)
            {
                AnnounceMove(move);
            }

            return true;
        }

        // The left click. While something is being carried this is also the key that PUTS IT DOWN: on
        // a control that will take the cargo it drops there and nothing else happens, and on every
        // other control it is the plain click it always was, with the carry still live underneath.
        private bool Activate()
        {
            GraphNode node = _graph.CurrentNode;
            if (node == null)
            {
                return false;
            }

            if (_carry.IsCarrying)
            {
                if (!_graph.Rerender())
                {
                    return false;
                }

                node = _graph.CurrentNode;
                CarryOutcome drop = CarryActions.Activate(node == null ? null : node.Vtable, _carry);
                if (drop.Handled)
                {
                    // The drop acted on the game outside the graph.
                    _graph.Invalidate();
                    Say(drop.Speech, true);
                    return true;
                }

                if (node == null)
                {
                    return false;
                }
            }

            if (node.Vtable.OnActivate != null)
            {
                _graph.Activate();
                SpeakStateAfterChange();
                // The acted node's AVAILABILITY flipping is the consequence the player caused (a
                // button that switched its page off, Statistics on the result page) and is not news;
                // its WORDS changing are (a dialogue line replaced in place by Enter), and stay the
                // live watch's to read.
                _actedKey = node.Id;
            }

            return true;
        }

        /// <summary>
        /// Pick something up, put it down, or swap what is being held - the whole decision is
        /// <see cref="CarryActions.Press"/>'s, so it can be read (and tested) in one place. False
        /// means the key was never ours here and the game should have it, which is the same answer
        /// <see cref="Claims"/> gave the router before the press.
        /// </summary>
        private bool CarryKey()
        {
            if (!CarryActions.Claims(FocusedVtable(), _carry))
            {
                // Not ours here, and answered off the standing render rather than by building one:
                // Space is pressed on screens that have nothing to do with carrying.
                return false;
            }

            if (!_graph.Rerender())
            {
                return false;
            }

            GraphNode node = _graph.CurrentNode;
            CarryOutcome outcome = CarryActions.Press(node == null ? null : node.Vtable, _carry, _screen);
            if (!outcome.Handled)
            {
                return false;
            }

            // The press changed what is carried, and a carried thing changes what rows say.
            _graph.Invalidate();
            Say(outcome.Speech, true);
            return true;
        }

        // The back key while something is held: put it down, and go no further - the screen the
        // player was carrying across is not the thing they were trying to leave.
        private bool CancelCarry()
        {
            CarryOutcome outcome = CarryActions.Cancel(_carry);
            if (!outcome.Handled)
            {
                return false;
            }

            // Nothing is carried any more, and a carried thing changes what rows say.
            _graph.Invalidate();
            Say(outcome.Speech, true);
            return true;
        }

        /// <summary>
        /// The focused screen changed. A carry belongs to the PAGE it started on - that is where its
        /// drop targets are - and a screen opened OVER that page is still that page, so the question
        /// is whether the owner is anywhere in the screen stack rather than whether it is on top. A
        /// player can pick something up, open the drop list, a mod dialog or the split popup, and
        /// come back still holding it; walking off the page drops it, silently.
        /// </summary>
        private void CarryFollowedThePage()
        {
            if (!_carry.IsCarrying)
            {
                return;
            }

            _carry.ScreenChanged(OwnerIsOnTheScreenStack());
        }

        /// <summary>
        /// A carry belongs to the turn it was picked up in as well as to its page. When the context
        /// names another game, team in control or turn - the player ended the turn, the turn was
        /// ended for them, or a hot-seat hand-over gave the map to the next player - the cargo is
        /// the turn that ended's, so it is dropped, silently as a carry is when its page goes. A
        /// frame with no game readable (a scene change) is not a change of turn.
        /// </summary>
        private void CarryFollowedTheTurn()
        {
            GameContext now = SocAccessMod.Instance == null ? null : SocAccessMod.Instance.Context;
            if (!_carry.IsCarrying || _carryContext == null || _carryContext.Game == null)
            {
                _carryContext = now;
                return;
            }

            if (now == null || now.Game == null || now.IsSameTurn(_carryContext))
            {
                return;
            }

            _carry.Clear();
            _carryContext = now;
            if (_graph != null)
            {
                // A carried thing changes what rows say.
                _graph.Invalidate();
            }
        }

        private bool OwnerIsOnTheScreenStack()
        {
            ScreenManager manager = SocAccessMod.Instance == null ? null : SocAccessMod.Instance.ScreenManager;
            Screen owner = _carry.Owner as Screen;
            // A child screen opened over the owner is still the owner's page, and so is the owner
            // itself when a child is what the player is on: the question is whether the page is
            // anywhere in the stack, counting the chains hanging off it.
            return manager != null && owner != null && manager.IsOnStack(owner);
        }

        // The focused control's vtable off the STANDING render - what the claim questions are
        // answered from, since they are asked several times a frame and must not build anything.
        private NodeVtable FocusedVtable()
        {
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            return node == null ? null : node.Vtable;
        }

        // The command the game puts on a right click here. Claimed only where the control has one, so
        // the key stays the game's everywhere else.
        private bool Contextual()
        {
            GraphNode node = _graph.CurrentNode;
            if (node == null)
            {
                return false;
            }

            if (node.Vtable.OnContextual != null)
            {
                _graph.Contextual();
                SpeakStateAfterChange();
            }

            return true;
        }

        // The one adjust path, fine or coarse. A control with no value to adjust does not answer for
        // either, so the coarse keys fall through and the arrows go back to being navigation.
        private bool Adjust(int sign, bool large)
        {
            GraphNode node = _graph.CurrentNode;
            if (node == null || node.Vtable.OnAdjust == null)
            {
                return false;
            }

            _graph.TryAdjust(sign, large);
            SpeakStateAfterChange();
            return true;
        }

        // The synchronous half of state feedback: an action the player just took reports its result
        // at once, interrupting. A control that answers with nothing - one that refused the action -
        // is left alone entirely, live watch included.
        private void SpeakStateAfterChange()
        {
            // The action may have pushed another screen and detached this navigator (Quit opens
            // its popup synchronously): then there is nothing left to report on.
            GraphNode node = _graph == null ? null : _graph.CurrentNode;
            Func<string> state = node == null ? null : node.Vtable.StateText;
            if (state == null)
            {
                return;
            }

            string text = state();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Say(text, true);
            _liveKey = null;
        }

        private void SpeakFocusedState()
        {
            GraphNode node = _graph.CurrentNode;
            if (node == null)
            {
                return;
            }

            Say(GraphAnnouncer.LeafText(node), true);
            CancelPendingFocus();
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
            _liveKey = null;
        }

        private void AnnounceMove(MoveResult result)
        {
            GraphNode node = result.To;
            if (node == null)
            {
                return;
            }

            Say(GraphAnnouncer.Compose(result.From, node, result.TransitionLabel), true);
            CancelPendingFocus();
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
        }

        /// <summary>
        /// Watches the focused control's live parts and speaks the ones that change - a button that
        /// becomes unavailable, a value the game flips on its own. Nothing is spoken on the frame the
        /// baseline is taken: the focus readout has just said all of it. Nor while the screen says it
        /// cannot be worked (<see cref="GraphScreen.IsWorkable"/>): a page being switched off turns
        /// every control unavailable at once, and that is a fact about the page. The baseline is still
        /// taken, so nothing is announced late once the page comes back.
        /// </summary>
        private void WatchLive(GraphNode node)
        {
            List<NodeAnnouncement> parts = GraphAnnouncer.EffectiveAnnouncements(node);
            if (parts.Count == 0)
            {
                return;
            }

            // A drawn control whose game object has gone inactive has left with its page (a result
            // page hiding itself as Statistics opens): its parts flipping to unavailable is the page
            // leaving, not the control changing, so that is muted the same way.
            bool mute = !Workable() || !StillDrawn(node);
            bool sameNode = _liveKey != null && _liveKey.Equals(node.Id);
            bool baseline = !sameNode || _liveValues.Count != parts.Count;
            if (baseline)
            {
                // The same node with a different NUMBER of parts is that node changed under the
                // cursor (a dialogue's next line with more or fewer paragraphs): the whole readout is
                // what changed, and it is said before the new baseline is taken.
                if (sameNode && !mute && HasLivePart(parts))
                {
                    Say(GraphAnnouncer.LeafText(node), false);
                }

                _liveKey = node.Id;
                _liveValues.Clear();
            }

            for (int i = 0; i < parts.Count; i++)
            {
                NodeAnnouncement part = parts[i];
                if (part == null || !part.Live)
                {
                    if (baseline)
                    {
                        _liveValues.Add(null);
                    }

                    continue;
                }

                string text = null;
                try
                {
                    if (part.Text != null)
                    {
                        text = part.Text();
                    }
                }
                catch (Exception e)
                {
                    LogOnce.Warn("GraphNavigator: a live part's text", e);
                }

                if (baseline)
                {
                    _liveValues.Add(text);
                    continue;
                }

                if (!string.Equals(_liveValues[i], text))
                {
                    _liveValues[i] = text;
                    bool acted = _actedKey != null && _actedKey.Equals(node.Id)
                        && part.Kind == AnnouncementKinds.Enabled;
                    if (!mute && !acted)
                    {
                        Say(text, false);
                    }
                }
            }
        }

        private static bool HasLivePart(List<NodeAnnouncement> parts)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] != null && parts[i].Live)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a drawn node's subject is still active in the hierarchy; true for a node
        /// drawn by nothing the engine can ask.</summary>
        private static bool StillDrawn(GraphNode node)
        {
            DrawnNode drawn = node == null ? null : node.Declared as DrawnNode;
            UnityEngine.Component component = drawn == null ? null : drawn.DrawnBy as UnityEngine.Component;
            return component == null || component.gameObject.activeInHierarchy;
        }

        // Kept out of EnsureFocus, as HoldingArrival is: offline tests run it without Unity's clock.
        private bool Settling()
        {
            return UnityEngine.Time.frameCount < _settleUntil || ScreenWaits();
        }

        private bool ScreenWaits()
        {
            try
            {
                return _screen != null && (_screen.ArrivalWaits || UnderNewMessage());
            }
            catch (Exception e)
            {
                SocAccessMod.Instance?.LogWarning("GraphNavigator: ArrivalWaits threw: " + e);
                return false;
            }
        }

        private bool ArrivesSilently()
        {
            try
            {
                return _screen != null && _screen.ArrivesSilently;
            }
            catch (Exception e)
            {
                SocAccessMod.Instance?.LogWarning("GraphNavigator: ArrivesSilently threw: " + e);
                return false;
            }
        }

        private bool UnderNewMessage()
        {
            ScreenManager manager = _screen.Manager;
            return manager != null && manager.MessageJustUp;
        }

        private bool Workable()
        {
            try
            {
                return _screen == null || (_screen.IsWorkable && !UnderNewMessage());
            }
            catch (Exception e)
            {
                SocAccessMod.Instance?.LogWarning("GraphNavigator: IsWorkable threw: " + e);
                return true;
            }
        }

        /// <summary>
        /// Make the game look the way it would with the pointer resting on the focused control - its
        /// native tooltip drawn - so someone watching the screen can follow where the keyboard is.
        /// Alongside the announcement, on the same comparison: whatever moved focus, the game's
        /// appearance follows it exactly once, and again when what the control points at changes
        /// under a standing cursor.
        /// </summary>
        private void SyncVisual(GraphNode node)
        {
            object aim = Aim(node);
            if (_visualKey != null && _visualKey.Equals(node.Id) && SameAim(aim, _visualAim))
            {
                return;
            }

            ClearVisual();
            _visualKey = node.Id;
            _visualNode = node;
            _visualAim = aim;
            Tooltip tooltip = aim as Tooltip;
            NativeTooltipUtility.ShowVisualTooltip(tooltip == null ? null : tooltip.VisualMetadata);
            if (_screen != null)
            {
                try
                {
                    _screen.OnFocusVisual(node);
                }
                catch (Exception e)
                {
                    SocAccessMod.Instance?.LogWarning("GraphNavigator: a screen's OnFocusVisual threw: " + e);
                }
            }

            Safe(node.Vtable.OnFocusVisual, "OnFocusVisual");
        }

        /// <summary>Leave the game looking as though nothing were focused - focus has gone somewhere
        /// this navigator does not describe, or the mod is going away.</summary>
        public void ClearVisual()
        {
            if (_visualNode != null)
            {
                Safe(_visualNode.Vtable.OnBlurVisual, "OnBlurVisual");
                NativeTooltipUtility.HideTooltip();
            }

            _visualKey = null;
            _visualNode = null;
            _visualAim = null;
        }

        // Whether two aims point the game at the same thing. A screen builds a fresh Tooltip object on
        // every rebuild, so two aims are the same when what they DRAW is the same: the component the
        // native tooltip is read from, at the same anchor, or the same map tooltip at the same point.
        // Compared by reference alone, every frame looked like a new aim and the visual was torn down
        // and re-drawn while the cursor stood still.
        private static bool SameAim(object a, object b)
        {
            if (ReferenceEquals(a, b))
            {
                return true;
            }

            Tooltip x = a as Tooltip;
            Tooltip y = b as Tooltip;
            if (x == null || y == null)
            {
                return false;
            }

            VisualTooltipMetadata m = x.VisualMetadata;
            VisualTooltipMetadata n = y.VisualMetadata;
            if (m == null || n == null)
            {
                return m == null && n == null;
            }

            return ReferenceEquals(m.Component, n.Component)
                && ReferenceEquals(m.Anchor, n.Anchor)
                && ReferenceEquals(m.MapTooltipable, n.MapTooltipable)
                && m.IsMapTooltip == n.IsMapTooltip
                && m.ScreenPoint == n.ScreenPoint;
        }

        private static object Aim(GraphNode node)
        {
            try
            {
                Func<object> points = node == null || node.Vtable == null ? null : node.Vtable.PointsAt;
                return points == null ? null : points();
            }
            catch (Exception e)
            {
                LogOnce.Warn("GraphNavigator: what a node points at", e);
                return null;
            }
        }

        private static void Safe(Action action, string what)
        {
            if (action == null)
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception e)
            {
                SocAccessMod.Instance?.LogWarning("GraphNavigator: " + what + " threw: " + e);
            }
        }

        private static void Say(string text, bool interrupt)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            SpeechPipeline.Output(new SpeechRequest(text, interrupt));
        }
    }

    /// <summary>The cursors one player keeps on the screens that keep one per player
    /// (<see cref="GraphScreen.KeepsStatePerPlayer"/>: the adventure map), held in their
    /// <see cref="PlayerScope{T}"/> (adapter-lifetime-plan.md, Phase 7). A hand-over moves the
    /// navigator onto the incoming player's, handing back finds the first player's where they left
    /// it, and another game drops them all.</summary>
    [Scoped(ContextPart.Player)]
    public sealed class PlayerGraphStates
    {
        public readonly Dictionary<GraphScreen, GraphState> States = new Dictionary<GraphScreen, GraphState>();
    }
}
