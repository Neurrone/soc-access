using System;
using System.Collections.Generic;
using Lavapotion.Utilities;
using SongsOfConquest.Client;
using SongsOfConquest.Client.InputManagement;
using SongsOfConquest.Client.UI;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Bookmarks;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Localization;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.Speech;
using SongsOfConquestAccess.Speech.Spatial;
using UnityEngine;

namespace SongsOfConquestAccess.UI
{
    /// <summary>
    /// The adventure map's TILE CURSOR - the cursor of a mode whose cursor is not the focus cursor
    /// (<c>ui-graph-plan.md</c> phase E). <see cref="AdventureMapScreen"/> declares ONE node for the
    /// whole map and hands this class every key that belongs to the map: the moves, the skips, the
    /// scanner, the bookmarks, the beacons and the sonar sweep. Because the node's identity never
    /// changes as the cursor walks, the navigator has nothing of its own to announce, so a landing
    /// here asks it for the node's readout again (<see cref="GraphNavigator.ReannounceFocused"/>,
    /// wired in as <c>readTile</c>) rather than saying the tile itself: the label alone said from
    /// here would leave out the map node's tooltip and its usage hints.
    ///
    /// Queued rather than interrupting, which is what the widget engine's focus commit did
    /// (<c>UIManager.Update</c> spoke with <c>interrupt: false</c>): the input router has already
    /// silenced the reader for the claimed key, and a skip's "Skipped 3 tiles" is said before the
    /// tile it landed on, which an interrupting landing would cut off.
    /// </summary>
    public sealed class AdventureMapGrid
    {
        private const int MinimumLookAroundRadius = 5;
        private const int DefaultLookAroundRadius = MinimumLookAroundRadius;
        private const int MaximumLookAroundRadius = 30;
        private const int LookAroundRadiusStep = 5;

        private readonly AdventureMapAdapter _adapter;
        private Vector2Int _cursorTile;
        private readonly ScannerController _scanner;
        private readonly AdventureBookmarkManager _bookmarks;
        private readonly AdventureBeaconAudio _beacons;
        private readonly ScannerJumpAnchor _jumpAnchor = new ScannerJumpAnchor();
        private int _lookAroundRadius = DefaultLookAroundRadius;

        // Whether the camera has been brought to the tile this grid started on. A grid built over
        // a returning map (a manual battle reloads the adventure scene) starts its cursor on a tile
        // nothing has shown: a player with no living wielder keeps the tile they stood on, and the
        // reloaded camera starts elsewhere, so Backslash there found the tile off screen ("Could
        // not target tile", multiplayer-plan.md B8 run). Brought on the first time the map is
        // focused, when the game has placed its own camera.
        private bool _cameraBrought;

        // The height the cursor's tile is said against: the elevation of the tile the cursor stood
        // on before it was last relocated, so a move or a jump says the height only where it changed.
        // Null until the first relocation and again whenever the map node takes the focus from
        // elsewhere, so a landing on the map re-reads the tile with its height in full.
        private byte? _elevationReference;

        // The tile whose sounds last played. A landing on the tile the cursor already stood on (the
        // map refocused under it, a wielder arriving) is not a step, so it plays nothing; a landing
        // on the map from elsewhere forgets it, as it forgets the height.
        private Vector2Int? _soundedTile;

        // The last frame the screen's build found the map node focused (NoteMapFocus).
        private int _mapFocusedFrame = -2;

        // How a landing is read out: the screen hands the readout to the navigator, which composes
        // the map node exactly as it composes a landing on it from the HUD. Never speech of this
        // class's own - see ReadTile.
        private readonly Action _readTile;

        public AdventureMapGrid(AdventureMapAdapter adapter, Action readTile)
            : this(adapter, readTile, null)
        {
        }

        /// <summary>A grid whose cursor may start on <paramref name="kept"/>, the tile the player's
        /// previous grid stood on (<see cref="AdventureMapAdapter.GetInitialTile(Vector2Int?)"/>).</summary>
        public AdventureMapGrid(AdventureMapAdapter adapter, Action readTile, Vector2Int? kept)
        {
            _adapter = adapter;
            _readTile = readTile;
            _cursorTile = adapter != null ? adapter.GetInitialTile(kept) : Vector2Int.zero;
            _bookmarks = new AdventureBookmarkManager(new AdventureBookmarkStore());
            _beacons = new AdventureBeaconAudio();
            HydrateBookmarks();
            RearmBeacons();
            _scanner = new ScannerController(
                origin => ApplyClusters(
                    ScannerCustomCategorySynthesizer.ApplyFromSettings(
                        _adapter != null ? _adapter.BuildScannerSnapshot(origin) : null,
                        result => _adapter.IsReachableThisTurn(result))),
                () => _cursorTile,
                (result, cursorHint) => _adapter != null
                    ? _adapter.TryRefreshScannerResult(result, cursorHint)
                    : ScannerResultRefresh.Invalid,
                JumpToScannerResult,
                (result, directions, index, count, includeItemName) =>
                {
                    // The game composes the tooltip this comes from, so it is asked only for a
                    // result being read, not for every result in a snapshot.
                    result.GuardedLabel = _adapter.GetGuardedLabel(result);
                    return new AdventureScannerSpeechContext(
                        result,
                        _adapter.GetTile(result.Position),
                        CursorElevation(),
                        directions,
                        index,
                        count,
                        includeItemName);
                },
                ScannerDirectionMode.Square,
                _adapter,
                ApplyClusters);
        }

