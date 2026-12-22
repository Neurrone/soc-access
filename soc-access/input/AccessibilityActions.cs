using UnityEngine.InputSystem;
using System.Collections.Generic;
using SongsOfConquestAccess.Bookmarks;
using SongsOfConquestAccess.Localization;

namespace SongsOfConquestAccess.Input
{
    // If a new consumer uses the same key (such as the arrow keys) as an existing one, do not reuse
    // the other's action. Instead, create new semantic actions for the new consumer.
    // For example, the map cursor and the graph's own navigation both use the arrow keys, but different actions
    public static class AccessibilityActions
    {
        /// <summary>The number row in the order the slots are numbered: 1 to 9 and then 0, which
        /// stands for the tenth slot. Both the quick-split chords and the bookmark chords walk it.
        /// Declared first because static field initialisers run in textual order and the action
        /// arrays below are built from it.</summary>
        private static readonly Key[] DigitKeys =
        {
            Key.Digit1,
            Key.Digit2,
            Key.Digit3,
            Key.Digit4,
            Key.Digit5,
            Key.Digit6,
            Key.Digit7,
            Key.Digit8,
            Key.Digit9,
            Key.Digit0
        };

        // Global actions are available on every accessibility screen. The input
        // router checks screen-claimed actions first, then global actions, so
        // screens can own keys before global fallbacks see them.
        public static readonly InputAction SummarizeResources = OneShot("summarize_resources", ModStrings.Actions.SummarizeResources, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.R, ctrl: true))
            .Describe(() => ModText.Get(ModStrings.Actions.SummarizeResourcesTooltip));