        /// <summary>The height of the tile under the cursor, the scanner's origin, which a result's
        /// height is said against.</summary>
        private byte CursorElevation()
        {
            AdventureMapTile tile = _adapter != null ? _adapter.GetTile(_cursorTile) : null;
            return tile != null ? tile.Elevation : (byte)0;
        }

        /// <summary>The Clusters subcategories (clusters-plan.md), on a key press only: the scanner's
        /// snapshot and the look-around sweep's.</summary>
        private ScannerSnapshot ApplyClusters(ScannerSnapshot snapshot)
        {
            return ScannerClusterSynthesizer.Apply(
                snapshot,
                _adapter != null ? _adapter.CreateClusterFacts() : null,
                SocAccessMod.Instance?.ForPlayer<ScannerClusterMemory>());
        }

        public string GetLabel()
        {
            return Describe(_adapter != null ? _adapter.GetTile(_cursorTile) : null, _elevationReference);
        }

        /// <summary>The tile as it is said, its height against <paramref name="elevationReference"/>
        /// (<see cref="ElevationReference"/>). Apart here so a caller holding a tile it has already
        /// read - the screen's cached cursor tile - words it exactly as a landing does.</summary>
        public static string Describe(AdventureMapTile tile, byte? elevationReference)
        {
            return new AdventureMapTileSpeechFormatter().DescribeTile(tile, elevationReference);
        }

        /// <summary>The height the cursor's tile is said against, null for "say it whatever it is".</summary>
        public byte? ElevationReference
        {
            get { return _elevationReference; }
        }

        /// <summary>Told by the screen's build, every frame, whether the map node holds the focus.
        /// Focus anywhere else (a HUD stop), or a build that finds it focused when the frame before
        /// built nothing (a dialog over the map has closed), means the next readout is a landing on
        /// the map from elsewhere, which re-reads the tile where it stands: its height is said in
        /// full. A step inside the map keeps the focus throughout, so it keeps the height it is said
        /// against.</summary>
        public void NoteMapFocus(bool focused)
        {
            if (!focused)
            {
                _elevationReference = null;
                _soundedTile = null;
                return;
            }

            int frame = Time.frameCount;
            if (_mapFocusedFrame != frame && _mapFocusedFrame != frame - 1)
            {
                _elevationReference = null;
                _soundedTile = null;
            }

            _mapFocusedFrame = frame;
        }

        public Tooltip GetTooltip()
        {
            return _adapter != null ? _adapter.GetTooltip(_cursorTile) : null;
        }

        public Vector2Int CursorTile
        {
            get { return _cursorTile; }
        }

        /// <summary>
        /// The keys the tile cursor owns, which is exactly what the screen answers
        /// <c>GraphScreen.ModeClaims</c> with while the map node is focused. The two CLICKS are not
        /// here: Enter and Backslash are the map node's own activation and contextual command, so
        /// they reach the tile through the graph rather than through this set.
        /// </summary>
        public bool ClaimsAction(string actionKey)
        {
            return actionKey == AccessibilityActions.MapMoveNorth.Key
                || actionKey == AccessibilityActions.MapMoveSouth.Key
                || actionKey == AccessibilityActions.MapMoveWest.Key
                || actionKey == AccessibilityActions.MapMoveEast.Key
                || actionKey == AccessibilityActions.MapSkipNorth.Key
                || actionKey == AccessibilityActions.MapSkipSouth.Key
                || actionKey == AccessibilityActions.MapSkipWest.Key
                || actionKey == AccessibilityActions.MapSkipEast.Key
                || actionKey == AccessibilityActions.NextWielder.Key
                || actionKey == AccessibilityActions.NextSettlement.Key
                || actionKey == AccessibilityActions.SummarizeReachableEntities.Key
                || actionKey == AccessibilityActions.DescribePosition.Key
                || actionKey == AccessibilityActions.SonarSweep.Key
                || (IsPingAction(actionKey) && _adapter != null && _adapter.CanPing)
                || IsBookmarkAction(actionKey)
                || IsBeaconAction(actionKey)
                || IsScannerAction(actionKey);
        }

        public bool HandleAction(InputAction action)
        {
            if (action == null || _adapter == null)
            {
                return false;
            }

            if (HandleScannerAction(action))
            {
                return true;
            }

            if (HandleBookmarkAction(action))
            {
                return true;
            }

            if (action.Key == AccessibilityActions.MapMoveNorth.Key)
            {
                return Move(0, 1);
            }

            if (action.Key == AccessibilityActions.MapSkipNorth.Key)
            {
                return SkipMove(0, 1);
            }

            if (action.Key == AccessibilityActions.MapMoveSouth.Key)
            {
                return Move(0, -1);
            }

            if (action.Key == AccessibilityActions.MapSkipSouth.Key)
            {
                return SkipMove(0, -1);
            }

            if (action.Key == AccessibilityActions.MapMoveWest.Key)
            {
                return Move(-1, 0);
            }

            if (action.Key == AccessibilityActions.MapSkipWest.Key)
            {
                return SkipMove(-1, 0);
            }

            if (action.Key == AccessibilityActions.MapMoveEast.Key)
            {
                return Move(1, 0);
            }

            if (action.Key == AccessibilityActions.MapSkipEast.Key)
            {
                return SkipMove(1, 0);
            }

            if (action.Key == AccessibilityActions.NextWielder.Key)
            {
                return _adapter.TrySelectNextWielder();
            }

            if (action.Key == AccessibilityActions.NextSettlement.Key)
            {
                return _adapter.TrySelectNextSettlement();
            }

            if (action.Key == AccessibilityActions.SummarizeReachableEntities.Key)
            {
                return SpeakReachableEntities();
            }

            if (action.Key == AccessibilityActions.DescribePosition.Key)
            {
                return SpeakPosition();
            }

            if (action.Key == AccessibilityActions.SonarSweep.Key)
            {
                return PlaySonarSweep();
            }

            if (action.Key == AccessibilityActions.PingTile.Key)
            {
                return _adapter.Ping(_cursorTile);
            }

            if (action.Key == AccessibilityActions.JumpToPing.Key)
            {
                return JumpToPing();
            }

            return false;
        }

        /// <summary>Draw the game's own highlight on the tile the cursor is standing on - what the
        /// screen does when the map node takes the focus.</summary>
        public void ShowOverlay()
        {
            if (!_cameraBrought)
            {
                _cameraBrought = true;
                _adapter?.EnsureTileInView(_cursorTile);
            }

            _adapter?.SetFocusedTileOverlay(_cursorTile);
        }

        /// <summary>Take the highlight off again: the focus has gone to a HUD stop or off the
        /// screen.</summary>
        public void HideOverlay()
        {
            _adapter?.ClearFocusedTileOverlay();
        }

        public void SetBeaconAudible(bool isAudible)
        {
            _beacons.SetAudible(isAudible, _cursorTile);
        }

        public void DisposeAudio()
        {
            SweepPlayer.Cancel();
            _beacons.Dispose();
        }

        /// <summary>Put the cursor on a tile and read it, as a move does.</summary>
        public bool FocusTile(Vector2Int tile)
        {
            return FocusTile(tile, announce: true);
        }

        /// <summary>Put the cursor on a tile without a word and without a cue - the player is
        /// somewhere else and the map moved under them.</summary>
        public bool FocusTileSilently(Vector2Int tile)
        {
            return FocusTile(tile, announce: false);
        }

        private bool FocusTile(Vector2Int tile, bool announce)
        {
            if (_adapter == null)
            {
                return false;
            }

            Relocate(tile);
            Land(announce);
            return true;
        }

        /// <summary>Put the cursor on another tile, remembering the height of the one it left: the
        /// landing says and sounds the new tile's height only where it differs.</summary>
        private void Relocate(Vector2Int tile)
        {
            AdventureMapTile left = _adapter.GetTile(_cursorTile);
            _elevationReference = left != null ? left.Elevation : (byte)0;
            // A move, sounded or silent, means the tile last sounded is no longer under the cursor:
            // a step back onto it sounds again.
            if (tile != _cursorTile)
            {
                _soundedTile = null;
            }

            _cursorTile = tile;
        }

        /// <summary>What every landing does: the highlight, the beacon listener, and - where the
        /// player went there themselves - the tile read out with its cues.</summary>
        private void Land(bool announce)
        {
            // A sweep describes the tile it was fired from and can run for a second or more, so a
            // cursor that has moved on leaves a schedule that is pinging somewhere the player is not.
            SweepPlayer.Cancel();
            _adapter.SetFocusedTileOverlay(_cursorTile);
            _beacons.UpdateListener(_cursorTile);
            if (!announce)
            {
                return;
            }

            ReadTile();
            PlayTileCues();
        }

        /// <summary>
        /// The tile the cursor now stands on, read out - by the NAVIGATOR, deliberately, because the
        /// map node's tooltip and its usage hints are only read where a landing is composed. The
        /// label said from here instead would be the whole readout the player got.
        ///
        /// Called after whatever the same keypress has already said (a skip's "Skipped 3 tiles"),
        /// so the order the player hears is unchanged: the readout is queued behind it rather than
        /// interrupting, exactly as before.
        /// </summary>
        private void ReadTile()
        {
            if (_readTile != null)
            {
                _readTile();
            }
        }

        private void PlayTileCues()
        {
            if (_soundedTile == _cursorTile)
            {
                return;
            }

            _soundedTile = _cursorTile;
            PlayTileCuesFor(_cursorTile, 0f, 1f, 0f, _elevationReference);
        }