        public static readonly InputAction SummarizeEnemyResources = OneShot("summarize_enemy_resources", ModStrings.Actions.SummarizeEnemyResources, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.R, alt: true));

        /// <summary>Ctrl+T, the time left on the turn timer, on the map, in combat and before a battle;
        /// silent with no timer (multiplayer-plan.md A4, owner decision 5).</summary>
        public static readonly InputAction SpeakTimeLeft = OneShot("speak_time_left", ModStrings.Actions.SpeakTimeLeft, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.T, ctrl: true));

        /// <summary>The game's bug reporter, whose own shortcut is three presses of B: the mod takes
        /// letters for its keys and its type-ahead, so the game never sees them.</summary>
        public static readonly InputAction SubmitBugReport = OneShot("submit_bug_report", ModStrings.Actions.SubmitBugReport, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.B, ctrl: true, shift: true, alt: true))
            .Describe(() => ModText.Get(ModStrings.Actions.SubmitBugReportTooltip));

        /// <summary>The one action that answers while the mod is off (<see cref="SocAccessMod.RequestToggle"/>).</summary>
        public static readonly InputAction ToggleMod = OneShot("toggle_mod", ModStrings.Actions.ToggleMod, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.A, ctrl: true, shift: true, alt: true))
            .Describe(() => ModText.Get(ModStrings.Actions.ToggleModTooltip));

        public static readonly InputAction ListCommands = OneShot("list_commands", ModStrings.Actions.ListCommands, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Slash, shift: true))
            .Describe(() => ModText.Get(ModStrings.Actions.ListCommandsTooltip));

        public static readonly InputAction PreviousBuffer = OneShot("previous_buffer", ModStrings.Actions.PreviousBuffer, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow, ctrl: true));

        public static readonly InputAction NextBuffer = OneShot("next_buffer", ModStrings.Actions.NextBuffer, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow, ctrl: true));

        public static readonly InputAction PreviousBufferLine = OneShot("previous_buffer_line", ModStrings.Actions.PreviousBufferLine, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow, ctrl: true));

        public static readonly InputAction NextBufferLine = OneShot("next_buffer_line", ModStrings.Actions.NextBufferLine, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow, ctrl: true));

        public static readonly InputAction FirstBufferLine = OneShot("first_buffer_line", ModStrings.Actions.FirstBufferLine, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Home, ctrl: true));

        public static readonly InputAction LastBufferLine = OneShot("last_buffer_line", ModStrings.Actions.LastBufferLine, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.End, ctrl: true));

        public static readonly InputAction[] GLOBAL_ACTIONS =
        {
            SummarizeResources,
            SummarizeEnemyResources,
            SpeakTimeLeft,
            ListCommands,
            SubmitBugReport,
            ToggleMod,
            PreviousBuffer,
            NextBuffer,
            PreviousBufferLine,
            NextBufferLine,
            FirstBufferLine,
            LastBufferLine
        };

        public static bool IsGlobalAction(InputAction action)
        {
            if (action == null)
            {
                return false;
            }

            for (int i = 0; i < GLOBAL_ACTIONS.Length; i++)
            {
                InputAction globalAction = GLOBAL_ACTIONS[i];
                if (globalAction != null && globalAction.Key == action.Key)
                {
                    return true;
                }
            }

            return false;
        }

        public static readonly InputAction MapMoveNorth = OneShot("map_move_north", ModStrings.Actions.MapMoveNorth, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow));

        public static readonly InputAction MapMoveSouth = OneShot("map_move_south", ModStrings.Actions.MapMoveSouth, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow));

        public static readonly InputAction MapMoveWest = OneShot("map_move_west", ModStrings.Actions.MapMoveWest, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow));

        public static readonly InputAction MapMoveEast = OneShot("map_move_east", ModStrings.Actions.MapMoveEast, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow));

        public static readonly InputAction MapSkipNorth = OneShot("map_skip_north", ModStrings.Actions.MapSkipNorth, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow, shift: true));

        public static readonly InputAction MapSkipSouth = OneShot("map_skip_south", ModStrings.Actions.MapSkipSouth, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow, shift: true));

        public static readonly InputAction MapSkipWest = OneShot("map_skip_west", ModStrings.Actions.MapSkipWest, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow, shift: true));

        public static readonly InputAction MapSkipEast = OneShot("map_skip_east", ModStrings.Actions.MapSkipEast, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow, shift: true));

        public static readonly InputAction NextWielder = OneShot("next_wielder", ModStrings.Actions.NextWielder, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.W));

        public static readonly InputAction NextSettlement = OneShot("next_settlement", ModStrings.Actions.NextSettlement, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.S));

        public static readonly InputAction SummarizeReachableEntities = OneShot("summarize_reachable_entities", ModStrings.Actions.SummarizeReachableEntities, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.A));

        /// <summary>Ctrl+D, the chord <see cref="DescribeBattlefield"/> has in combat.</summary>
        public static readonly InputAction DescribePosition = OneShot("describe_position", ModStrings.Actions.DescribePosition, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.D, ctrl: true));

        public static readonly InputAction SonarSweep = OneShot("sonar_sweep", ModStrings.Actions.SonarSweep, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.P));

        /// <summary>G pings the cursor's tile to the player's allies, as the minimap's right click
        /// does; Ctrl+G jumps to the last ping heard, as Ctrl+number jumps to a bookmark. Online only
        /// (multiplayer-plan.md B3).</summary>
        public static readonly InputAction PingTile = OneShot("ping_tile", ModStrings.Actions.PingTile, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.G));

        public static readonly InputAction JumpToPing = OneShot("jump_to_ping", ModStrings.Actions.JumpToPing, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.G, ctrl: true));

        public static readonly InputAction FocusHudTroops = OneShot("focus_hud_troops", ModStrings.Actions.FocusHudTroops, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.T));

        public static readonly InputAction FocusHudResources = OneShot("focus_hud_resources", ModStrings.Actions.FocusHudResources, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.R));

        public static readonly InputAction FocusHudObjectives = OneShot("focus_hud_objectives", ModStrings.Actions.FocusHudObjectives, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.B));

        public static readonly InputAction FocusHudNotifications = OneShot("focus_hud_notifications", ModStrings.Actions.FocusHudNotifications, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.N));

        public static readonly InputAction ScannerSearch = OneShot("scanner_search", ModStrings.Scanner.Search, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.F, ctrl: true));

        public static readonly InputAction ScannerPreviousCategory = OneShot("scanner_previous_category", ModStrings.Actions.ScannerPreviousCategory, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageUp, ctrl: true));

        public static readonly InputAction ScannerNextCategory = OneShot("scanner_next_category", ModStrings.Actions.ScannerNextCategory, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageDown, ctrl: true));

        public static readonly InputAction ScannerPreviousSubcategory = OneShot("scanner_previous_subcategory", ModStrings.Actions.ScannerPreviousSubcategory, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageUp, shift: true));

        public static readonly InputAction ScannerNextSubcategory = OneShot("scanner_next_subcategory", ModStrings.Actions.ScannerNextSubcategory, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageDown, shift: true));

        public static readonly InputAction ScannerPreviousItem = OneShot("scanner_previous_item", ModStrings.Actions.ScannerPreviousItem, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageUp));

        public static readonly InputAction ScannerNextItem = OneShot("scanner_next_item", ModStrings.Actions.ScannerNextItem, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageDown));

        public static readonly InputAction ScannerPreviousInstance = OneShot("scanner_previous_instance", ModStrings.Actions.ScannerPreviousInstance, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageUp, alt: true));

        public static readonly InputAction ScannerNextInstance = OneShot("scanner_next_instance", ModStrings.Actions.ScannerNextInstance, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.PageDown, alt: true));

        public static readonly InputAction ScannerJumpToResult = OneShot("scanner_jump_to_result", ModStrings.Actions.ScannerJumpToResult, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Home));

        /// <summary>J mirrors Home so the jump sits next to the comma, period, and slash category
        /// keys and the pair can be worked with one hand. An action of its own because a Keybinds
        /// row shows and captures one chord.</summary>
        public static readonly InputAction ScannerJumpToResultAlternate = OneShot("scanner_jump_to_result_alternate", ModStrings.Actions.ScannerJumpToResultAlternate, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.J));

        public static readonly InputAction ScannerSpeakDistanceAndDirection = OneShot("scanner_speak_distance_and_direction", ModStrings.Actions.ScannerSpeakDistanceAndDirection, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.End));

        public static readonly InputAction ScannerReturnFromJump = OneShot("scanner_return_from_jump", ModStrings.Actions.ScannerReturnFromJump, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Backspace));

        public static readonly InputAction ScannerLookAround = OneShot("scanner_look_around", ModStrings.Actions.ScannerLookAround, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.L));

        public static readonly InputAction ScannerIncreaseLookAroundRadius = OneShot("scanner_increase_look_around_radius", ModStrings.Actions.ScannerIncreaseLookAroundRadius, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.K));

        public static readonly InputAction ScannerDecreaseLookAroundRadius = OneShot("scanner_decrease_look_around_radius", ModStrings.Actions.ScannerDecreaseLookAroundRadius, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.K, shift: true));

        // One key per custom category on the adventure map, with shift walking
        // it backwards. Which category answers to which key is the player's to
        // set, so the actions are named after the keys rather than after any
        // category. Combat binds comma and period to its own troop cycles, and
        // both are claimed by the focused widget, so the two never meet.
        public static readonly InputAction ScannerNextCustomEntryComma =
            CustomEntry("scanner_next_custom_entry_comma", ModStrings.Actions.ScannerNextCustomEntry, 1, Key.Comma, shift: false);

        public static readonly InputAction ScannerPreviousCustomEntryComma =
            CustomEntry("scanner_previous_custom_entry_comma", ModStrings.Actions.ScannerPreviousCustomEntry, 1, Key.Comma, shift: true);

        public static readonly InputAction ScannerNextCustomEntryPeriod =
            CustomEntry("scanner_next_custom_entry_period", ModStrings.Actions.ScannerNextCustomEntry, 2, Key.Period, shift: false);

        public static readonly InputAction ScannerPreviousCustomEntryPeriod =
            CustomEntry("scanner_previous_custom_entry_period", ModStrings.Actions.ScannerPreviousCustomEntry, 2, Key.Period, shift: true);

        public static readonly InputAction ScannerNextCustomEntrySlash =
            CustomEntry("scanner_next_custom_entry_slash", ModStrings.Actions.ScannerNextCustomEntry, 3, Key.Slash, shift: false);

        // Ctrl, not Shift as on the other two: Shift+Slash is ListCommands, on every screen.
        public static readonly InputAction ScannerPreviousCustomEntrySlash =
            CustomEntry("scanner_previous_custom_entry_slash", ModStrings.Actions.ScannerPreviousCustomEntry, 3, Key.Slash, shift: false, ctrl: true);

        // Alt with a custom category's key steps through the members of the cluster that key's
        // walk is on (clusters-plan.md); Shift walks them backwards.
        public static readonly InputAction ScannerNextCustomMemberComma =
            CustomMember("scanner_next_custom_member_comma", ModStrings.Actions.ScannerNextCustomClusterMember, 1, Key.Comma, shift: false);

        public static readonly InputAction ScannerPreviousCustomMemberComma =
            CustomMember("scanner_previous_custom_member_comma", ModStrings.Actions.ScannerPreviousCustomClusterMember, 1, Key.Comma, shift: true);

        public static readonly InputAction ScannerNextCustomMemberPeriod =
            CustomMember("scanner_next_custom_member_period", ModStrings.Actions.ScannerNextCustomClusterMember, 2, Key.Period, shift: false);

        public static readonly InputAction ScannerPreviousCustomMemberPeriod =
            CustomMember("scanner_previous_custom_member_period", ModStrings.Actions.ScannerPreviousCustomClusterMember, 2, Key.Period, shift: true);

        public static readonly InputAction ScannerNextCustomMemberSlash =
            CustomMember("scanner_next_custom_member_slash", ModStrings.Actions.ScannerNextCustomClusterMember, 3, Key.Slash, shift: false);

        public static readonly InputAction ScannerPreviousCustomMemberSlash =
            CustomMember("scanner_previous_custom_member_slash", ModStrings.Actions.ScannerPreviousCustomClusterMember, 3, Key.Slash, shift: true);

        // The graph engine's own keys (screens/GraphScreen.cs). Named for what the player is doing
        // rather than for the control under the cursor, because on a graph screen one key means
        // several things in turn: Left adjusts a slider, else steps along a row, else collapses a
        // group. They share physical keys with the map, combat and scanner actions above; a screen
        // claims one set or the other, never both, so the two never meet.
        public static readonly InputAction UiUp = OneShot("ui_up", ModStrings.Actions.UiUp, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow));

        public static readonly InputAction UiDown = OneShot("ui_down", ModStrings.Actions.UiDown, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow));

        public static readonly InputAction UiLeft = OneShot("ui_left", ModStrings.Actions.UiLeft, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow));

        public static readonly InputAction UiRight = OneShot("ui_right", ModStrings.Actions.UiRight, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow));

        public static readonly InputAction UiCoarseDecrease = OneShot("ui_coarse_decrease", ModStrings.Actions.UiCoarseDecrease, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow, shift: true));

        public static readonly InputAction UiCoarseIncrease = OneShot("ui_coarse_increase", ModStrings.Actions.UiCoarseIncrease, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow, shift: true));

        public static readonly InputAction UiNext = OneShot("ui_next", ModStrings.Actions.UiNext, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Tab));

        public static readonly InputAction UiPrev = OneShot("ui_prev", ModStrings.Actions.UiPrev, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Tab, shift: true));

        public static readonly InputAction UiHome = OneShot("ui_home", ModStrings.Actions.UiHome, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Home));

        public static readonly InputAction UiEnd = OneShot("ui_end", ModStrings.Actions.UiEnd, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.End));

        public static readonly InputAction UiRegionPrev = OneShot("ui_region_prev", ModStrings.Actions.UiRegionPrev, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow, alt: true));

        public static readonly InputAction UiRegionNext = OneShot("ui_region_next", ModStrings.Actions.UiRegionNext, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow, alt: true));

        // The corners of a table, on the arrows with both modifiers on them. Home and End stay what
        // they were - the ends of the PANEL - because a table is not the only thing a panel holds, and
        // the player who wants the top of the list still asks for it the same way. Binding matching is
        // exact on all three modifiers, which is what keeps these four off the plain arrows, off the
        // Ctrl ones the review buffers use and off the Alt ones the region jump uses.
        public static readonly InputAction UiFirstColumn = OneShot("ui_first_column", ModStrings.Actions.UiFirstColumn, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.LeftArrow, ctrl: true, alt: true));

        public static readonly InputAction UiLastColumn = OneShot("ui_last_column", ModStrings.Actions.UiLastColumn, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.RightArrow, ctrl: true, alt: true));

        public static readonly InputAction UiFirstRow = OneShot("ui_first_row", ModStrings.Actions.UiFirstRow, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.UpArrow, ctrl: true, alt: true));

        public static readonly InputAction UiLastRow = OneShot("ui_last_row", ModStrings.Actions.UiLastRow, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.DownArrow, ctrl: true, alt: true));

        /// <summary>
        /// The left click, on every key that delivers one. The two Ctrl chords are bindings of the
        /// SAME action on purpose: the game's own click handlers read the physical Ctrl
        /// (<c>IInputManager.IsCtrlHeld</c>, <c>Keyboard.current.ctrlKey</c>), so a modified Enter
        /// delivered into the same native click IS the game's Ctrl+click, and a second action would
        /// only be a second way to reach the one handler. A hint names the modified gesture by this
        /// action plus <see cref="UiLeftClickCtrlBindingIndex"/>.
        /// </summary>
        public static readonly InputAction UiLeftClick = OneShot("ui_left_click", ModStrings.Actions.UiLeftClick, InputClaimScope.Screen)
            // Enter here is the numpad's Enter too, as every Enter and digit binding is
            // (KeyAliases), so the pair is written once.
            .AddBinding(new KeyboardBinding(Key.Enter))
            .AddBinding(new KeyboardBinding(Key.Enter, ctrl: true));

        /// <summary>Which of <see cref="UiLeftClick"/>'s bindings is Ctrl+Enter - what a usage hint
        /// for the Ctrl+left click names, since a hint addresses a chord as (action, binding
        /// index).</summary>
        public const int UiLeftClickCtrlBindingIndex = 1;

        // The way out of a type-ahead search: claimed only while one is live, so Backspace stays the
        // game's everywhere else.
        public static readonly InputAction UiClearSearch = OneShot("ui_clear_search", ModStrings.Actions.UiClearSearch, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Backspace));

        // The right-click equivalent: on the map and the battle board it is the tile's secondary
        // action (the game's own right click), through the node's contextual handler.
        public static readonly InputAction UiRightClick = OneShot("ui_right_click", ModStrings.Actions.UiRightClick, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Backslash))
            .AddBinding(new KeyboardDisplayNameBinding("\\"))
            // Ctrl+right click, the same native right click with the physical Ctrl the game's own
            // handler reads. The display-name fallback is for a reported keyboard that produced a
            // visible backslash on a key Unity exposed as OEM1 (key=OEM1 displayName=\): only that
            // literal display name is matched, OEM1 is not treated as a universal backslash key.
            .AddBinding(new KeyboardBinding(Key.Backslash, ctrl: true))
            .AddBinding(new KeyboardDisplayNameBinding("\\", ctrl: true));

        /// <summary>Which of <see cref="UiRightClick"/>'s bindings is Ctrl+Backslash.</summary>
        public const int UiRightClickCtrlBindingIndex = 2;

        /// <summary>Pick something up, or hand it over to whatever is under the cursor - the keyboard's
        /// half of the game's mouse drag (<c>ui/graph/Carry.cs</c>). Claimed only where the focused
        /// control has something to give or something is already being carried, so Space stays the
        /// game's everywhere else.</summary>
        public static readonly InputAction UiCarry = OneShot("ui_carry", ModStrings.Actions.UiCarry, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Space));

        public static readonly InputAction UiBack = OneShot("ui_back", ModStrings.Actions.UiBack, InputClaimScope.Screen)
            .AddBinding(new KeyboardBinding(Key.Escape))
            .Describe(() => ModText.Get(ModStrings.Actions.UiBackTooltip));

        public static readonly InputAction HexGridWest = OneShot("hex_grid_west", ModStrings.Actions.HexGridWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.A));

        public static readonly InputAction HexGridEast = OneShot("hex_grid_east", ModStrings.Actions.HexGridEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.D));

        public static readonly InputAction HexGridNorthWest = OneShot("hex_grid_north_west", ModStrings.Actions.HexGridNorthWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Q));

        public static readonly InputAction HexGridNorthEast = OneShot("hex_grid_north_east", ModStrings.Actions.HexGridNorthEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.E));

        public static readonly InputAction HexGridSouthWest = OneShot("hex_grid_south_west", ModStrings.Actions.HexGridSouthWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Z));

        public static readonly InputAction HexGridSouthEast = OneShot("hex_grid_south_east", ModStrings.Actions.HexGridSouthEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.C));

        /// <summary>The authored description of the battlefield layout, on the placement board and in
        /// combat alike. Ctrl+D because plain D is the hex boards' move east.</summary>
        public static readonly InputAction DescribeBattlefield = OneShot("describe_battlefield", ModStrings.Actions.DescribeBattlefield, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.D, ctrl: true));

        public static readonly InputAction HexGridFocusCenterTile = OneShot("hex_grid_focus_center_tile", ModStrings.Actions.HexGridFocusCenterTile, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Space, ctrl: true));

        public static readonly InputAction HexGridSkipWest = OneShot("hex_grid_skip_west", ModStrings.Actions.HexGridSkipWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.A, shift: true));

        public static readonly InputAction HexGridSkipEast = OneShot("hex_grid_skip_east", ModStrings.Actions.HexGridSkipEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.D, shift: true));

        public static readonly InputAction HexGridSkipNorthWest = OneShot("hex_grid_skip_north_west", ModStrings.Actions.HexGridSkipNorthWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Q, shift: true));

        public static readonly InputAction HexGridSkipNorthEast = OneShot("hex_grid_skip_north_east", ModStrings.Actions.HexGridSkipNorthEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.E, shift: true));

        public static readonly InputAction HexGridSkipSouthWest = OneShot("hex_grid_skip_south_west", ModStrings.Actions.HexGridSkipSouthWest, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Z, shift: true));

        public static readonly InputAction HexGridSkipSouthEast = OneShot("hex_grid_skip_south_east", ModStrings.Actions.HexGridSkipSouthEast, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.C, shift: true));

        public static readonly InputAction CombatInspect = OneShot("combat_inspect", ModStrings.Actions.CombatInspect, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.I));

        public static readonly InputAction CombatNextActingTroop = OneShot("combat_next_acting_troop", ModStrings.Actions.CombatNextActingTroop, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Comma));

        public static readonly InputAction CombatPreviousActingTroop = OneShot("combat_previous_acting_troop", ModStrings.Actions.CombatPreviousActingTroop, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Comma, shift: true));

        public static readonly InputAction CombatFocusActingTroop = OneShot("combat_focus_acting_troop", ModStrings.Actions.CombatFocusActingTroop, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Space));

        public static readonly InputAction CombatNextEnemyTroop = OneShot("combat_next_enemy_troop", ModStrings.Actions.CombatNextEnemyTroop, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Period));

        public static readonly InputAction CombatPreviousEnemyTroop = OneShot("combat_previous_enemy_troop", ModStrings.Actions.CombatPreviousEnemyTroop, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.Period, shift: true));

        public static readonly InputAction CombatFocusTimeline = OneShot("combat_focus_timeline", ModStrings.Actions.CombatFocusTimeline, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.T));

        public static readonly InputAction ReadThreat = OneShot("read_threat", ModStrings.Actions.ReadThreat, InputClaimScope.FocusedWidget)
            .AddBinding(new KeyboardBinding(Key.S));

        /// <summary>
        /// The game's own quick split, Ctrl+1 to Ctrl+0 (<c>InputActions.Adventure.SplitTroopSize1</c>
        /// to <c>SplitTroopSize10</c>), which splits that many off the troop the POINTER is over into
        /// the first free slot. The mod claims a chord only on a troop row of a graph screen and drives
        /// the game's own handler with that row as the hovered entry (<see cref="UI.TroopHudRows"/>);
        /// everywhere else the key stays the game's. The map's bookmark chords are the same physical
        /// keys but scoped to the focused map grid, so the two never both answer.
        /// </summary>
        public static readonly InputAction[] TroopSplits = CreateTroopSplitActions();

        private static InputAction[] CreateTroopSplitActions()
        {
            InputAction[] actions = new InputAction[DigitKeys.Length];
            for (int i = 0; i < DigitKeys.Length; i++)
            {
                int size = i + 1;
                actions[i] = new InputAction(
                        "troop_split_" + size,
                        () => ModText.Plural(ModStrings.Actions.TroopSplit, size, size),
                        InputClaimScope.Screen)
                    .AddBinding(new KeyboardBinding(DigitKeys[i], ctrl: true));
            }

            return actions;
        }

        /// <summary>How many troops the quick-split action <paramref name="actionKey"/> splits off, or
        /// zero when it is not one of them.</summary>
        public static int TroopSplitSize(string actionKey)
        {
            for (int i = 0; i < TroopSplits.Length; i++)
            {
                if (TroopSplits[i].Key == actionKey)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        public static readonly InputAction[] SaveBookmarks =
            CreateBookmarkActions("save_bookmark", ModStrings.Actions.SaveBookmark, ctrl: false, shift: true, alt: false);

        public static readonly InputAction[] JumpToBookmarks =
            CreateBookmarkActions("jump_to_bookmark", ModStrings.Actions.JumpToBookmark, ctrl: true, shift: false, alt: false);

        public static readonly InputAction[] SpeakBookmarkDirections =
            CreateBookmarkActions("speak_bookmark_direction", ModStrings.Actions.SpeakBookmarkDirection, ctrl: false, shift: false, alt: true);

        public static readonly InputAction[] ToggleBookmarkBeacons =
            CreateBookmarkActions("toggle_bookmark_beacon", ModStrings.Actions.ToggleBookmarkBeacon, ctrl: true, shift: true, alt: false);

        public static readonly InputAction[] NON_GLOBAL_ACTIONS = BuildNonGlobalActions();

        private static InputAction OneShot(string key, ModString label, InputClaimScope claimScope)
        {
            return new InputAction(key, () => ModText.Get(label), claimScope);
        }

        /// <summary>
        /// The label names the numbered slot the key walks, which is fixed: what
        /// the player put in that slot can change, but which slot the key
        /// answers for never does.
        /// </summary>
        private static InputAction CustomEntry(string key, ModString label, int slotNumber, Key boundKey, bool shift, bool ctrl = false)
        {
            return new InputAction(
                    key,
                    () => ModText.Get(label, slotNumber),
                    InputClaimScope.FocusedWidget)
                .AddBinding(new KeyboardBinding(boundKey, ctrl: ctrl, shift: shift));
        }

        private static InputAction CustomMember(string key, ModString label, int slotNumber, Key boundKey, bool shift)
        {
            return new InputAction(
                    key,
                    () => ModText.Get(label, slotNumber),
                    InputClaimScope.FocusedWidget)
                .AddBinding(new KeyboardBinding(boundKey, shift: shift, alt: true));
        }

        /// <summary>Ten actions, one per bookmark slot. The label names the slot the key answers
        /// for, so it takes the slot number as a placeholder rather than being assembled from an
        /// English prefix.</summary>
        private static InputAction[] CreateBookmarkActions(string keyPrefix, ModString label, bool ctrl, bool shift, bool alt)
        {
            InputAction[] actions = new InputAction[AdventureBookmarkSlots.All.Length];
            for (int i = 0; i < AdventureBookmarkSlots.All.Length; i++)
            {
                string slot = AdventureBookmarkSlots.All[i];
                actions[i] = new InputAction(
                        keyPrefix + "_" + slot,
                        () => ModText.Get(label, slot),
                        InputClaimScope.FocusedWidget)
                    .AddBinding(new KeyboardBinding(DigitKeys[i], ctrl, shift, alt));
            }

            return actions;
        }

        /// <summary>The action a dev-server caller named, or null. NON_GLOBAL_ACTIONS already
        /// carries the bookmark arrays, so these two arrays are the whole vocabulary.</summary>
        public static InputAction FindByKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            InputAction found = FindByKey(GLOBAL_ACTIONS, key);
            return found ?? FindByKey(NON_GLOBAL_ACTIONS, key);
        }

        /// <summary>Every action key, comma separated - what a caller who named an action we do not
        /// have is told it could have said instead.</summary>
        public static string AllKeys()
        {
            List<string> keys = new List<string>(GLOBAL_ACTIONS.Length + NON_GLOBAL_ACTIONS.Length);
            AddKeys(keys, GLOBAL_ACTIONS);
            AddKeys(keys, NON_GLOBAL_ACTIONS);
            return string.Join(", ", keys.ToArray());
        }

        private static InputAction FindByKey(InputAction[] actions, string key)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                InputAction action = actions[i];
                if (action != null && action.Key == key)
                {
                    return action;
                }
            }

            return null;
        }

        private static void AddKeys(List<string> keys, InputAction[] actions)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                if (actions[i] != null)
                {
                    keys.Add(actions[i].Key);
                }
            }
        }

        private static InputAction[] BuildNonGlobalActions()
        {
            List<InputAction> actions = new List<InputAction>
            {
                MapMoveNorth,
                MapMoveSouth,
                MapMoveWest,
                MapMoveEast,
                MapSkipNorth,
                MapSkipSouth,
                MapSkipWest,
                MapSkipEast,
                NextWielder,
                NextSettlement,
                SummarizeReachableEntities,
                DescribePosition,
                SonarSweep,
                PingTile,
                JumpToPing,
                FocusHudTroops,
                FocusHudResources,
                FocusHudObjectives,
                FocusHudNotifications,
                ScannerSearch,
                ScannerPreviousCategory,
                ScannerNextCategory,
                ScannerPreviousSubcategory,
                ScannerNextSubcategory,
                ScannerPreviousItem,
                ScannerNextItem,
                ScannerPreviousInstance,
                ScannerNextInstance,
                ScannerJumpToResult,
                ScannerJumpToResultAlternate,
                ScannerSpeakDistanceAndDirection,
                ScannerReturnFromJump,
                ScannerLookAround,
                ScannerIncreaseLookAroundRadius,
                ScannerDecreaseLookAroundRadius,
                ScannerNextCustomEntryComma,
                ScannerPreviousCustomEntryComma,
                ScannerNextCustomEntryPeriod,
                ScannerPreviousCustomEntryPeriod,
                ScannerNextCustomEntrySlash,
                ScannerPreviousCustomEntrySlash,
                ScannerNextCustomMemberComma,
                ScannerPreviousCustomMemberComma,
                ScannerNextCustomMemberPeriod,
                ScannerPreviousCustomMemberPeriod,
                ScannerNextCustomMemberSlash,
                ScannerPreviousCustomMemberSlash,
                HexGridWest,
                HexGridEast,
                HexGridNorthWest,
                HexGridNorthEast,
                HexGridSouthWest,
                HexGridSouthEast,
                HexGridFocusCenterTile,
                DescribeBattlefield,
                HexGridSkipWest,
                HexGridSkipEast,
                HexGridSkipNorthWest,
                HexGridSkipNorthEast,
                HexGridSkipSouthWest,
                HexGridSkipSouthEast,
                CombatInspect,
                CombatNextActingTroop,
                CombatPreviousActingTroop,
                CombatFocusActingTroop,
                CombatNextEnemyTroop,
                CombatPreviousEnemyTroop,
                CombatFocusTimeline,
                ReadThreat,
                UiUp,
                UiDown,
                UiLeft,
                UiRight,
                UiCoarseDecrease,
                UiCoarseIncrease,
                UiNext,
                UiPrev,
                UiHome,
                UiEnd,
                UiRegionPrev,
                UiRegionNext,
                UiFirstColumn,
                UiLastColumn,
                UiFirstRow,
                UiLastRow,
                UiLeftClick,
                UiClearSearch,
                UiRightClick,
                UiCarry,
                UiBack
            };

            actions.AddRange(TroopSplits);
            actions.AddRange(SaveBookmarks);
            actions.AddRange(JumpToBookmarks);
            actions.AddRange(SpeakBookmarkDirections);
            actions.AddRange(ToggleBookmarkBeacons);
            return actions.ToArray();
        }
    }
}