        /// <summary>The tile's cues, gliding up or down where its height differs from
        /// <paramref name="elevationReference"/> (never, when that is null).</summary>
        private void PlayTileCuesFor(Vector2Int point, float panOffset, float gainScale, float semitoneOffset, byte? elevationReference)
        {
            if (_adapter == null)
            {
                return;
            }

            CueLibrary.PlayCues(
                TileCueSelector.ForAdventureTile(_adapter.GetTile(point), elevationReference),
                panOffset,
                gainScale,
                semitoneOffset);
        }

        /// <summary>The scanner beep, panned and pitched toward the result; out of range plays
        /// nothing. The result's speech says what it is, so the beep only says where.</summary>
        private void PlayScannerBeep(Vector2Int origin, ScannerResult result)
        {
            float pan;
            float semitones;
            float gainScale;
            if (!DirectionalCueMath.TryCompute(origin, result.Position, CueGridGeometry.Square, out pan, out semitones, out gainScale))
            {
                return;
            }

            CueLibrary.PlayCue(CueLibrary.ScannerBeep, semitones, 0f, pan, gainScale, 0);
        }

        /// <summary>Pings every scanner-visible entity within the look-around radius, west to east.
        /// Speech is untouched, and an empty sweep is silent because silence is the accurate answer.</summary>
        private bool PlaySonarSweep()
        {
            ScannerSnapshot lookAround = ScannerLookAround.Build(
                _adapter.BuildScannerSnapshot(_cursorTile),
                _cursorTile,
                _lookAroundRadius);
            SweepPlayer.Start(
                SweepSelector.ForLookAround(lookAround, point => _adapter.GetTile(point)),
                _cursorTile,
                CueGridGeometry.Square);
            return true;
        }

        private bool Move(int xDelta, int yDelta)
        {
            Vector2Int nextTile = _adapter.Move(_cursorTile, xDelta, yDelta);
            if (nextTile == _cursorTile)
            {
                CueLibrary.PlayCue(CueLibrary.MoveDenied);
                return true;
            }

            Relocate(nextTile);
            _adapter.EnsureTileInView(_cursorTile);
            Land(announce: true);
            return true;
        }

        private bool SkipMove(int xDelta, int yDelta)
        {
            HydrateBookmarks();
            // Asked once for the whole sweep rather than per tile: a skip walks a whole row, and
            // with road directions turned off no tile is ever asked to work its forks out.
            bool stopsAtRoadForks = ModSettings.GetAnnouncementElementEnabled(
                AdventureMapAnnouncementDefinitions.Tile,
                AdventureMapAnnouncementDefinitions.RoadDirectionsElement);
            TileSkipResult result = TileSkipNavigator.FindTarget(
                _cursorTile,
                point => new Vector2Int(point.x + xDelta, point.y + yDelta),
                point => _adapter != null && _adapter.IsValidMapTile(point),
                point => AdventureTileSkipSignature.FromTile(_adapter.GetTile(point), HasBookmark(point), stopsAtRoadForks));
            if (result.Target == _cursorTile)
            {
                CueLibrary.PlayCue(CueLibrary.MoveDenied);
                return true;
            }

            TileSkipNavigator.SpeakSkipped(result.SkippedCount);
            Relocate(result.Target);
            _adapter.EnsureTileInView(_cursorTile);
            Land(announce: true);
            return true;
        }

        private bool JumpToScannerResult(Vector2Int point)
        {
            if (_adapter == null)
            {
                return false;
            }

            if (point == _cursorTile)
            {
                SpeakHere();
                return true;
            }

            _jumpAnchor.Remember(_cursorTile);
            Relocate(point);
            _adapter.MoveCameraToTile(_cursorTile);
            Land(announce: true);
            return true;
        }

        private bool JumpToBookmark(Vector2Int point)
        {
            if (_adapter == null || !_adapter.IsValidMapTile(point))
            {
                return false;
            }

            if (point == _cursorTile)
            {
                SpeakHere();
                return true;
            }

            _jumpAnchor.Remember(_cursorTile);
            Relocate(point);
            _adapter.MoveCameraToTile(_cursorTile);
            Land(announce: true);
            return true;
        }

        /// <summary>Ctrl+G: the cursor to the last ping heard, remembered for Backspace as a bookmark
        /// jump is. What the player hears of their own pings is the game's echo of them
        /// (<see cref="MapPingEvent"/>), so G itself says nothing. With no ping heard the cursor
        /// stays and nothing is said (owner decision, multiplayer-plan.md B3).</summary>
        private bool JumpToPing()
        {
            Vector2Int? ping = _adapter.LastPingTile;
            if (ping.HasValue)
            {
                JumpToBookmark(ping.Value);
            }

            return true;
        }

        private static bool IsPingAction(string actionKey)
        {
            return actionKey == AccessibilityActions.PingTile.Key
                || actionKey == AccessibilityActions.JumpToPing.Key;
        }

        private bool HandleScannerAction(InputAction action)
        {
            if (action.Key == AccessibilityActions.ScannerSearch.Key)
            {
                return OpenScannerSearch();
            }

            if (action.Key == AccessibilityActions.ScannerPreviousCategory.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveCategory(-1));
            }

            if (action.Key == AccessibilityActions.ScannerNextCategory.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveCategory(1));
            }

            if (action.Key == AccessibilityActions.ScannerPreviousSubcategory.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveSubcategory(-1));
            }

            if (action.Key == AccessibilityActions.ScannerNextSubcategory.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveSubcategory(1));
            }

            if (action.Key == AccessibilityActions.ScannerPreviousItem.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveItem(-1));
            }

            if (action.Key == AccessibilityActions.ScannerNextItem.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveItem(1));
            }

            if (action.Key == AccessibilityActions.ScannerPreviousInstance.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveInstance(-1));
            }

            if (action.Key == AccessibilityActions.ScannerNextInstance.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteMoveInstance(1));
            }

            if (action.Key == AccessibilityActions.ScannerJumpToResult.Key
                || action.Key == AccessibilityActions.ScannerJumpToResultAlternate.Key)
            {
                return _scanner.JumpToCurrent();
            }

            if (action.Key == AccessibilityActions.ScannerSpeakDistanceAndDirection.Key)
            {
                return HandleScannerNavigationResult(_scanner.ExecuteSpeakDistanceAndDirection());
            }

            if (action.Key == AccessibilityActions.ScannerReturnFromJump.Key)
            {
                return ReturnFromJump();
            }

            if (action.Key == AccessibilityActions.ScannerLookAround.Key)
            {
                return Sweep();
            }

            if (action.Key == AccessibilityActions.ScannerIncreaseLookAroundRadius.Key)
            {
                return ChangeLookAroundRadius(LookAroundRadiusStep);
            }

            if (action.Key == AccessibilityActions.ScannerDecreaseLookAroundRadius.Key)
            {
                return ChangeLookAroundRadius(-LookAroundRadiusStep);
            }

            int slot;
            int delta;
            if (TryGetCustomEntrySlot(action.Key, out slot, out delta))
            {
                return MoveCustomCategoryEntry(slot, delta, members: false);
            }

            if (TryGetCustomMemberSlot(action.Key, out slot, out delta))
            {
                return MoveCustomCategoryEntry(slot, delta, members: true);
            }

            return false;
        }

        /// <summary>
        /// Steps the custom category in the slot this key walks, from cluster to
        /// cluster, or through the members of the cluster it is on. An empty slot
        /// says so rather than falling silent, because a dead keypress reads as
        /// the mod having missed it.
        /// </summary>
        private bool MoveCustomCategoryEntry(int slot, int delta, bool members)
        {
            if (ModSettings.GetScannerCustomCategory(ScannerTaxonomyKeys.Adventure, slot) == null)
            {
                SpeechPipeline.Output(new SpeechRequest(
                    ModText.Get(ModStrings.Scanner.CustomCategoryEmpty, slot + 1),
                    interrupt: false));
                return true;
            }

            string categoryKey = ScannerCustomCategorySynthesizer.CategoryKeyFor(slot);
            return HandleScannerNavigationResult(members
                ? _scanner.ExecuteMoveCustomCategoryMember(categoryKey, delta)
                : _scanner.ExecuteMoveCustomCategoryEntry(categoryKey, delta));
        }

        /// <summary>Alt with comma, period or slash steps through the members of the cluster that
        /// slot's walk is on; Shift backwards.</summary>
        private static bool TryGetCustomMemberSlot(string actionKey, out int slot, out int delta)
        {
            InputAction[] next =
            {
                AccessibilityActions.ScannerNextCustomMemberComma,
                AccessibilityActions.ScannerNextCustomMemberPeriod,
                AccessibilityActions.ScannerNextCustomMemberSlash
            };
            InputAction[] previous =
            {
                AccessibilityActions.ScannerPreviousCustomMemberComma,
                AccessibilityActions.ScannerPreviousCustomMemberPeriod,
                AccessibilityActions.ScannerPreviousCustomMemberSlash
            };
            for (int i = 0; i < next.Length; i++)
            {
                if (actionKey == next[i].Key || actionKey == previous[i].Key)
                {
                    slot = i;
                    delta = actionKey == next[i].Key ? 1 : -1;
                    return true;
                }
            }

            slot = -1;
            delta = 0;
            return false;
        }

        /// <summary>Comma walks slot 1, period slot 2 and slash slot 3; Shift
        /// walks each of them backwards.</summary>
        private static bool TryGetCustomEntrySlot(string actionKey, out int slot, out int delta)
        {
            if (actionKey == AccessibilityActions.ScannerNextCustomEntryComma.Key)
            {
                slot = 0;
                delta = 1;
                return true;
            }

            if (actionKey == AccessibilityActions.ScannerPreviousCustomEntryComma.Key)
            {
                slot = 0;
                delta = -1;
                return true;
            }

            if (actionKey == AccessibilityActions.ScannerNextCustomEntryPeriod.Key)
            {
                slot = 1;
                delta = 1;
                return true;
            }

            if (actionKey == AccessibilityActions.ScannerPreviousCustomEntryPeriod.Key)
            {
                slot = 1;
                delta = -1;
                return true;
            }

            if (actionKey == AccessibilityActions.ScannerNextCustomEntrySlash.Key)
            {
                slot = 2;
                delta = 1;
                return true;
            }

            if (actionKey == AccessibilityActions.ScannerPreviousCustomEntrySlash.Key)
            {
                slot = 2;
                delta = -1;
                return true;
            }

            slot = -1;
            delta = 0;
            return false;
        }

        private bool ReturnFromJump()
        {
            Vector2Int anchor;
            if (!_jumpAnchor.TryTake(out anchor) || _adapter == null || !_adapter.IsValidMapTile(anchor))
            {
                CueLibrary.PlayCue(CueLibrary.MoveDenied);
                SpeechPipeline.Output(new SpeechRequest(
                    ModText.Get(ModStrings.Scanner.NoTileToReturnTo),
                    interrupt: false));
                return true;
            }

            Relocate(anchor);
            _adapter.MoveCameraToTile(_cursorTile);
            Land(announce: true);
            return true;
        }

        /// <summary>The look-around sweep: every cluster within the radius, clockwise from north, one
        /// line each, from where it lies; the first also sounds its tile, as a landing does. A key
        /// cuts off the rest.</summary>
        private bool Sweep()
        {
            List<ScannerCommandResult> lines = _scanner.ExecuteSweep(_lookAroundRadius);
            ScannerCommandResult first = lines.Count > 0 ? lines[0] : null;
            if (first == null || first.Status != ScannerCommandStatus.Result || first.Result == null)
            {
                return HandleScannerNavigationResult(first);
            }

            PlayScannerBeep(first.Origin, first.Result);
            _scanner.OutputInTurn(lines, line => Placement(line.Origin, line.Result.Position));
            return true;
        }

        private bool ChangeLookAroundRadius(int delta)
        {
            int next = _lookAroundRadius + delta;
            if (next < MinimumLookAroundRadius || next > MaximumLookAroundRadius)
            {
                return true;
            }

            _lookAroundRadius = next;
            SpeechPipeline.Output(new SpeechRequest(
                ModText.Get(ModStrings.Scanner.LookAroundRadius, _lookAroundRadius),
                interrupt: false));
            return true;
        }

        private bool HandleBookmarkAction(InputAction action)
        {
            string slot;
            if (TryGetBookmarkSlot(action, AccessibilityActions.ToggleBookmarkBeacons, out slot))
            {
                HydrateBookmarks();
                Vector2Int point;
                if (!_bookmarks.TryGet(slot, out point) || _adapter == null || !_adapter.IsValidMapTile(point))
                {
                    SpeakNoBookmark();
                    return true;
                }

                bool activated = _beacons.Toggle(slot, point, _cursorTile);
                Arming?.Remember(slot, activated);
                ModString message = activated
                    ? ModStrings.Bookmarks.BeaconActivated
                    : ModStrings.Bookmarks.BeaconDeactivated;
                SpeechPipeline.Output(new SpeechRequest(ModText.Get(message, slot), interrupt: false));
                return true;
            }

            if (TryGetBookmarkSlot(action, AccessibilityActions.SaveBookmarks, out slot))
            {
                HydrateBookmarks();
                SpeechPipeline.Output(new SpeechRequest(_bookmarks.Save(slot, _cursorTile), interrupt: false));
                if (_beacons.IsActive(slot))
                {
                    _beacons.Start(slot, _cursorTile, _cursorTile);
                }

                return true;
            }

            if (TryGetBookmarkSlot(action, AccessibilityActions.JumpToBookmarks, out slot))
            {
                HydrateBookmarks();
                Vector2Int point;
                if (!_bookmarks.TryGet(slot, out point) || !JumpToBookmark(point))
                {
                    SpeakNoBookmark();
                }

                return true;
            }

            if (TryGetBookmarkSlot(action, AccessibilityActions.SpeakBookmarkDirections, out slot))
            {
                HydrateBookmarks();
                Vector2Int point;
                if (!_bookmarks.TryGet(slot, out point) || _adapter == null || !_adapter.IsValidMapTile(point))
                {
                    SpeakNoBookmark();
                    return true;
                }

                string directions = ScannerSpeechUtility.FormatDirections(
                    ScannerDirectionUtility.BuildSquareDirections(_cursorTile, point));
                SpeechPipeline.Output(new SpeechRequest(directions, interrupt: false));
                return true;
            }

            return false;
        }

        private void HydrateBookmarks()
        {
            _bookmarks.EnsureLoaded(BookmarkIdentity());
        }

        /// <summary>Which bookmark storage this map's bookmarks - and the beacons armed over them -
        /// belong to: the game, and the team within it.</summary>
        private AdventureBookmarkGameIdentity BookmarkIdentity()
        {
            return _adapter != null ? _adapter.GetBookmarkGameIdentity() : null;
        }

        /// <summary>The team in control's armed beacons (a <see cref="PlayerScope{T}"/> entry), or null
        /// where no player is readable. This grid is one player's (<see cref="PlayerMapCursor"/>) and
        /// is only worked while that player holds the map, so the answer is always its own
        /// player's.</summary>
        private static AdventureBeaconArming Arming
        {
            get { return SocAccessMod.Instance?.ForPlayer<AdventureBeaconArming>(); }
        }

        /// <summary>
        /// Sound again every beacon the player has armed for the bookmarks now loaded
        /// (<see cref="AdventureBeaconArming"/>). The arming outlives this grid - a manual battle
        /// reloads the adventure scene and builds a new one - so a beacon the player never switched
        /// off comes back with the map rather than being silently forgotten.
        ///
        /// A slot whose bookmark has gone (a file replaced from the Mod options window) is disarmed
        /// here rather than left pointing at nothing. Nothing is played directly: <c>Start</c> honours
        /// the audible state the screen last set, so a map re-armed while the focus is elsewhere
        /// stays silent until the screen says otherwise.
        /// </summary>
        private void RearmBeacons()
        {
            AdventureBeaconArming arming = Arming;
            if (arming == null || _adapter == null)
            {
                return;
            }

            for (int i = 0; i < AdventureBookmarkSlots.All.Length; i++)
            {
                string slot = AdventureBookmarkSlots.All[i];
                if (!arming.IsArmed(slot))
                {
                    continue;
                }

                Vector2Int point;
                if (_bookmarks.TryGet(slot, out point) && _adapter.IsValidMapTile(point))
                {
                    _beacons.Start(slot, point, _cursorTile);
                }
                else
                {
                    arming.Remember(slot, false);
                }
            }
        }

        private static void SpeakNoBookmark()
        {
            SpeechPipeline.Output(new SpeechRequest(ModText.Get(ModStrings.Bookmarks.NoBookmark), interrupt: false));
        }

        /// <summary>
        /// A jump onto the tile the cursor already occupies moves nothing, so the
        /// tile announcement is dropped as a repeat of the one just spoken. Say
        /// where the player is rather than letting the key fall silent.
        /// </summary>
        private static void SpeakHere()
        {
            SpeechPipeline.Output(new SpeechRequest(ModText.Get(ModStrings.Spatial.Here), interrupt: false));
        }

        private bool OpenScannerSearch()
        {
            ISystemPopups systemPopups = _adapter != null ? _adapter.SystemPopups : null;
            if (systemPopups == null)
            {
                SocAccessMod.Instance?.LogWarning("Scanner search could not open because system popups are unavailable");
                return false;
            }

            string search = ModText.Get(ModStrings.Scanner.Search);
            string cancel = GameText.Get(_adapter.LocalizationHandler, "Common/Cancel", string.Empty);
            MessageDialogScreen.EditOnArrival = true;
            systemPopups
                .AskForInput(
                    search,
                    string.Empty,
                    search,
                    cancel,
                    null,
                    InputFieldContentType.Standard,
                    InputLevel.Popup)
                .Then((Action<AsyncResponse>)HandleScannerSearchResponse);
            return true;
        }

        private void HandleScannerSearchResponse(AsyncResponse response)
        {
            MessageDialogScreen.EditOnArrival = false;
            if (!response.Success)
            {
                return;
            }

            HandleScannerNavigationResult(_scanner.ExecuteSearch(response.Message));
        }

        private bool HandleScannerNavigationResult(ScannerCommandResult result)
        {
            if (result != null && result.Status == ScannerCommandStatus.Result && result.Wrapped)
            {
                NativeSoundUtility.PostEvent(WrapCue.Key);
            }

            if (result != null && result.Status == ScannerCommandStatus.Result && result.Result != null)
            {
                Vector2Int origin = result.HasOrigin ? result.Origin : _cursorTile;
                PlayScannerBeep(origin, result.Result);
                _scanner.Output(result, Placement(origin, result.Result.Position));
                return true;
            }

            _scanner.Output(result);
            return true;
        }

        /// <summary>Where a result lies from the scanner's origin, for the spatial voice: tiles east and
        /// north (rows rise northward), and the result's tile's elevation above the origin's. An
        /// unexplored tile reads elevation 0 (<see cref="AdventureMapAdapter.GetTile"/>), so nothing a
        /// sighted player cannot see is heard either.</summary>
        private SpatialPlacement Placement(Vector2Int origin, Vector2Int target)
        {
            int height = 0;
            if (_adapter != null && ModSettings.SpatialVoice)
            {
                AdventureMapTile from = _adapter.GetTile(origin);
                AdventureMapTile to = _adapter.GetTile(target);
                height = (to != null ? to.Elevation : 0) - (from != null ? from.Elevation : 0);
            }

            return new SpatialPlacement(target.x - origin.x, target.y - origin.y, height);
        }

        private bool SpeakPosition()
        {
            Vector2Int mapSize = _adapter.GetMapSize();
            SpeechPipeline.Output(new SpeechRequest(
                ModText.Get(ModStrings.Spatial.PositionAndMapSize, _cursorTile.x, _cursorTile.y, mapSize.x, mapSize.y),
                interrupt: false));
            return true;
        }

        private bool SpeakReachableEntities()
        {
            IReadOnlyList<ReachableAdventureEntity> entities = _adapter.GetReachableAdventureEntities();
            SpeechPipeline.Output(new SpeechRequest(ReachableAdventureEntitySummaryFormatter.Format(entities), interrupt: false));
            return true;
        }

        private bool HasBookmark(Vector2Int point)
        {
            Vector2Int bookmark;
            for (int i = 0; i < AdventureBookmarkSlots.All.Length; i++)
            {
                if (_bookmarks.TryGet(AdventureBookmarkSlots.All[i], out bookmark) && bookmark == point)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsScannerAction(string actionKey)
        {
            return actionKey == AccessibilityActions.ScannerSearch.Key
                || actionKey == AccessibilityActions.ScannerPreviousCategory.Key
                || actionKey == AccessibilityActions.ScannerNextCategory.Key
                || actionKey == AccessibilityActions.ScannerPreviousSubcategory.Key
                || actionKey == AccessibilityActions.ScannerNextSubcategory.Key
                || actionKey == AccessibilityActions.ScannerPreviousItem.Key
                || actionKey == AccessibilityActions.ScannerNextItem.Key
                || actionKey == AccessibilityActions.ScannerPreviousInstance.Key
                || actionKey == AccessibilityActions.ScannerNextInstance.Key
                || actionKey == AccessibilityActions.ScannerJumpToResult.Key
                || actionKey == AccessibilityActions.ScannerJumpToResultAlternate.Key
                || actionKey == AccessibilityActions.ScannerSpeakDistanceAndDirection.Key
                || actionKey == AccessibilityActions.ScannerReturnFromJump.Key
                || actionKey == AccessibilityActions.ScannerLookAround.Key
                || actionKey == AccessibilityActions.ScannerIncreaseLookAroundRadius.Key
                || actionKey == AccessibilityActions.ScannerDecreaseLookAroundRadius.Key
                || IsCustomEntryAction(actionKey);
        }

        private static bool IsCustomEntryAction(string actionKey)
        {
            int slot;
            int delta;
            return TryGetCustomEntrySlot(actionKey, out slot, out delta)
                || TryGetCustomMemberSlot(actionKey, out slot, out delta);
        }

        private static bool IsBookmarkAction(string actionKey)
        {
            return ContainsActionKey(AccessibilityActions.SaveBookmarks, actionKey)
                || ContainsActionKey(AccessibilityActions.JumpToBookmarks, actionKey)
                || ContainsActionKey(AccessibilityActions.SpeakBookmarkDirections, actionKey);
        }

        private static bool IsBeaconAction(string actionKey)
        {
            return ContainsActionKey(AccessibilityActions.ToggleBookmarkBeacons, actionKey);
        }

        private static bool TryGetBookmarkSlot(InputAction action, InputAction[] actions, out string slot)
        {
            slot = null;
            if (action == null || actions == null)
            {
                return false;
            }

            for (int i = 0; i < actions.Length && i < AdventureBookmarkSlots.All.Length; i++)
            {
                if (actions[i] != null && action.Key == actions[i].Key)
                {
                    slot = AdventureBookmarkSlots.All[i];
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsActionKey(InputAction[] actions, string actionKey)
        {
            if (actions == null || string.IsNullOrWhiteSpace(actionKey))
            {
                return false;
            }

            for (int i = 0; i < actions.Length; i++)
            {
                if (actions[i] != null && actions[i].Key == actionKey)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// ONE PLAYER'S TILE CURSOR, held in their <see cref="PlayerScope{T}"/>
    /// (adapter-lifetime-plan.md, Phase 7; owner decision 1 in multiplayer-plan.md): the grid -
    /// the cursor's tile, the scanner's position, the jump anchor, the look-around radius and the
    /// beacons sounding - and the adapter it was built over. Rebuilt when the slot is pointed at a
    /// DIFFERENT adventure and kept otherwise, so a dialog covering the map does not move the
    /// cursor: the map is only deactivated by the story gap and the loading screen, and it keeps
    /// its state across both. A hot-seat hand-over moves to the incoming player's cursor and
    /// handing back finds the first player's where they left it; another game disposes them all.
    /// </summary>
    [Scoped(ContextPart.Player)]
    public sealed class PlayerMapCursor : IDisposable
    {
        public AdventureMapGrid Grid;
        public AdventureMapAdapter Adapter;

        public void Dispose()
        {
            AdventureMapGrid grid = Grid;
            Grid = null;
            Adapter = null;
            if (grid != null)
            {
                grid.HideOverlay();
                grid.DisposeAudio();
            }
        }
    }
}
