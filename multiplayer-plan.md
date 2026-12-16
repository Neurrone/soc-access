# Multiplayer plan: online and hot-seat games, fully accessible

Written 2026-12-10. Replaces `hotseat-plan.md`, whose design survives here as Part A, item A3.

## Goal

A blind player can play a whole multiplayer game, hot-seat or online, without sighted help:
know whose turn it is and how long they have, hand control over, play battles against a human,
work with allies, recover when someone disconnects, and save and resume the game.

## How this plan is worked

- **`adapter-lifetime-plan.md` runs first, through its Phase 7** (owner, 2026-12-10): Phase 7
  builds the per-player foundation A3 tests, and makes the turn timer (A4), a forced turn end
  and a hand-over release whatever belonged to the turn that ended.
- **Part A needs only the owner's single copy** and is done first: everything a two-human
  hot-seat game on one machine exercises.
- **Part B needs a second copy of the game** (a second account on another PC, or a second store
  copy) and waits for it. Its prerequisites are listed in B0.
- **Nothing is done until it has been run in the game.** Every item ends with an acceptance
  script driven through the dev server (`docs/dev-loop.md`): `/input` for keys, `/speech` for
  what was said, `/gui/graph` for the tree, `/screens` for the stack. The run's result (date,
  what was said, what failed) is written under the item in this file before it is ticked.
  Reading the decompiled source is how an item is planned, never how it is verified.
- Each item is its own commit or short series, with the build measurement the AGENTS.md
  performance section asks for in the commit message.
- New spoken text goes through `ModStrings` with all 13 translations and a passing validator.

## Status (2026-12-14)

**Part A is done.** A0 to A8 were each run in the game and their results are written under the
items below (commits `16fcd41e` to `f89aacea`). Hot-seat is fully accessible: the hand-over
popup (A1), host settings (A2), per-player state with AI turns following the game's own rule
(A3), turn timers on the map, before a battle and in combat (A4), battles between two local
players (A5), allies (A6), hot-seat save and load (A7), and the player page
`docs_src/src/multiplayer.md` with one V1.1 changelog headline (A8). Bugs found along the way
were fixed or decided by the owner; each note sits under the item that found it. B0's port
setting is done too.

**B0 is done (2026-12-14).** The second copy (`docs/second-copy.md`) plays online against the
Steam copy, and the `mp-online` fixture exists (B0's run note).

**B1 is done (2026-12-14).** The disconnect menu has a screen, on the map and in a battle, and
was run with Set as AI, Kill, Save and quit, a host migration and a drop mid-battle (B1's run
note).

**B2 is done (2026-12-14).** Chat both ways on the map and in a battle, All and Allies, and the
button's unread state (B2's run note). Owner decision: a message arriving while the chat is closed
is read as the line itself, as with the window open (done, B2's note).

**B3 is done (2026-12-14).** Pings: `G` pings the map cursor's tile, an ally's ping is said with
the sender and the tile, `Ctrl+G` jumps to the last one; run both ways between allies in the new
`mp-online-allies` fixture, never heard by an enemy in `mp-online`, and the game's quarter-second
limit holds (B3's run note). With no ping heard, `Ctrl+G` is silent and the cursor stays
(owner decision, B3's Ctrl+G note).

**B4 was run (2026-12-14) and passed with no code change.** A refused attack while an ally (or
an enemy in the same simultaneous turn) fights is said as the game's own "Battlefield is
occupied", and the end of simultaneous turns as its "Enemy nearby", heard on each copy that
left the group; allies are never split by the game (B4's run note). A4's `IsReadyToEndTurn`
check passed online with simultaneous turns (A4's note of the same date).

**B5 is done (2026-12-14).** Spectating an ally's battle: "Spectate battle" after the ally's entry
in the turn order, the spectator hears the battle as the ally does (the ally's troops friendly),
the combat menu stop reads the spectator count on every copy and Stop spectating for the
spectator, and the spectator's map speaks as soon as the game puts it back on the map; run to a
battle's end both ways and left early (B5's run note).

B5's spectator changes were also run in single-player (`test`): the map stays silent through a
battle and friendly and enemy read as before (B5's regression note).

**B6 is done (2026-12-14).** Humans fight for hostiles: the lobby toggle reads its game label,
state and tooltip; the offer is read at once with "10 seconds remaining" after it (the popup's
countdown is a turn timer, so `Ctrl+T` says the seconds left); the accepting player gets no
placement page (the game gives none), fights the army as its own side, hears the game's
"Victory" or "Defeat" banner and gets the map back at once; the attacker hears the opponent as an
AI and gets its result page. Accept, decline and time-out were each run on both copies (B6's run
note). The host's map after such a battle now lands on the map rather than on a hidden Chat button
(B6's focus note).

**B7 is done (2026-12-14).** A full manual battle between the two copies with turn timers on: the
opponent's turns are narrated as an AI's are, each side hears and checks only its own battle
timer (start line, warnings, Ctrl+T, the row), the game ends a turn at zero and gives 10 seconds
after a time-out, and an online battle has no Surrender on either side (B7's run note). Fixed: a
map time said after the turn had already been ended by the timer. The opponent's battle countdown
(owner's decision (c), done): while the game draws it (under 45 s), Ctrl+T says it and the End Turn
stop has its "Time left" row; nothing is announced, and over 45 s both stay silent as the screen is
(B7's countdown note).

**B9 was run (2026-12-14) and passed with no code change.** The two online-only toggles in the
host's Multiplayer settings menu read their game label and state (no tooltip: the game draws none),
toggle through the game's own toggles, Human player fight for hostile reads unavailable while the
game dims it, and the change applies at the next round; the client has no menu and hears only the
game's turn-style notification (B9's run note).

**B8 is done (2026-12-14).** Online save and resume: the host saves, everyone leaves, the host
loads through "Load & Host Game" and the client rejoins by code into its old seat (the game gives
a joiner the first free human seat), with the same state on both copies; "Load as online" exists
only on the Hotseat tab and was run too. Fixed: the loaded lobby's command order, and the client's
Game Menu and objectives during the other human's turn (B8's run note). B7's Backslash error after
a battle is fixed (B7's Backslash note). The load menu's stale "selected" after a tab switch is fixed (B8's load
menu note; single-player too).

**The online regression of Part A was run (2026-12-14)**; the table is under Risks. Its open
decision (A1: the waiting player) is decided and done: the waiting player reaches everything the
game draws, the turn-order rows say each team's state ("playing", "ready", "waiting", "in battle")
and claimed beacons, and "{0}'s turn" is said when another copy's human starts a turn (A1's
waiting-player note).

**B10 is done (2026-12-14).** `docs_src/src/multiplayer.md` covers online play: hosting, joining by
code, the lobby, whose turn it is and what a waiting player can read, simultaneous turns, chat, pings,
spectating, fighting for hostiles, battles against a human with their timers, the disconnect menu, and
saving and resuming (B10's note). Part B is done.

**Outstanding (for the owner):**
- Never verified with physical keys (agents use `/input`, never `/key`): Escape on the
  hand-over popup and on the host settings menu, a real Ctrl+T and Ctrl+G, typing into a time
  field, typing a game code into Join with game code and a chat message (every run set them by
  `/eval`), as the multiplayer page describes. The
  owner checks these by hand, or a Part B run does with the owner's go-ahead.
- `docs_src/src/known-issues.md` still calls multiplayer experimental and says the new-round
  confirmation screen does not work; A1 fixed that. The line is in the owner's voice and is left
  for the owner to reword.

**Rules learned in Part A** (they apply to Part B): multiplayer-only fixes get no V1.1 changelog
line, since for players multiplayer support is new (one headline exists; B10 extends the page);
a fix that changes single-player gets a line. Agents never use worktree isolation (it fetches
over SSH and prompts the owner's YubiKey). One agent uses the game at a time.

## What the code says, and what the running game confirmed

Confirmed in the running game (2026-12-10):
- Battle-only quick play ("Battlegrounds") cannot be reached: the main menu button is gated on
  a developer content profile that release builds never use, and it read inactive on the live
  main menu. Not in this plan.
- Minimap pings are switched on in production (remote config `co-op.enableMiniMapPings` read
  `true`).

From the decompiled source only (to be confirmed in A0 or in the item that uses it):

| Feature | Hot-seat? | Why |
|---|---|---|
| Hand-over popup that must be confirmed | yes | `HandleNewTurnPopup`: hot-seat with local human enemies, strict turns, timers off |
| Turn timers (map and battle) | yes | the lobby offers the timer toggle and fields for `NetworkLocation.Hotseat` |
| In-game host settings (button beside End Turn) | partly | `MultiplayerSettingsMenu` runs in hot-seat; its simultaneous-turn and humans-fight-for-hostiles toggles are hidden there |
| Combat between two humans, hot-seat placement | yes | `PreBattleState.HotSeat*` |
| Allies: gift town, send resources, partner notifications | yes | needs teams set in the lobby |
| Per-player mod state (what leaks between players) | yes | only hot-seat has several humans on one machine |
| Saving and resuming | yes, hot-seat saves | "Load as hotseat" |
| Chat | player chat no; AI and server lines yes (A0, 2026-12-12) | the chat button is shown only online (`AdventureHUDStateHandler`), but the window receives the AI's lines in hot-seat and the mod announces them |
| Pings | no | `MinimapPingManager` is bound only when `_game.isOnline` |
| Simultaneous turns | no | the lobby offers them only online; hidden in hot-seat's in-game menu |
| Spectating an ally's battle | no | refused when the battling team's client is the spectator's own (failure code 4), and hot-seat is one client |
| Humans fight for hostiles | no | `NOT_ONLINE_GAME` |
| Disconnect menu (`OnlineClientMenu`) | no | opened on disconnect, desync and host migration |

---

## Part A: hot-seat, one copy

### A0. Fixtures and facts (no code)

Make two hot-seat saves through the lobby, on the smallest map that allows them, and name them
in `docs/dev-loop.md` §6:
- **`mp-rivals`**: two humans on opposing teams plus one AI, strict turns, timers off.
- **`mp-allies`**: two humans on one team against one AI.

Then answer these in the running game and write the answers here:
1. `LocalTeamInControlId` and the adventure facade identity before and after End Turn.
2. Across a hand-over in `mp-rivals`: `/screens`, `/speech`, `/gui/graph`, and what the
   hand-over popup draws and which keys close it. The popup registers `UI.Confirm` and
   `UI.Cancel`; find out whether either is bound to a keyboard key.
3. Turn the timers on through the host settings menu (by `/eval` until A2 exists). Does the map's
   countdown run in hot-seat? The HUD (`AdventureTurnTimerHUD`) receives its time from the
   server over the game's network messages (`AdvTurnTimerSync`); a local game may not deliver
   them. Where in the HUD hierarchy is that object (`/gui/game`), so the adapter can find it
   without a scene walk?
4. A battle between the two humans: which side `CombatAdapter` calls local while each player
   acts, and what the narration calls friendly and enemy.
5. Each player's kingdom overview, wielder list and town list.
6. An online lobby against an AI only, to confirm nothing above changes when there is one
   human: online with one human is the regression check for every Part A item.

Anything that contradicts the table above changes the item it affects before work starts.

**Run 2026-12-12 (done).** Driven through `/input`, `/eval`, `/speech`, `/gui/graph`, `/screens`
only; no mod code changed.

Fixtures (all on Haven, 64x64, the smallest official map with three or more slots; files in
`%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConquest\Savegames\Hotseat\`):
- `mp-rivals`: Neurrone (team 1, Rana, P'Cha at 14,49) and Neurrone (1) (team 2, Aleah Ardashir
  at 50,11), Holstein Fair AI (team 3), slot 4 empty, timers off; hot-seat is strict turns (the
  lobby offers no simultaneous toggle). Saved round 1, first player's turn.
- `mp-allies`: both humans on team 1, Skylark Fair AI on team 3, timers off. Saved round 1,
  first player's turn.
- `mp-rivals-battle` (extra, for A5): round 4, second player's turn, Aleah at 49,36 and P'Cha
  at 40,43, timers off. Every exit from both start areas is guarded by a "Futile" hostile, so
  four guards were removed with `KillCommanderCommand` (ids 119, 85, 95 before the save; 109 at
  47,36 after it, so run `KillCommanderCommand.Request(109)` again after loading). Then Aleah's
  cursor to 43,41, Backslash twice, cursor to 40,43, Backslash twice attacks P'Cha.
- `POST /loadsave <name>` loads a hot-seat save by name and resumes it in hot-seat
  (`StartInfo.Mode` `SkirmishHotseat`), from a running hot-seat session; `DevProbe.Saves()` does
  not list hot-seat saves. No hand-over popup after the load.

Answers:
1. `LocalTeamInControlId` was 0 on the first player's turn and 1 after End Turn; the adventure
   facade (`ClientAdventureFacade`) was the same object across every turn and hand-over and a new
   one after a load. During the AI's turn `LocalTeamInControlId` reads 0 (the first local team)
   with `IsCurrentLocal` false, whichever human ended the turn before it, so `GameContext.Team`
   is the first player's for the whole AI turn. `CurrentTurn` moves on at every team's turn
   (0, 1, then 4 back at the first player after the AI).
2. Hand-over A to B in `mp-rivals`: `/screens` showed only `adventure-map` active and focused;
   no registered screen claims the popup. `/gui/graph` was already B's map (B's wielder, B's town
   Rosehaven). `/speech` said "Adventure map", "Selected wielder Aleah Ardashir", B's "Revealed
   ..." list and B's map line, all while the popup still covered the screen; nothing about the
   popup or whose turn it is, and nothing when it closed. The popup
   (`AdventureNewRoundPopup(Clone)/Container/StrictContainer`) draws "Your turn", the player
   name ("Neurrone (1)") and a Confirm button. `UI.Confirm` is bound to Enter (and gamepad
   South/East), `UI.Cancel` to Escape (and gamepad East/South), read from the `InputActions`
   asset. On the map Enter is the mod's `ui_left_click` (consumed, so the key is hidden from the
   game) and did not close it; `ui_back` is unclaimed on the map, so a physical Escape reaches
   the game's `UI.Cancel` and closes it (inferred from the binding and the unclaimed key; `/key`
   was not used). Closed in this run with `AdventureNewRoundPopup.Hide()` from `/eval`. In
   `mp-allies` there is no popup at all, and the mod says only "Selected wielder Li Jinhai" and
   the map line: nothing names the incoming player.
3. Timers turned on by `/eval` with `Commands.SetMapSettings` on a copy of `MapSettings`
   (`TurnTimesEnabled`, base 600 s, max 900 s, battle 600 s); the server applies it at once
   ("Map settings updated, turn timer reset to 660"). The in-game host menu instead applies its
   copy at the next round (`MultiplayerSettingsMenu.HandleNewRound`). The map countdown RUNS in
   hot-seat: `AdventureTurnTimerHUD._timeLeft` read 640 twenty seconds later, so the
   `AdvTurnTimerSync` messages reach the local client. The HUD draws its container only below
   90 s. It lives at `SceneContext/UI/HUD/AdventureHUD/FactionUIController/TeamColorController/
   EndTurnCanvas/EndTurnHUD/AdventureTurnTimerHUD`, a child of the `EndTurnHUD` that
   `AdventureHudAdapter` already reads, so `GetComponentInChildren<AdventureTurnTimerHUD>(true)`
   on it once per adapter finds it. The battle timer runs too: the battle container's
   `IBattleTurnTimerManager` answered `TimeLeftInSeconds` 568 then 564 with private
   `SystemIsActive` true (adventure battle, timers on); its HUD is
   `SceneContext/Canvas/BattleHUD/BattleEndTurnHUD HideSlider/BattleEndTurnHUD/BattleTurnTimerHUD`.
   Not in the plan: with timers on, every hot-seat pre-battle phase runs a 40 s countdown
   (`PreBattleMenu.StartTimer`), and a "Ready to battle" page left idle for about a minute was
   resolved as a quick battle (the attacker lost its army); an AI attack on a hot-seat human
   during the AI's turn went from "Troop placement" to "Defeat!" with no input. The mod says
   nothing about that countdown. With one human (online against an AI) the map HUD destroys
   itself at `Start` and `IsSystemActive` is false. The fixture saves were all made with timers
   off; only the unsaved session (and its autosave) had them on.
4. Live battle, Neurrone (1)'s Aleah (B, attacker, Musketeers) against Neurrone's P'Cha (A,
   defender, Chelun and Shamans), walked together over three rounds with the map cursor,
   Backslash preview and Backslash walk. The first attempt (timers on) was lost to the pre-battle
   countdown above; the second, from `mp-rivals-battle`, was played manually to the end over
   7 rounds, 7 troop turns for B and 6 for A.
   - Placement: B's page ("Troop placement", attacker commander, carry and drop worked), Ready,
     then "Place defender troops" for A on the same page with nothing between them (the game
     shows no hand-over there either), Ready, "Ready to battle" with Manual and Quick Battle;
     Withdraw unavailable. `GameContext.Team` stayed 1 (B) through both placements.
   - `GameContext.BattleSide` (the battle facade's `LocalTeamIdInControl`) was 1 on B's troop
     turns and 0 on A's: it follows the acting side. `Team` stayed 1 for the whole battle.
   - Narration follows the acting side: on B's turns A's troops are "3 enemy Shamans", "2 enemy
     Chelun" and B's are unmarked; on A's turns B's are "5 enemy Musketeers" and A's unmarked;
     the turn-order list flips the same way. Auto Battle sits on the acting side's panel.
   - `combat_next/previous_acting_troop` cycled the acting side's troops (B's two Musketeers;
     A's Chelun alone); `combat_next/previous_enemy_troop` cycled the other side's from both
     sides; `read_threat` named the other side's threats on the tile ("Deadly range: 3 Shamans
     at 9.5, 1" for B, "Attack range: 5 Musketeers at 6, 0" for A) and said nothing when there
     were none.
   - Wrong for the acting player: events at a turn boundary are worded for the side that just
     acted ("Momentum removed from 5 enemy Musketeers at 3, 6" as B's own Musketeers' turn
     began); nothing names the player when control passes between the two humans, only "It is
     2 Chelun at 9.5, 3's turn"; Backslash on an attackable enemy out of reach only moved the
     troop next to it ("Chelun moves to 6.5, 1") and a second press attacked, on both sides
     (to compare with the mouse); Backslash on an enemy that cannot be reached says nothing.
   - Result: A won, and the game's own page said "Defeat!" (`DefeatTextHeader`), drawn for the
     map's team in control (B, the attacker); the mod read it with both commanders, xp and
     troops lost, and Accept returned to B's map turn. The end of the battle passes through
     `LoadingCompleteScreen` before the result.
5. Each player's own: B's towns stop held Rosehaven and A's Bonerest; Building Overview opened
   "Rosehaven – City" for B and "Bonerest – Camp" for A; A's wielders stop listed only A's
   (defeated) P'Cha; the Players menu put the player in control first and marked the others
   "enemy".
6. An online game against one AI starts with one copy: Host online game, map, Add AI, Set Ready,
   Start (invite-only lobby with a game code). Differences from hot-seat: `Mode` Online,
   simultaneous turns on by default, `LocalTeamCount` 1, End Turn is "Ready(E)", the chat button
   is in the kingdom stop, the host's first map action raised the "Multiplayer settings"
   tutorial, and each round starts with "Round 2", "Your turn". Two rounds played; no turn timer
   (one human). This is the regression run for every Part A item.

Contradictions with the table and the items:
- Chat in hot-seat: the chat window exists and receives the AI's server and taunt lines
  ("[Server] Hejsan", "[All] Holstein: :)"); the mod announces "New chat message" for each, but
  the map's chat button is hidden, so they cannot be read. The combat HUD lists a Chat button.
  The table's "no" holds for player chat only.
- The map countdown runs in hot-seat (the risk in A4 and the Risks section did not happen), and
  A4 must also cover the 40 s pre-battle countdown.
- The AI's turn belongs to the first local team in the context (answer 1), which A3 must
  handle: the AI's movements seen through the last player's view were spoken and kept as the
  first player's, then "Giandra Stormspire no longer visible" was said to a player who had never
  seen her.

Accessibility bugs found (not fixed):
1. Pre-battle commander lines speak raw markup: "Aleah Ardashir<color=#787670>\n(Neurrone
   (1))</color>" (attacker and defender, hostile battles too); the post-battle page strips it.
   Fixed 2026-12-12: the adapter read the name text raw; it now goes through
   `UITextMeshTextUtility.Spoken` (`SpokenLines.Clean`). `mp-rivals-battle`: "Attacker, Aleah
   Ardashir" newline "(Neurrone (1))", "Defender, P'Cha, the Hermit" newline "(Neurrone)".
   Single-player names carry no markup ("Attacker, Cecilia Stoutheart" in `test`). The "(1)" is
   the game's duplicate-name marker (`PlatformNameManager`); owner: not a bug.
2. Map tile tooltip repeats its heading: "Threat Level Threat Level towards Aleah Risky".
   Fixed 2026-12-12: the game draws a "Threat Level" heading over "Threat Level towards X"
   (`AdventureHostileTownDetails.DrawThreatLevel`); the details capture now drops a heading-only
   row when the next line opens with it. Verified on a hostile spawned beside Cecilia in `test`:
   "A band of Arleon troops Threat Level towards Cecilia Simple Troops ...".
   Narrowed 2026-12-12 (owner): the general rule touched every tooltip; it is undone. The details
   capture now drops only the game's own threat-level heading row (`Commanders/Tooltip/ThreatLevelLabel`
   drawn as a bare left-right row, which only `DrawThreatLevel` draws through a details drawer).
   `test`, a hostile spawned beside Cecilia: "A band of Arleon troops, neutral, 52, 21, Grass, fog.
   A band of Arleon troops Threat Level towards Cecilia Simple Troops 5 Horned Ones ...".
3. Battlefield description for this layout: "impassable cells and impassable cells block the
   top".
   Fixed 2026-12-12: authored text, not composition. `Battle_Woods/Woods6` joined two impassable
   placeholders with "and" (and made them the verb's subject, against PROMPT.md); every language
   now names them by place ("The top is blocked by {3,7} at the left and by {7,7} in the centre"),
   tables rebuilt, lint passes; the deployed table answered the new text in the game. Eleven
   more layouts join two impassable placeholders the same way (Fight2/3/5/6, Hideout,
   Arleon1Hideout, RootsHillSiege, SmallSettlementSiege, water2, water4, Woods7): left as found.
   The `mp-rivals-battle` fight is on Woods6 and now reads "The top is blocked by impassable
   cells at the left and by impassable cells in the centre, with a gap between them ...".
   Fixed 2026-12-12 (the other eleven): Fight2, Fight3, Fight5, Fight6, Hideout, Arleon1Hideout,
   RootsHillSiege, SmallSettlementSiege, water2 (all three fields), water4 and Woods7 now name each
   group by its place in every language ("The middle is crossed by {4,2} lower down and by {4,5}
   higher up"). A scan of every layout for two placeholders that expand to the same phrase joined
   directly (impassable groups as one kind; elevated groups by shape and height) found seven more,
   fixed the same way: TrailerBattle, TangledBurrow, WieshFight, Plains, Plains8, Water8, Woods3; and
   German alone joined same-phrase spawn heights as "{a} und {b} tragen je einen davon" in six
   layouts (Arleon1GoldMine, Silkspool, TangledBurrow, Hills8, Plains3, Woods4), now "einen davon
   trägt {a} und einen {b}". Left: "one on {1,1} and one on {1,7}", where a count separates the
   two. Tables rebuilt, every field keeps its placeholders, BattlefieldTableLintTests pass. Checked
   in the game only as the deployed table (`BattlefieldDescriptions.TryGet` answered the new water2
   and Fight3 text after a reload); no battle on those layouts was run.
4. After End Turn (hot-seat) or Ready (online), focus lands on another stop and speaks it
   ("Resources, Celestial Ore 3, Celestial Ore, 6 of 6"; "Towns, Fox Crossing, button").
   Fixed 2026-12-12: on another team's turn the game hides its HUD "all except" the turn queue
   and the End Turn button (`AdventureHUDStateHandler.SetHUDStateForLocalPlayer`), which clears
   `IsVisible` while both stay drawn; the End Turn and round nodes asked `IsVisible` and left the
   graph, so the cursor fell onto the stop above. They now ask only their containers. Verified:
   `test` End Turn, focus stays on End Turn through the AI turns ("Round 21"); online Ready says
   "Ready – Waiting for all players ... unavailable", focus stays, "Round 2", "Your turn";
   `mp-rivals` both hand-overs with no HUD line. During the AI turn the first player's kept
   cursor is now re-read as "Turn order, Hold on... button, unavailable" (the AI turn is the
   first local team's in the context, A3). At the hand-over the camera's jump to the incoming
   wielder still moves that player's cursor to the map (`MapCameraFocusEvent`), as designed.
5. Lobby: Add AI says nothing and focus moves to "Remove AI" unannounced; after Set Ready focus
   jumps to "Game settings, button, unavailable"; picking team 1 in the team list speaks the old
   value first ("Team, combo box, 2, Belonging to Team 2", then "1").
   Fixed 2026-12-12 (online lobby, Haven): Add AI and Remove AI share a column and the cell's
   name is now watched, so Add AI says "Remove AI". Set Ready and Cancel Ready are two buttons
   the game swaps; they are now one node ("lobby:ready"), so the press says "Cancel Ready" / "Set
   Ready" and focus stays. A pick in the icon dropdown goes to the lobby server and the row is
   redrawn a few frames later; the dropdown now tells the lobby page, which asks the navigator to
   hold its arrival (new `GraphScreen.ArrivalHoldFrames`, up to 60 frames while the readout is
   unchanged), so team 1 to 2 said "Online Conquest", "Players, table, Team, combo box, 2,
   Belonging to Team 2, 1 of 4" and nothing else.
   Moved 2026-12-12 (owner): the pick frame was a screen field with a `screen-state.allow` entry;
   it is per-menu state, so it now lives on `AdventureLobbyPlayersAdapter` (`ValuePicked`,
   `PickedWithin`), which lives as long as the lobby menu, and the roster entry is gone. Online
   lobby on Haven, team 1 to 2: "2, Team Belonging to Team 2, 2 of 5", Enter: "Online Conquest",
   "Players, table, Team, combo box, 2, Belonging to Team 2, 1 of 4" and nothing else.
6. "New chat message" spoken in hot-seat for lines the player cannot open (above).
   Owner decision 2026-12-12: this is the game's behaviour for AI chat lines and stays as it is.
7. The hand-over speaks the incoming player's map before the popup is confirmed, never speaks
   the popup, and Enter cannot close it (A1).
8. AI-turn sightings attributed to the first local player (above, A3).
9. Battle turn-boundary events worded for the previous side; Backslash attack needing a move
   takes two presses; a refused Backslash is silent (A5).
10. The pre-battle countdown is never announced, and an idle "Ready to battle" becomes a quick
    battle (A4).
11. The "Unused Movement" dialog lists its heading last ("Unused Movement, 1 of 4" after the
    buttons) and lands on the body, "2 of 4".
    Not fixed 2026-12-12, owner question: this is every headed message dialog, not this one.
    Restart Mission's confirm reads the same ("Are you sure?", body "2 of 4"); MessageDialogScreen
    declares the heading first and lands on the body by design (ES2's three-part contract: the
    heading is said as the screen name, then the body). Up from the body reaches the heading,
    "1 of 4". The heading is listed last only in `/gui/graph`, whose order is the engine's
    down-walk from the start node (`KeyGraph.ComputeOrder`). Landing on the heading instead
    would change every dialog.
    Owner decision 2026-12-12: message dialogs keep starting on the body, with the heading said as
    the screen name; closed as not a bug. Also by owner decision: returning from a child screen
    repeats the parent's screen name (heard here as "Multiplayer settings" after a pick in the
    forced quick battle list), and that stays.

### A1. Hand-over popup

The confirm-required popup (`AdventureNewRoundPopup`, `requireConfirm: true`) is skipped by
`AdventureNotificationPatches` today and has no screen, so it is silent and may not be closable
from the keyboard.
- A screen over the popup that reads its text, including the player name it shows, and
  confirms through the game's own handler (the strict confirm button's `OnClicked`, which is
  `Hide`).
- Acceptance (`mp-rivals`): A ends turn; the mod says the popup's text with B's name; Enter
  confirms; the map comes back as B's. Repeat back to A. With timers on, the non-confirm popup
  is still spoken as today.
- A0 (2026-12-12): `UI.Confirm` is Enter and `UI.Cancel` Escape; today Enter is consumed by the
  map screen and never reaches the popup, Escape does. The mod already speaks the incoming
  player's map ("Selected wielder", their "Revealed" list) while the popup is up: the screen must
  hold that back until the popup is confirmed. `mp-allies` shows no popup, so per owner decision
  3 the mod adds the player's name there (A6).

**Done 2026-12-12.** Design:
- `HandOverPopupScreen` (layer 30) over `adapters/HandOverPopup.cs`. The popup is a lazy
  adventure menu (`AdventureMenuSystemInstaller` binds `IAdventureMenuProvider<AdventureNewRoundPopup>`),
  so it resolves through `LazyMenus.FromScene`; present while the popup and its strict container
  are active (the timed popup draws its other container and has no screen). Its name is the
  popup's drawn texts ("Your turn, Neurrone (1)"; the name text is hidden where the game gives
  none) and its one node is the Confirm button, clicked natively (`OnClicked` is `Hide`). Escape
  stays the game's (`UI.Cancel`). `AdventureNotificationPatches` still skips the confirm-required
  popup, as its event's comment always said: a modal popup is a screen, not a notification.
- Holding the map back: the game raises the incoming player's selection
  (`SelectionHandler.HandleNewTurn`) and the fog update in the same `OnNewTurn` dispatch that
  shows the popup, before the mod's next tick. `AdventureMapEventListener` now holds "Selected
  wielder", "Revealed" and "no longer visible" when the turn has moved since the map last ran its
  Update and the game has more than one living local human team, and says them at the map's next
  Update, which only runs while the map is the top screen, so after the confirm. Single-player
  and online with one human never hold. (Holding the pending discoveries instead lost B's
  "Revealed": they were written into the outgoing player's memory, because the context is read
  before the game's dispatch; the built event is held instead.)
- Naming where the game does not: the listener subscribes to `Commands.OnNewTurn` (after the
  game's own handlers, so the popup is already shown) and, at a local human's turn in a game with
  more than one, says `Events.PlayerTurn` ("{0}'s turn", 13 translations) with the name from the
  game's `IPlatformNameManager.GetName`, unless the confirm-required popup is up.
- Build 0.007 to 0.010 ms (popup screen, `/eval` recipe, several runs).

Run 2026-12-12 (muted, `/input`, `/speech`, `/screens`, `/gui/graph`):
- `mp-rivals` fresh load, A ends turn: after the Unused Movement dialog closes, "Your turn,
  Neurrone (1)", "Confirm, button"; stack `AdventureMapScreen > HandOverPopupScreen`; nothing of
  B's map. Enter (`ui_left_click`): "Adventure map", "Selected wielder Aleah Ardashir", "Revealed
  Rosehaven, 2 Small Build Site, 2 Treasure Trove, and Old Camp", "Map, Aleah Ardashir, friendly,
  selected, ..." once; `LocalTeamInControlId` 1.
- B ends turn, the AI plays: "Resources, ..." (A0 bug 4), "Round 2", "Your turn, Neurrone",
  "Confirm, button". Enter: "Adventure map", "Selected wielder P'Cha, the Hermit", "Map, P'Cha,
  ..." once, then the game's autosave "Game saved". In an earlier run of the same hand-over
  "Map, Aleah Ardashir, enemy, ..." and A's "Revealed Bonerest, ..." were said DURING the AI's
  turn, before the popup: the AI turn belongs to the first local team in the context (A0.1), A3.
- `mp-allies`: A to B "Neurrone (1)'s turn", "Selected wielder Li Jinhai", the map line; B to A
  through the AI "Round 2", "Neurrone's turn", "Selected wielder Cheekham Stormcaller", the map
  line. No popup either way.
- `mp-rivals` with turn timers on (`SetMapSettings` by `/eval`): the timed popup, "Your turn"
  (the patch, as before), "Neurrone (1)'s turn", "Selected wielder Aleah Ardashir", "Revealed
  ...", the map line; no screen pushed.
- Single-player (`test`, campaign): End Turn, the AI turns, "Round 21"; one local human team, so
  nothing is held or added.
- Online against one AI (New Beginnings, simultaneous turns, timers off): Ready, "Round 2", "Your
  turn" as in A0.6; no hand-over screen, no name line.
- Not verified: a physical Escape on the popup (needs `/key`); the first hand-over of a session
  whose popup the preloader has not built yet (the popup would then be shown after the listener
  ran and the name could be said twice); a popup without a name (online, strict turns, timers
  off: the screen would read "Your turn" alone).

Follow-up 2026-12-12 (owner decision): with turn timers on, the timed popup's "Your turn" (the
`AdventureNewRoundPopup.Show` patch) was followed by the listener's "{0}'s turn". The patch now
leaves "Your turn" unsaid when the listener names the turn, asked of the game in the same dispatch
(`AdventureMapEventListener.NamesTheTurn`: a local human's turn with more than one living local
human team), not of anything the mod keeps. `mp-rivals` timers on: A to B "Neurrone (1)'s turn",
"Selected wielder Aleah Ardashir", ...; B to A through the AI "Round 2", "Neurrone's turn", ...
Regressions: `test` End Turn still "Round 21" (no popup line); online against one AI still "Round
2", "Your turn". The "(1)" in "Neurrone (1)" is the game's duplicate-name marker
(`PlatformNameManager`); owner: not a bug.

**The waiting player (2026-12-14, owner decision on the regression table's open question: (b)
and (c) both, and "if it's visible, read it").** Muted, both copies, first in the session left
from B7 (code ALHHU), then in `mp-online` loaded through a new lobby (code AMG45).

Facts, on the waiting client during the host's turn (and the waiting host during the client's):
- What the game draws (`/gui/unity` visible, crops of the turn order): the objectives, the team
  queue (the round, one banner per team with its state icon below it and a "Claimed Beacons of
  Power" badge with a count, Haven being a beacons map), the town list, End Turn as "Hold on..."
  (unavailable) with the host's Multiplayer settings button beside it on the host, the resources,
  the minimap, the kingdom buttons, Chat and the Game Menu. The commander HUD and the wielder list
  are hidden after a turn has passed; on the first turn after a load the game still draws them,
  the list as its count alone ("Wielders 1/1": the list holds no row for the selected wielder).
- Already reached before this change: every stop above by Tab (B8 had fixed the Game Menu and
  objectives), and the read keys: `Ctrl+R` "10000 Gold, 10 Wood, ...", `R`, `B`, `A` ("Reachable:
  ..."), `Ctrl+D`, the scanner (look around, categories, items, distance); `T` and `N` are
  unclaimed where the game draws no troops or notifications, `Ctrl+T` silent with no timer. `W` and
  `S` call the game's own next-wielder and next-town, which do nothing on another team's turn, so
  silence is the game's answer.
- Not reached: the turn-order entries read only the name; the state icons and the beacons badge
  were silent. The wielder count alone (no row) was unreachable, on the player's own turn too.
- The turn-order states (`TeamQueueEntryBehaviour.SetStatus`): one of five objects is switched on
  under the banner, Active (in the current turn, not ready), Ready (`IsReadyToEndTurn`), Waiting,
  Battle (`IsCurrentlyInBattle`) and Dead. None has text or a tooltip; a dead team's name is already
  the game's "Neurrone - Defeated" (`Common/TeamQueue/DeadTeam`). The banner's own tooltip is the
  name.

Fix:
- Each turn-order row adds its drawn state, `Screens.TurnOrderActive` "playing", `TurnOrderReady`
  "ready", `TurnOrderWaiting` "waiting" and `TurnOrderBattle` "in battle" (13 translations each;
  Dead adds nothing, the name says it), and the beacons badge where it is drawn, as its own
  tooltip's caption and number ("Claimed Beacons of Power: 0", `UI.LabelValue`). Read from the
  state objects and the badge's own text (`AdventureHudAdapter.GetTeamQueueEntryState`,
  `GetTeamQueueEntryBeaconsCount`, `GetTeamQueueEntryBeaconsCaption`), both live values on the row.
- The wielders stop is built when the list draws its count without a row (single-player too: a
  V1.1 line).
- "{0}'s turn" (`Events.PlayerTurn`) is said when a turn starts that holds no local team and
  holds another copy's living human (`AdventureMapEventListener.SayRemoteHumanTurn`, in the same
  `OnNewTurn` handler as the hot-seat name; the platform name's sprite tag is cleaned). Hot-seat
  never reaches it (every human is local) nor does an AI's turn; nothing of the game names that
  turn on the waiting copy, so it is said once.
- Map build 0.15 to 0.19 ms on each copy (the `/eval` recipe, several runs).

Results:
- Client waiting: "Neurrone, playing, Claimed Beacons of Power: 0", "Player 0001, waiting, ...",
  "Holstein (Fair AI), waiting, ..."; the crop showed the active icon on the first banner and the
  hourglass on the others.
- Host End Turn: the host heard "Player 0001's turn" once (after the Unused Movement confirm:
  "Adventure map", the End Turn line, "Player 0001's turn", "unavailable" as End Turn became Hold
  on...); the client heard "Your turn", "Confirm, button" as before. The host's rows: "Neurrone,
  ready", "Player 0001, playing", "Holstein (Fair AI), waiting", matching the crop's check mark,
  active icon and hourglass. The waiting host also reaches its Multiplayer settings button, and
  `Ctrl+R` and `B` answer as on the client.
- Client End Turn, the AI's turn (silent on both, as before), then round 2: the client heard
  "Round 2", "Neurrone's turn"; the host "Round 2", "Your turn", "Confirm, button".
- In a battle: a `RandomHostile` beside Sanaz, attacked through `AttackCommanderCommand`; while the
  host was on the placement page the client's row read "Neurrone, in battle" (the crop showed the
  crossed swords); the host's Withdraw ("Wielder retreated from battle") put it back to "playing".
- Client waiting after the fresh load: "Wielders, Wielders 1/1, Your wielder limit is ..." is now
  its own stop; the host's own turn shows the same stop.
- Single-player (`test`, campaign, round 20; its turn order has no rows, as campaigns build none):
  End Turn, the Unused Movement confirm, the AI's turn, then "Round 21" and nothing else, as before;
  the wielders stop reads "Wielders 2/2" and the second wielder's row as before. Map build 0.27 to
  0.29 ms there.

### A2. Host settings: the button and the menu

The button beside End Turn (`EndTurnHUD.Settings.MultiplayerOptionsButtons`) and the menu it
opens (`MultiplayerSettingsMenu`): forced quick battle (dropdown), turn timers (toggle) and seven
time fields, plus the two online-only toggles, which are built now but tested in B9.
- The button joins the map's turn-order stop when the game shows it (host only).
- The menu becomes a graph screen using the lobby's existing time-field rows (`MenuRows`,
  `AdventureLobbyGameSettingsScreen` already read `UITimeInputField`).
- Acceptance (`mp-rivals`): open, read every row, change the forced quick battle setting and
  the timer toggle and one time field, close; reopen and hear the new values; confirm the game
  applied them (`MapSettings` through `/eval`).

**Done 2026-12-12.** Design:
- The map's turn-order stop gains "Multiplayer settings, button" after End Turn while the game draws
  the button (`EndTurnHUD.Settings.MultiplayerOptionsButtons`, the drawn one of the two), read from
  the end-turn container like End Turn (d80c2fad), not from `IsVisible`. Its name is the button's
  tooltip; Enter is the game's click (`HandleMultiplayerOptionsClicked`).
- `MultiplayerSettingsScreen` (layer 20, key `multiplayer-settings`) over `adapters/MultiplayerSettings.cs`.
  The menu is a field off `EndTurnHUD.Settings`, which `EndTurnHUDInstaller` binds in a sub-container:
  `HudSources.EndTurn` (`FromSubContainer`) and `HudSources.MultiplayerSettings` (`FromOwner`). Present
  while the menu is active with its top canvas group faded in. The rows are the menu's serialized
  controls read through `MenuRows`' per-row readers (now public: `Dropdown`, `Toggle`, `TimeInput`,
  the same code the factory loops use) and drawn by `MenuFormNodes`, as the lobby's game settings:
  forced quick battles (combo box over the game's own list), the two online-only toggles (absent in
  hot-seat, where `Show` hides them), "Turn time limits", and the seven time fields as minutes and
  seconds while the game shows their container. Then the menu's own note, "Settings will be applied
  next round", which the menu draws, so no mod wording; a second stop holds Close. Escape stays the
  game's (`UI.Cancel` on `Hide`).
- Build: the menu 0.04 to 0.05 ms (0.14 cold); the map 0.22 to 0.41 ms with the button.

Run 2026-12-12 (muted, `mp-rivals` loaded from the load menu's Hotseat tab, `/input` only for keys):
- Tab to "Turn order, End Turn (E), button, ...", Down: "Multiplayer settings, button, 3 of 6"; Enter:
  "Multiplayer settings", "Force quickbattles, combo box, Never, 1 of 3"; then "Turn time limits,
  checkbox, not checked, 2 of 3", "Settings will be applied next round, 3 of 3", Close.
- Enter on the combo box, Down, Enter: "Against neutral enemies", back on "Force quickbattles, combo
  box, Against neutral enemies". "Turn time limits" Enter: "checked", and 14 time rows appear
  ("Base turn time, editable, 1 minute", "... 0 seconds", "Extra time per wielder", "Extra time per
  town", "Max time", "Time if previously timed out", "Battle turn time standard", "Battle turn time
  if previously timed out"). Base turn time minutes: Enter "editing"; the 3 was put in the game's
  field by `/eval` (typing needs `/key`) and the edit ended, "edited", "3". The menu's copy read
  `ForcedAgainstNeutralTeam`, timers on, base 180.
- Close: "Adventure map", back on the button; Enter again: "Force quickbattles, combo box, Against
  neutral enemies", "Turn time limits, checkbox, checked", "Base turn time, editable, 3 minutes".
- `MapSettings` before the round turned: `NeverForced`, timers off, 60. Both players and the AI ended
  their turns ("Round 2"); the log said "Map settings updated, turn timer reset to 240" and the server
  facade read `ForcedAgainstNeutralTeam`, timers on, 180; the client facade read the same a few
  seconds later, and the map turn timer was counting (149 then 144 s). The second hot-seat player
  sees the button too (both are local to the host).
- Single-player (`test`): no button in the turn-order stop (the game draws neither copy), screen
  inactive, nothing else changed.
- Online against one AI (Haven, invite-only): the game hides the button (`CanShow` needs more than
  one human team), so the two online-only toggles cannot be shown with one copy; they stay for B9.
  The map read "Round 1", "Ready(E)", the turn queue, no settings button.
- Not verified: the two online-only toggles in the game (B9); a physical Escape closing the menu
  (`/key`); typing into a time field with real keys.

### A3. Per-player state in hot-seat

The mechanism is built in `adapter-lifetime-plan.md` Phase 7 (2026-12-10): one context read
from the game every frame (game, team in control, battle and local side), per-player and
per-battle stores, the adapter slot keyed on the context, and a lint. It moves the revealed
list, beacons, discovery baseline, map notifications, the "last spoken" buffer, the cursor and
scanner position, and the troop carry under it, following owner decisions 1, 2 and 4 below.
What remains here is running it in hot-seat.

Acceptance (`mp-rivals`):
1. A reveals something, arms beacon 1 on a bookmark, moves the cursor off A's wielder, leaves
   the scanner on a non-default category, picks up a troop on the map's troop bar, ends turn.
2. At the hand-over A's beacon goes silent, A's carry is released, and nothing of A's is spoken.
3. B's revealed list holds only B's finds; B's bookmarks, not A's.
4. Nothing A discovered is announced to B as newly revealed.
5. B's kingdom overviews, wielder list and town list are B's; Enter on B's troop bar does not
   drop A's troop.
6. Back to A: beacon 1 is on again and A's revealed list is intact.
7. Neither player can page into the other's notifications.
8. A's cursor and scanner are where A left them.
9. A's last-spoken buffer holds A's lines again, none of B's; B's held B's during B's turn.
10. A hot reload during B's turn: everything is B's afterwards (armed beacons excepted).
Regression: single-player turn, quick and manual battle, loaded save, all trees unchanged.

A0 (2026-12-12): during the AI's turn `LocalTeamInControlId` is the FIRST local team, whoever
ended the turn before it, so the AI's moves seen through the second player's view were spoken
and kept as the first player's, and the first player then heard "no longer visible" for a
wielder they had never seen. Add a step: B ends turn, the AI moves in B's view, and nothing of
it reaches A.

Fixed 2026-12-12: an AI's turn in hot-seat is no one's. Read in the game: on a non-local turn
`LocalTeamInControlId` falls back to the FIRST local team, while the fog the game draws is the last
local player's (`FogManager.HandleNewTurn` moves the fog team only to a local team and keeps it
through the AI's turn), the HUD is hidden from every local player but the turn queue, and input
refuses them; the game gives the turn to none of them. `GameContextReader.TeamOf` now answers no
team (`GameContext.NoTeam`) on a non-local turn when the game has more than one local human team,
defeated ones counted (the fog stays a defeated player's through the AI's turn that defeated them:
seen when the AI took the second player's last town and the first player, the only one left, was
told the whole AI turn through the defeated player's fog); else `LocalTeamInControlId` as before, so
single-player and online with one human are unchanged. With no team, no `PlayerScope` entry is
handed out: the map uses a cursor of its own (so the last player's beacons fall silent), the
navigator keeps the map's state of its own, the notifications buffer is none, "last spoken" is the
manager's own. Second cause, same family: the game's turn dispatch runs before the next frame's
context is read, so what it raised for the incoming player landed on the outgoing one's state (A's
discovery memory diffed against B's fog at A to B, which is where B's "Revealed Rosehaven, ..." in
A1 came from; the camera's jump to B's wielder moved A's cursor to B's wielder, so A's turn began on
"Map, Unexplored, 50, 11."). `GameContextReader.NamesThePlayerNow(context)` asks whether the frame's
context names a player and the one the game names now; the map's event listener leaves fog, movement,
teleport, creation and kill events alone when it does not and owes a sweep, run the next moment the
two agree (its Update, or the next fog update), against that player's own memory and fog; the map
screen ignores a camera focus then (owner decision 1: a player's cursor starts their turn where they
left it; the incoming player's first grid starts on their selected wielder anyway). A player's first
turn is now silent where A1 heard "Revealed Rosehaven, 2 Small Build Site, ...": their own view is
their baseline, as the Phase 7 design says. Map build 0.22 ms (0.45 cold); the team rule on a
non-local turn 0.0004 ms a frame. Single-player `test` End Turn before and after: "Adventure map",
"Turn order, End Turn (E), button, ...", "Round 21", identical. In `mp-rivals`: during the AI's turn
the context read team -1 (also with the second player defeated); the AI's Giandra Stormspire moved
into B's view during the AI's turn and nothing was said; B heard "Revealed Giandra Stormspire" on
B's own next turn; the AI then attacked B (quick battle, "Defeat!") and A's next turn said only
"Adventure map", "Turn order, End Turn (E), button, ...", nothing about Giandra, and A's memory held
no wielder.

**Run 2026-12-12 (acceptance, done).** `mp-rivals` by `/loadsave`, muted, `/input` for every key,
`/speech`, `/gui/graph`, `/screens` and `DevProbe.Players()` (every per-player store by team):
1. A: a rally point spawned beside P'Cha, "Revealed Rally point"; bookmark 1 on it ("Bookmark
   saved"), "Beacon 1 activated"; cursor to 15, 47; scanner to Resource generators (category 2);
   Chelun picked up on the troop bar ("Dragging Chelun, 2 / 10 ..."); End Turn, Unused Movement,
   Confirm.
2. Said: "Adventure map", "Turn order, End Turn (E), button, ..." (A's dialog closing, before the
   game hands over), then "Your turn, Neurrone (1)", "Confirm, button". A's beacons silent (A's grid
   not audible), the carry gone (`IsCarrying` false), A's cursor still 15, 47.
3. B, after Confirm: "Adventure map", "Selected wielder Aleah Ardashir", "Map, Aleah Ardashir, ..."
   and nothing else; B's revealed list empty, then only B's own rally point ("Revealed Rally point"
   at 52, 9); bookmark 1, its direction and its beacon all "No bookmark".
4. Nothing of A's said to B; B's first view is B's silent baseline (A1 heard "Revealed Rosehaven,
   ..." here, from A's memory diffed against B's fog).
5. B's troop bar "Musketeers, 5 / 20, ... draggable", Enter said nothing and moved nothing (no
   carry); Building Overview "Rosehaven – City"; Players "Neurrone (1), Team 2" first, "Neurrone,
   Team 1, green, enemy", "Holstein, ..., Fair AI"; Towns "Rosehaven"; wielder stop "Aleah Ardashir"
   (one wielder, so no wielder-list stop, as online).
6. B ends turn, the AI plays, "Round 2", "Your turn, Neurrone", Confirm: "Adventure map", "Selected
   wielder P'Cha, the Hermit", "Turn order, End Turn (E), ..." (A's kept focus), "Game saved"; beacon
   1 armed and audible again; A's revealed list only A's rally point.
7. Notifications: B's held only B's "Revealed Rally point"; A's "Revealed Rally point", "Game
   saved" (first and last line), nothing of B's.
8. Tab to the map: "Map, 15, 47, Grass, ..."; next scanner item "Glimmerweave Grove, ..." in
   Resource generators.
9. A's "UI" buffer: "15, 47, Grass, ..." and End Turn's lines; B's held B's (Musketeers, Players,
   Aleah) during B's turn.
10. A to B again, reload during B's turn: the flat tree identical before and after, "Adventure map",
   "Map, Aleah Ardashir, ..."; every store held only team 1 (B), discovery baselined from B's fog.
Plus (fresh load): B's Aleah teleported to 40, 34 by `/eval`; in the AI's turn of round 2 Giandra
Stormspire moved 40, 47 to 44, 40, into B's view: the turn said "unavailable" (End Turn's state on
the kept focus, also said online), "Round 3", "Your turn, Neurrone", and B's memory took nothing;
B's next turn said "Revealed Giandra Stormspire"; in round 3 Giandra attacked Aleah (B placed, Quick
Battle, "Defeat!", Accept, "Adventure map", "Map, 40, 34, Grass." - no one's cursor, on the defeated
wielder's tile); A's next turn said only "Adventure map", "Turn order, End Turn (E), ...", and A's
memory held no wielder. Earlier the AI took B's last town in its turn ("Holstein is converting your
City!", "Defeat", "Neurrone (1) was defeated", the game's own notices) and A was told the whole AI
turn through B's fog; fixed above (defeated humans counted), and the AI's next turn read team -1.
Regression: single-player `test` End Turn identical before and after; map tree and a quick battle's
pre-battle tree identical between the old and new DLLs swapped by hot reload; Quick Battle
"Victory!", redone as Manual Battle (context side 0, troop cycles and enemy cycle spoke, enemy
surrender narrated, "Victory!", Accept, "Adventure map", "Map, Cecilia ..."); the `test` load from a
hot-seat session started every store empty. Online against one AI (Haven, invite-only): Ready,
"Ready – Waiting for all players, button, Cancel End Turn", "unavailable", "Round 2", "Your turn",
"Game saved", as in A0.6; team 0 throughout. No exception logged.
Not verified: a physical Escape or real key (`/key`); a hot reload during an AI's turn; `mp-allies`;
a forced turn end by the turn timer (owner: the Unused Movement popup is enough); the second
player's kingdom overviews other than Building Overview and Players.

Fix (2026-12-12), an Auto Battle side read as acting: the combat cursor said "acting, 5 Musketeers,
..." on troop turns the AI played for a human who had pressed Auto Battle, in hot-seat and in
single-player alike, because the mod took any local side's turn as the player's
(`IsCurrentLocal`). The game's own test for a human acting is `Teams.IsCurrentLocal &&
Teams.Current.AiMode == AiMode.Off` (`HumanBattleController`, `BattleEndTurnHUD`,
`BattlePathManager`), and Auto Battle sets the side's `AiMode` to `AutoBattle`;
`BattleFacadeState.IsLocalHumanTurn` reads it, and the combat adapter's local turn, acting troops
and acting troop position use it. After: hot-seat AI against B, B on Auto Battle, and
`mp-rivals-battle` with both sides on Auto Battle: "It is 5 Musketeers at 10, 0's turn" and no
"acting, ..." readout; single-player `test`, Peradine against a neutral army, Auto Battle: "It is 13
Militia at 0, 0's turn", no "acting", "Victory", Accept, "Adventure map". Combat build 0.11-0.12 ms.

Fix (2026-12-12), the other human's wielders taken as the player's own: the map listener counted
every local team's wielders as the map's own (`GetIsLocal`), so in `mp-rivals` B's Aleah teleported
into A's view by `/eval` on A's turn said "Aleah Ardashir teleported to 17, 47", and teleported away
"Aleah Ardashir teleported to 50, 11", "Unexplored, 50, 11." (B's position told to A). Own wielders
are now the team in control's or a local partner's; a game with one local team answers as before,
so an AI ally's wielders stay not the player's. After: "Revealed Aleah Ardashir", then "Aleah
Ardashir no longer visible"; in `mp-rivals-battle` B is told "Revealed ... P'Cha, the Hermit".
Map build 0.22-0.58 ms.

Fix (2026-12-12), whose an AI's turn is, by the game's rule: an AI's turn belonged to no one
whenever more than one human was local. The game shows an AI's turn through the fog of
`FogManager._currentFogTeam` (the first local team at load, moved by `HandleNewTurn` only to an
alive local team whose turn starts) and hides it only while local humans are enemies
(`ClientTeamFacade.IsThereLocalHumanEnemies`, living humans not in partnership). The context
(`GameContextReader.TeamOf`) now follows it: a local turn is the team in control's; an AI's turn
is no one's while local humans are enemies, else the fog team's (or the team in control's where
the fog cannot be read). The map listener's team is the context's, and the two review buffers
record a line for the player the game names now (`SocAccessMod.ForPlayerNow`), so what the turn
dispatch says for the incoming player is not kept by the outgoing one. After:
- `mp-allies`: B ends turn next to the AI's Bjorn Oakbreaker; the AI's turn is narrated to B live
  ("Bjorn Oakbreaker moved to 45, 50", "moved to 43, 50", "moved to 40, 47", "Revealed Small Build
  Site", ...), then "Round 2", "Neurrone's turn", "Selected wielder Cheekham Stormcaller"; context
  team 1 through the AI's turn, 0 from A's.
- `mp-rivals`, B defeated by the game's `KillTeamCommand` (scratch `/eval`, not saved) on the AI's
  turn: the turn read team -1 while B lived, then team 1 (the fog stays on B's view, as the game
  draws it): "Defeat", "Neurrone (1) was defeated", B's "Revealed Peasant hut"; then A's turn
  "Selected wielder P'Cha, the Hermit", "Round 3", "Updated Objective: Defeat all enemies (1/2)".
  Before the buffer change B's store had kept A's "Updated Objective" and "was defeated"; after,
  A's notifications hold "Updated Objective ...", "Neurrone (1) was defeated", "Game saved" and B's
  only "Defeat", "Neurrone (1) was defeated".
- `mp-rivals` unchanged: the AI's turn reads team -1 and says nothing but "Round 4", "Your turn,
  Neurrone", "Confirm, button".
Not done: a rivals save with one human defeated under a new name (the defeat was made by `/eval`
and not saved).

Fix (2026-12-12), no "Selected wielder" at A's turn after the AI fought a manual battle: the AI's
battle reloads the adventure scene, the new scene selects the first local team's wielder as it
loads (`DynamicAdventureSelector`), and the game raises a selection change only when the selection
moves (`SelectionHandler.Select`), so A's hand-over had none to say. Before (Giandra attacked B's
Aleah, manual battle, B on Auto Battle, Accept): A's Confirm said "Adventure map", "Turn order, End
Turn (E), ...", "Game saved". The listener now names the team in control's selected wielder at a
turn's start when no selection was said that turn. After (same fixture, Quick Battle then Manual
Battle): "Round 2", "Your turn, Neurrone", "Confirm, button", Confirm: "Adventure map", "Selected
wielder P'Cha, the Hermit", "Turn order, End Turn (E), ...", "Game saved". Map build 0.22-0.58 ms.

Fix (2026-12-12), End Turn re-read before the hand-over, and the "unavailable" after it: the Unused
Movement dialog's Confirm closes the dialog a frame before the game's callback ends the turn
(`CommonEndTurnProvider.TryEndTurn` runs `SetReadyToEndTurn` in the popup's `Wait`), so the map
came back on top while the turn was still the outgoing player's and said its name and the kept
End Turn focus; the navigator had forgotten the press (`Attach` drops the acted control), so the
button turning "Hold on..., unavailable" on the AI's turn was said too. Before (A's End Turn,
Confirm): "Adventure map", "Turn order, End Turn (E), button, A wielder has unused movement...",
"Your turn, Neurrone (1)", "Confirm, button"; and B to the AI said "unavailable". A screen may now
say it arrives silently (`GraphScreen.ArrivesSilently`: the map, while the context does not name
the player the game names now) and may settle its arrival a few frames
(`GraphScreen.ArrivalSettleFrames`: the map, 3 frames, with more than one living local human and
no unseen turn); the name and arrival are then said by the navigator, or neither. After: A's
Confirm says only "Your turn, Neurrone (1)", "Confirm, button"; Confirm: "Adventure map",
"Selected wielder Aleah Ardashir", "Map, Aleah ..."; B to the AI to A says only "Round 4", "Your
turn, Neurrone", "Confirm, button"; Cancel on the dialog still says "Adventure map" and End Turn.
The same silence covers the map's return from a battle the AI fought on its turn between rivals
(before: "Map, 40, 34, Grass." from no one's cursor).
Bug 4 is not fully done. The game disables End Turn on every non-local turn, single-player too
(`EndTurnHUD.Tick`: interactable only when `_isCurrentLocal && CanInteract`), and does not hide it.
Single-player `test` says no "unavailable" only because its AI turns finish within one frame
(turn 95 to 100 between two frames, after "Adventure map", "Turn order, End Turn (E), ..."), so
the focused button never shows disabled to the mod. `mp-allies`, where the AI's turn is now
narrated to B: Confirm said "Bjorn Oakbreaker moved to 45, 50", "Adventure map", "Turn order,
Hold on... button, unavailable" (the turn had passed, so the arrival was read in full). Online
(A0.6, A4): "Ready – Waiting for all players ..., Cancel End Turn", "unavailable", unchanged.
Question for the owner below.
Owner decision 2026-12-12: End Turn read as "unavailable" during other teams' turns stays; it is the
game's real state (`EndTurnHUD.Tick` makes it interactable only on a local player's own turn).

Fix (2026-12-12), "Map, Unexplored, 32, 32." after a player's last wielder fell: a manual battle
reloads the adventure scene, and with nothing selected and no living wielder of the team in control
the tile cursor started on the camera's untouched centre. Before: A lost a manual battle on A's own
turn, "Adventure map", "Map, Unexplored, 32, 32."; `mp-rivals-battle`, B's Aleah attacked P'Cha,
both sides on Auto Battle, B lost: "Adventure map", "Map, Unexplored, 32, 32.", "P'Cha, the Hermit
no longer visible". The cursor now keeps the tile it stood on before the battle in that case
(`AdventureMapAdapter.GetInitialTile(kept)`, the player's previous grid's tile). After: "Adventure
map", "Map, 42, 43, Grass.", "P'Cha, the Hermit no longer visible". The last line is kept: B's only
wielder died, so P'Cha is no longer in B's view (the fog at the map's return still drew the view
from before the battle, and the first fog update after it took the dead wielder's sight away). The
return from a battle the AI fought on its turn between rivals is silent (fix above). Map build
0.22-0.58 ms.

### A4. Turn timers

Owner's spec (2026-12-10):
- When your turn starts, the time you have is spoken without interrupting. In combat this
  happens on every troop's turn.
- Further non-interrupting warnings at every whole minute ("2 minutes remaining"), then at 30
  and 10 seconds.
- A row with the time left: on the map in the turn-order stop, and in combat.
- Ctrl+T says the time left, on the map and in combat, and says nothing when there is no
  timer. Global, like Ctrl+R. Checked against the game's own bindings before it is final.

Design:
- Map: an adapter over `AdventureTurnTimerHUD`, found once per HUD adapter where A0.3 says it
  lives. Running when `Teams.IsCurrentLocal` and `AdventureTurnTimerManager.IsSystemActive`
  (public, static) are true and the HUD has received a time. Warnings stop once the player has
  ended their turn (`IsReadyToEndTurn`), as the game's own countdown sounds do.
- Combat: an adapter over `IBattleTurnTimerManager` from the battle container
  (`TimeLeftInSeconds`, and its private `SystemIsActive` read by reflection); our turn when
  `Teams.IsCurrentLocal`. A new turn is a new `Queue.CurrentTurn`.
- The countdown state (last whole second announced, turn seen) lives on each adapter. One
  stateless announcer, called from `SocAccessMod.Update`, asks whichever of the two is active,
  so warnings keep coming while a town or the wielder sheet is open over the map.
- Time is counted in whole seconds rounded up, so a 2-minute turn starts at "2 minutes" and the
  next warning is "1 minute". The threshold logic is a pure function with unit tests.
- Strings: minutes and seconds (plural), their combination, "{0} remaining", the row label,
  the action name.

A0 (2026-12-12): both countdowns run in hot-seat; the map HUD is a child of `EndTurnHUD` and
holds the time in private `_timeLeft` (its container is drawn only below 90 s). Also in scope:
the 40 s pre-battle countdown every hot-seat placement phase runs with timers on, which turned
an idle "Ready to battle" into a quick battle; it needs the start line and warnings too.

Acceptance: `mp-rivals` with timers on (set through A2), base time 2:30 and battle time 1:30.
Capture `/speech` across a whole map turn: the start line, "2 minutes", "1 minute", "30
seconds", "10 seconds", in order, none of them cutting off other speech. Then a manual battle
between the two humans: the start line on each troop's turn, warnings on a turn left to run.
The hotkey and the rows on both screens. Timers off: Ctrl+T says nothing and nothing
is announced. If A0.3 found the map countdown does not run in hot-seat, the map half moves to
Part B and only combat is tested here.

**Done 2026-12-12.** Design:
- `ui/TurnCountdown.cs`: the pure rule (`TurnTimerWarnings`: whole seconds rounded up; thresholds every
  whole minute, 30 and 10; a threshold is reached when crossed downwards and at most one second past)
  and the per-countdown state (`TurnCountdown.Observe(key, seconds)`: a countdown it has not seen, or
  one that starts again after stopping, is a start; otherwise the threshold reached). Tests in
  `tests/TurnCountdownTests.cs`.
- Each of the three timers keeps its own countdown on its adapter (`adapters/ITurnTimer.cs`). The
  map's `AdventureTurnTimer` (`AdventureHudAdapter.TurnTimer`, found once from the End Turn button
  upwards, disposed with the map adapter) reads `AdventureTurnTimerHUD._timeLeft` while
  `Teams.IsCurrentLocal`, `AdventureTurnTimerManager.IsSystemActive` and not `IsReadyToEndTurn`; a
  new turn (round, turn, team) counts only from the server's first `AdvTurnTimerSync` for it, seen
  through the HUD's own network client (subscribed by the adapter, released in `Dispose`), because
  the HUD's value runs on from the previous turn until then. The battle's `BattleTurnTimer`
  (`CombatAdapter.TurnTimer`) reads `IBattleTurnTimerManager.TimeLeftInSeconds` while its private
  `SystemIsActive`, the battle is active and the current team is local and human; each
  `Queue.CurrentTurn` is a countdown. The pre-battle page's: `PreBattleMenuAdapter` reads
  `PreBattleMenu._activeTimer` (the coroutine `StartTimer` starts for each phase, cleared by every
  button) and `FillTimerHUD._remainingTime`; each new coroutine object is a countdown.
- `screens/TurnTimerAnnouncer.cs`, stateless, from `SocAccessMod.Update` after the screen tick:
  polls the three whose screen is on the stack (pre-battle, combat, map, in that order) and says the
  first cue as "{0} remaining", never interrupting. Ctrl+T (`speak_time_left`, global like Ctrl+R,
  in the Keybinds tab's map group) says the same for the first running one, nothing without one.
  Rows "Time left: {0}": the map's turn-order stop after the host settings button, the combat End
  Turn stop, the pre-battle buttons stop.
- Strings: `Common.Minutes`, `Common.Seconds` (plural), `Common.MinutesAndSeconds`,
  `Events.TimeRemaining`, `Screens.TimeLeft`, `Actions.SpeakTimeLeft`; 13 translations, validator
  passes.
- Ctrl+T against the game: no game action is bound to Ctrl+T (`DevProbe.GameBindings("t")`: only
  `Adventure/BuildMenuCycleTier` on plain T; `ModKeybindConflicts.WarnIfModShadowsGame` answers
  none); the mod's plain T (`focus_hud_troops`, `combat_focus_timeline`) takes no Ctrl, so no clash.
- Build: map 0.21 to 0.35 ms with the row; pre-battle 0.08 to 0.10 ms; combat 0.16 to 0.21 ms
  (hot-seat, row drawn), 0.18 to 0.43 ms single-player; the three timers read in 0.006 ms a frame.
  No lint allow-list entry added.

Run 2026-12-12 (muted, `mp-rivals` from the Hotseat tab, timers on by `/eval` `SetMapSettings`: base
150 s, per wielder and per town 0, battle 90 s; every key through `/input`):
- Timers off first: Ctrl+T said nothing, no row, `DevProbe.TurnTimers()` map -1.
- Timers switched on mid-turn (first player): "2 minutes 30 seconds remaining", then "2 minutes
  remaining", "1 minute remaining", "30 seconds remaining", "10 seconds remaining", in order, every
  one `interrupt=False` in the log and nothing interrupting after any of them. The game ended the turn
  itself at 0: "Neurrone (1)'s turn", "Selected wielder Aleah Ardashir", the map line, then "2 minutes
  30 seconds remaining". Row "Time left: 2 minutes 26 seconds, 4 of 7" in the turn-order stop; Ctrl+T
  "2 minutes 26 seconds remaining". With the Players menu open over the map: Ctrl+T "1 minute 43
  seconds remaining", and "1 minute remaining" came on time. End Turn: nothing of the timer during the
  AI's turn; "Round 2", "Neurrone's turn", "Selected wielder P'Cha, the Hermit", the map line, "2
  minutes 30 seconds remaining".
- `mp-rivals-battle` (guard 109 removed, timers on by `/eval`), Aleah attacks P'Cha: "Troop placement",
  the attacker line, "40 seconds remaining"; Ctrl+T "31 seconds remaining"; row "Time left: 30
  seconds, 3 of 3" after Withdraw and Ready; "30 seconds remaining", "10 seconds remaining", Ready:
  "Place defender troops", "40 seconds remaining", left to run: "30 seconds remaining", "10 seconds
  remaining", the game pressed Ready itself, "Ready to battle", "40 seconds remaining" (row "Time
  left: 37 seconds, 4 of 4" after Quick Battle). Manual Battle: "Combat", the acting troop, "1 minute
  30 seconds remaining"; Ctrl+T "1 minute 24 seconds remaining"; row "Time left: 1 minute 24 seconds,
  2 of 2" after End Turn. Left to run: "1 minute remaining", "30 seconds remaining", "10 seconds
  remaining", the game ended the turn, "It is 5 Musketeers at 3, 0's turn", ..., "1 minute 30 seconds
  remaining". End Turn: the other human's Shamans, "1 minute 30 seconds remaining" (context side 0).
  Both sides then put on Auto Battle: no timer line on any AI-played turn; "Defeat!", Accept, and the
  map said "1 minute 40 seconds remaining" (its timer is paused during a battle and said again after).
- Single-player (`test`): no countdown HUD (the adapter finds none), timers off, Ctrl+T silent on
  the map, the pre-battle page (no countdown, no row) and in a manual battle (timer -1, no row); Auto
  Battle to "Victory!", End Turn "Round 21"; no timer line anywhere.
- Online against one AI (New Beginnings): one human, no countdown HUD, Ctrl+T silent, no row; Ready,
  "Ready – Waiting for all players ...", "unavailable", "Round 2", "Your turn", as in A0.6.
- Not verified: a physical Ctrl+T (needs `/key`); the A2 menu as the way timers are switched on
  (applies at the next round; `/eval` was used); a pre-battle countdown on a human defending during
  an AI's turn (the page's countdown is said whoever's map turn it is); `IsReadyToEndTurn` silencing
  the map warnings (reachable only online with simultaneous turns, Part B).

Owner decisions (2026-12-12), no code change: (1) the pre-battle countdown is announced also when a
human defends during an AI's map turn; (2) the start line, the warnings and Ctrl+T all keep the
"{0} remaining" wording; (3) the map timer's time is said again whenever its countdown restarts
(after a battle, a hot reload, or timers switched on mid-turn).

Run 2026-12-14 (online, simultaneous turns, the carried-over `IsReadyToEndTurn` check): muted,
`mp-online-allies` with simultaneous turns on since round 2 (code AVM6D), timers switched on
through `SetMapSettings` from `/eval` (base 150 s, per wielder and per town 0). Both copies said
"2 minutes 30 seconds remaining". The host pressed Ready ("Ready – Waiting for all players,
button, Cancel End Turn"); its map timer read -1, Ctrl+T said nothing and the turn-order stop had
no time row, while the client's Ctrl+T said "2 minutes 7 seconds remaining" with its row "Time
left: 2 minutes 6 seconds". Left to run, the client said "2 minutes remaining", "1 minute
remaining", "30 seconds remaining", "10 seconds remaining" and the host said nothing until the
game ended the client's turn: both "Round 3", "Your turn", and each said its new time. Passed, no
code changed. Seen: the A2 menu keeps its own copy of the settings and sends it at every new
round (`HandleNewRound`), so the timers set from `/eval` were switched off again at round 3 by
the menu's earlier copy; only a test that bypasses the menu meets this.

### A5. Battles between two local humans

From the old plan's Phase 5, scoped by A0.4. Likely: the friendly and enemy wording and the
troop cycles follow the side whose turn it is, not a fixed local side. Hot-seat placement
(`a228128a`, `8cc474d7`) is already in and gets its acceptance run here.
- Acceptance (`mp-rivals`): A attacks B with manual battle; both placements; each player's
  turn says their own troops as friendly; inspect, the next and previous troop keys and the
  threat key behave from the acting player's side; the result screen.
- A0 (2026-12-12, `mp-rivals-battle`): friendly and enemy, the troop cycles and the threat key
  already follow the acting side (`BattleSide` tracks it). What is left: turn-boundary events
  worded for the side that just acted; no player name when control passes between the humans
  (and none between the two placements); the game's result page says "Defeat!" for the map's
  team in control even when the other local player won, so the result needs the winner named;
  Backslash on an enemy out of reach moves without attacking, to compare with the mouse.
- Backslash move-attack (2026-12-12, done): a second press was needed in single-player too. The
  mouse's secondary click sets `MovementReason.Attack` and enters `TroopMoveToPoint`; while the troop
  walked, the mod's attack-preview tooltip (read on focus) synchronised the native hover, whose
  `ChangeState` cancelled the attack. The game's own `OnTick` skips the hover update in
  `SpellBookOpen`, `TroopAttack` and `TroopMoveToPoint`; the mod's hover sync now stands aside in the
  same states. Before: "Chelun moves to 7, 4" (hot-seat), "Shield of Order moves to 5, 2" (`test`).
  After, one press: "Footmen moves to 3.5, 1", "Footmen attacks 3 enemy Faey Spirits at 4, 0",
  "Footmen deals 106 melee damage ..." (`test`); "Chelun moves to 5.5, 5", "Chelun attacks 3 enemy
  Musketeers at 4.5, 5" (hot-seat). V1.1 changelog line added. Combat build 0.16-0.44 ms.
- Turn-boundary wording (2026-12-12, done): the narrator words an event for the local side when it
  is queued. At a turn's end the game sends `UpdateBattleQueue` (queue head = the incoming troop),
  then `NewBattleRound` with the round's effects, and only then `EndBattleTurn`, which makes that
  troop current; `LocalTeamIdInControl` follows the current troop, so the round's effects were worded
  for the side that had just acted. Rule chosen: where the side at the head of the game's queue is
  local, it is the side the wording follows (`BattleFacadeState.LocalTeamId`); otherwise
  `LocalTeamIdInControl` as before. With one local side nothing changes (single-player, online).
  Before (A0): "Momentum removed from 5 enemy Musketeers" as B's turn began (B's own troops).
  After: "Round 6", "Reloading", "Momentum removed from enemy troops" as B's turn began (A's
  troops held it), then "It is 5 Musketeers at 3, 0's turn". Single-player AI turns stay worded for
  the player ("Charged affects 4 enemy Knights", "Momentum affects your ranged troops").
- Player named at a hand-over in battle (2026-12-12, done, owner decision 3): when the side a local
  human acts for changes in a battle whose two sides are both local, "{0}'s turn"
  (`Events.PlayerTurn`) names the incoming player (`IPlatformNameManager.GetName`), before the new
  turn's line, or after "Round N" at a round start; also at the battle's start and after a hot
  reload. Turns of the same side, a side on Auto Battle, single-player and online say no name (the
  check is `BattleFacadeState.BothSidesLocal` and the side's `AiMode`). Speech: "Combat",
  "Neurrone (1)'s turn", "Battlefield, acting, 5 Musketeers ..."; "Neurrone's turn", "It is 3
  Shamans at 9.5, 1's turn"; "Round 7", "Neurrone (1)'s turn", "It is 5 Musketeers at 3, 0's
  turn". With A on Auto Battle: "Round 2", "Neurrone (1)'s turn", and A's AI turns name nobody.
  Combat build 0.16-0.44 ms; the per-frame naming check 0.0004 ms.
- Result page winner (2026-12-12, done): `PostBattleMenu.Show` draws its header for the map's team
  in control, so B heard "Defeat!" when A won. Where both sides are local humans, each commander row
  now carries the game's own header text for that side ("Victory!" or "Defeat!",
  `Adventure/AdventurePostBattleMenu/Header/{Outcome}`; Draw and the others have no text and add
  nothing), through `Screens.CommanderOutcome` "{0}, {1}". The header line itself is the game's and
  stays. Before: "Defeat!", "Attacker, Aleah Ardashir (Neurrone (1)), Aleah Ardashir Offence ...".
  After: "Attacker, Aleah Ardashir (Neurrone (1)), Defeat! Aleah Ardashir ...", "Defender, P'Cha,
  the Hermit (Neurrone), Victory! ...". Single-player and quick battles read as before ("Victory!",
  "Attacker, Cecilia Stoutheart, Offence ..."). Result page build 0.06-0.09 ms.
- Backslash on an enemy no troop can reach (2026-12-12, no code, question for the owner): the game
  has no denied feedback for it. `BattleCursorManager` sets the default cursor and the click plays
  no sound and shows nothing; a ranged troop out of range shows "Outside Range" in the hover (the
  game's preview text, which the mod already reads) and its click is silent too. Single-player
  (`test`) is the same: Backslash on unreachable Faey Spirits said nothing. Mod wording waits for
  the owner.
  Owner decision 2026-12-12: no feedback and no mod wording; the game has none.

**Run 2026-12-12 (acceptance, done).** Muted, `/input` for every key, `/speech`, `/gui/graph`:
1. `mp-rivals-battle`, timers off (guard 109 killed, Aleah teleported beside P'Cha, Backslash
   twice): B's placement "Troop placement", the attacker line; carry "Dragging 5 Musketeers. Enter
   to drop, Escape to cancel.", "Dropped 5 Musketeers"; Ready, "Place defender troops"; Ready,
   "Ready to battle"; Manual Battle, "Combat". On B's turns the acting and enemy cycles, inspect
   ("Inspecting 2 enemy Chelun") and the threat key ("Attack range: 3 Shamans at 9.5, 1.") were
   B's; on A's turns A's ("Inspecting 5 enemy Musketeers", "Attack range: 5 Musketeers at 3,
   0."). The four fixes above as noted.
2. Again with timers on (`SetMapSettings`, `TurnTimesEnabled`): "Combat", "Neurrone (1)'s turn",
   "Battlefield, acting, 5 Musketeers ...", "1 minute 30 seconds remaining"; each End Turn said
   the incoming player at a side change only, then the timer. A put on Auto Battle: A's turns said
   no name and no timer; B was named after "Round 2". B on Auto Battle to the end: "Defeat!",
   attacker row "Defeat!", defender row "Victory!"; Accept, "Adventure map", "Map, P'Cha, the
   Hermit, enemy, 40, 43, ...", "9 minutes 30 seconds remaining".
3. Regressions. `test`: manual battle (Backslash fix as above, AI turns worded for the player, no
   name), Auto Battle to "Victory!" and Accept to "Adventure map"; a quick battle to "Victory!".
   Online against one AI (Haven): a manual battle with no player name, Backslash moved and
   attacked in one press, Auto Battle to "Defeat!" with no outcome on the rows; Ready(E), "Round
   2", "Your turn". `mp-rivals` A3: A's bookmark 1 and beacon armed, a teleport said "Revealed Mud
   Huts, ..."; End Turn, Confirm: "Your turn, Neurrone (1)", "Confirm, button"; A's beacons not
   audible; B: "Adventure map", "Selected wielder Aleah Ardashir", "Map, Aleah Ardashir, ...", B's
   revealed list empty, B's beacons none; B ends, the AI plays, "Round 2", "Your turn, Neurrone",
   Confirm: "Selected wielder P'Cha, the Hermit", A's kept focus, "Game saved"; A's beacon 1
   audible again and A's 23 revealed keys intact.
4. Open: the placement hand-over ("Place defender troops") names no player, and whether the
   winner should also be said in the result page's header line; both are owner questions.
   Owner decisions 2026-12-12: the result page's header is not changed to name the winner; the rows
   do. No player is named at the pre-battle placement hand-over; the commander lines already name
   each side's player.

**Bugs from the A5 run, checked 2026-12-12 (no code change).**
1. "No battle-result line when a battle ends." What is heard: the post-battle page's header, the
   page's name, right after the last kill. `test` (manual, then Auto Battle): "... Archers deals 116
   ranged damage to 1 enemy Footman at 4.5, 7, killing 1", "Battlefield, 1, 4, Movement Cost: 3,
   Backslash moves", "Victory!", "Attacker, Cecilia Stoutheart, ..."; the owner's v1.0.2 online log the
   same with "Defeat!"; `mp-rivals-battle`, both sides on Auto Battle: "... killing 1", "Defeat!",
   "Attacker, Aleah Ardashir (Neurrone (1)), Defeat! ...". So single-player is not silent and nothing
   regressed. The narrator's own result line (`BattleResultEvent`, "Victory"/"Defeat"/"Draw") has
   never been heard: `BattleGameOverCommand` sets `IsBattleActive` false before `BattleResultCommand`
   reaches the client, so `CombatAdapter.IsPresent` is already false and `CombatEventNarrator.HandleResponse`
   drops the response (the gate is as old as the adapter). Making it speak would say the result twice
   in single-player ("Victory", "Victory!"); owner question: remove it, or speak it in hot-seat only
   (where the page's header is the map team's, not the winner's). Seen at the same moment, a stray
   "Battlefield, x, y, ..." re-read of the board cursor just before the result (all three runs).
   Removed 2026-12-12 (owner): the narrator's result line and what only it used (`BattleResultEvent`,
   its event kind and narration item, `Combat.BattleOver`, `Combat.Draw` and `Combat.Walkover`, gone
   from the template and the 13 `.po` files; `Combat.Victory` and `Combat.Defeat` stay, the adventure
   result page uses them). The post-battle page's header and A5's per-side rows say the result.
   `test`, Auto Battle to the end, before and after: "... killing 6", "Victory!", "Attacker, Cecilia
   Stoutheart, ..." (the stray board line is the next fix).
   Fixed 2026-12-12, the stray "Battlefield, x, y, ..." just before the result (single-player too).
   When the deciding blow lands the game hides the whole battle HUD and plays its Victory or Defeat
   animation (`BattleResultMenu.HandleOutcome` sets `_battleHUDContainer` inactive and starts
   `BattleOverRoutine`, which sets `_isPlayingBattleOverRoutine`), while the battle stays active until
   the game-over command arrives, about 150 to 260 frames later. A cursor on a HUD control (where
   Auto Battle's confirm leaves it) lost its node and fell onto the board, which was read as an
   arrival. `CombatAdapter.IsBattleOverShowing` reads that flag every frame (the result menu found
   once per battle under the scene root), and the combat screen is not workable while it is set
   (`GraphScreen.IsWorkable`), so the navigator adopts the fallback silently and its live watch is
   quiet. Traced per frame with `/wait`: `test` before, focus portrait to tile with the battle active,
   "... killing 1", "Battlefield, 2, 2", "Victory!"; after, the same move with the flag set and
   "... killing 6", "Victory!". `mp-rivals-battle`, both sides on Auto Battle: "... killing 1",
   "Defeat!", "Attacker, Aleah Ardashir (Neurrone (1)), Defeat! ...". Combat build 0.17-0.56 ms.
   V1.1 changelog line.
2. "You can't a..." was the end of the acting troop's readout: "acting, 6 Sheng Mandate Guard, ...
   Reach +1 Melee Range You can't attack this troop" (the owner's log, first battle of the session).
   The last sentence is the game's own troop tooltip line (`InspectBattleTroopDetails`:
   "Battle/InspectTroop/AttackPreview/CantAttack", drawn on a local turn for any troop the acting troop
   cannot attack, its own included), not cut by the mod: the next line in that log was the owner's
   Next enemy key (`combat_next_enemy_troop`, interrupting), which stopped the long readout at its
   last words. Reproduced in `test`: "acting, 15 Shield of Order, ... Shielded +50% Ranged Resistance
   You can't attack this troop", complete in `/speech`. Owner question: leave the game's line off a
   friendly troop's readout?
   Owner decision 2026-12-12: "You can't attack this troop" is the game's own tooltip text and stays
   in friendly troops' readouts.

### A6. Allies

Mostly verification; fix what fails.
- A0 (2026-12-12): the hand-over between allies has no popup and the mod names nobody.
- Acceptance (`mp-allies`): send resources and gift a town to the ally (`SendResourcePopupScreen`,
  `GiftTownPopupScreen`); the receiving player hears the notification on their turn; the
  player menu shows the ally; the AI defeats one ally (or `/eval` surrender) and "partner
  defeated" is spoken; claimed beacons notifications; win and loss screens for the team.

**Run 2026-12-12 (acceptance, done).** `mp-allies` from the Hotseat tab, muted, `/input` for every
key, `/speech`, `/gui/graph`, `DevProbe.Players()`; fixtures by `/eval` on unsaved sessions only.
- Players menu (A's turn): "Players", "Allies, Neurrone, Team 1, green", the ally a group "Neurrone
  (1), group, Team 1, dark red, friendly"; Right: the ally's treasury line, "Resource trading with
  Neurrone (1)", "Trade towns/settlements with Neurrone (1)"; "Enemies, Skylark, Team 3, red, enemy,
  Fair AI". B's turn lists A as the ally group in the same way.
- Send resources: "Send resources to Neurrone (1), Gold, button, 500, 1 of 6", Enter twice moved
  1000 gold (team 0 9000, team 1 11000; the ally's row read "Gold 11,000" after). The press says
  nothing, and the game shows nothing for a transfer either way (`SendResourcesToAllyCommand` only
  withdraws and adds; the receiver's resource bar glows only for the team in control), so nothing is
  heard on the receiver's turn.
- Gift a town: with one town, "Gift towns/settlements to Neurrone (1), Camp, Lostward, button, Can't
  gift last town, unavailable". The AI's Elk's Retreat was claimed for A (`ClaimMapEntityCommand`), then
  Lostward gifted: "Gift Camp to Neurrone (1)", "Are you sure?", Confirm, back on the Players menu; the
  sender hears nothing. B's turn: "Neurrone (1) gifted you Lostward! (Round 1)", "Neurrone (1)'s turn",
  "Selected wielder Li Jinhai", the map line; the line is in B's notifications and not A's. The other
  way (B gifts Lotus Gate on B's turn): nothing during the AI's turn (narrated to B), then "Round 2",
  "Neurrone gifted you Lotus Gate! (Round 1)", "Neurrone's turn", ...; in A's store only. The game
  posts the line only for a town originally the gifter's (`NotificationHUDListener` keys it on the
  original owner, which a gift between partners moves to the receiver): the claimed AI town gifted
  first gave no line at all. The game's text names the RECEIVER ("Neurrone (1) gifted you" to
  Neurrone (1)): the name is `ClaimedTeamId`'s, already the receiver's; the game's, not changed.
- Beacons (win condition, 3 of 5): A claimed three by `/eval`: "Claimed Beacon of Power" each, the
  game's beacon tutorial ("BEACONS OF POWER", OK), then "You claimed a Beacon of Power. You will win in
  3 rounds unless someone stops you! (Round 1)"; B's turn: "Neurrone claimed a Beacon of Power. You
  will win in 3 rounds unless someone stops you! (Round 1)", "Neurrone (1)'s turn", ..., in B's store.
- An ally defeated (`KillTeamCommand` on B during A's turn): "Defeat", "Neurrone (1) was defeated
  (Round 2)". "Partner defeated" is not reachable in hot-seat: `ReactiveAdventureMenuSystem.HandleTeamKilled`
  shows the centered "Defeat" for any local human's defeat while another local human lives, and the
  partner line only for a partner who is not a local human.
- Win: the AI team killed: "Completed Objective: Defeat all enemies (1/1)", "Skylark was defeated",
  "Victory", "Successful Objectives, Defeat all enemies (1/1)", then Statistics, Main Menu, Load game.
  Loss (fresh load, B then A killed): "Defeat", "Neurrone (1) was defeated"; "Neurrone was defeated",
  "Defeat", "Failed Objectives, Claim Beacons of Power (0/3)".
- Fixed (e2589364): the first opening of the Players menu after a load said "Enemies, Neurrone, Team 1,
  green, 1 of 3" for the ally: the rows were ordered by drawn top, which is the previous layout until
  the canvas rebuilds; now by the sibling index `AdventurePlayerMenu.Show` sets. After: "Allies,
  Neurrone, Team 1, green, 1 of 2". Build 0.04-0.12 ms. V1.1 changelog line (single-player allies too).
- Found, not fixed: on the receiver's turn the game's notification is said before the mod's "{0}'s
  turn" (the HUD reloads its entries inside the same turn dispatch, before the listener that names
  the player); owner question whether the name should come first.
  Owner decision 2026-12-12: the order stays as the game raises them.
- Checked 2026-12-12, "Defeat" heard by the surviving player when a hot-seat ally is killed: the game
  draws it. `ReactiveAdventureMenuSystem.HandleTeamKilled` shows the centered "Defeat"
  (`Adventure/PostAdventureMenu/DefeatTitle`) for any local human team killed while another local
  human lives, whoever is looking; `mp-allies`, B killed on A's turn: `CenteredNotification(Clone)`
  drew "Defeat" on A's screen and the mod said "Defeat", "Neurrone (1) was defeated (Round 1)". The
  game's text, so it stays; no code change.
- Fixed 2026-12-12 (owner: match the game), a send said nothing. The game answers the sender's
  press with a sound and an amount it draws over the popup for two seconds ("-500" sent, "500"
  asked for: `SendResourcePopup.SendResourcesToTeam` instantiates an `AddResourceTextAnimation`
  under the popup in the click), and the receiver gets nothing. The press now says that drawn text,
  read from the animation the click created (the popup's animations compared before and after the
  native click, on the press only); a refused press draws none and says nothing. The rows' own
  values were already watched, so a send that leaves too little is followed by the game's reason.
  `mp-allies`, A to B: Gold Enter "-500", Enter "-500"; Celestial Ore Enter "-1" twice, the third
  "-1", "Not enough of this resource"; a fourth press silent (unavailable). Before: nothing on any
  press. Popup build 0.036-0.041 ms. The receiver hears nothing, as before. V1.1 changelog line
  (single-player AI allies use the same popup). Asking an AI ally (a new unsaved hot-seat game on
  Haven, the AI moved to team 1 in the lobby): Gold "500", then the ally's watched stock "9500";
  again "500", "9000"; Celestial Ore "1", "2"; "1", "1"; "1", "Not enough of this resource".

### A7. Save and resume a hot-seat game

- A0 (2026-12-12): `POST /loadsave <name>` loads a hot-seat save from a running hot-seat
  session and resumes it in hot-seat; `DevProbe.Saves()` does not list hot-seat saves.
- Acceptance: save `mp-rivals` mid-turn through the pause menu, quit to the main menu, load it
  with "Load as hotseat" through the mod's load screen, play a hand-over. The lobby step for a
  loaded game, if there is one, read in full.

**Run 2026-12-12 (acceptance, done, no code change).** Muted, `/input` for every key:
- `mp-rivals` loaded, turn timers on by `/eval` (base 150 s, per wielder and town 0). A ended,
  "Neurrone (1)'s turn", "Selected wielder Aleah Ardashir", the map line, "2 minutes 30 seconds
  remaining". On B's turn: Kingdom, Game Menu, Save Game ("Saved as Hotseat game", the three hot-seat
  saves listed, "Save Game, editable, New_Save_..."); the name set to `mp-rivals-a7` by `/eval` (the box
  takes the game's keyboard), Save: "Game saved", "Adventure map". `mp-rivals-a7` is a new hot-seat
  save (round 1, B's turn, timers on); nothing was saved over.
- Game Menu, Quit to Main Menu, "Are you sure?", Confirm; the main menu. Load Game, Hotseat tab,
  "mp-rivals-a7, button, Saturday, December 12, 2026 6:48 PM, 1 of 13", Enter "selected"; details
  "Haven, ... Hotseat, Players: 3, Round: 1. Play time: 5 minutes, 59 seconds."; buttons "Delete",
  "Load as online", "Load", "Cancel". The game draws no "Load as hotseat": in the Hotseat tab its
  `LoadGameButton` reads "Load". Load: there is NO lobby step for a hot-seat load; straight to the
  loading page (tip, "Loading progress, 100 percent", "PRESS ANY KEY TO CONTINUE"), Enter on the
  prompt: "Adventure map", "Map, Aleah Ardashir, friendly, selected, ..." - B's turn resumed.
- After the load every per-player store started empty, as A3 said (B's revealed, beacons and
  notifications empty, cursor on Aleah). Nothing names whose turn it is after the load: the game
  shows no popup, and the map line is the first thing said (owner question below).
- Timer after the load: the server reset the turn to 150 s ("Map settings updated, turn timer reset
  to 150"); the first line was "2 minutes remaining", said when the first periodic sync (every 10 s)
  reached the map after the loading page; Ctrl+T said nothing before it. B ended the turn, the AI
  played: "Round 2", "Neurrone's turn", "Selected wielder P'Cha, the Hermit", the map line, "2 minutes
  30 seconds remaining", "Game saved".
- Timers off by `/eval`, A ended: "Your turn, Neurrone (1)", "Confirm, button"; Confirm: "Adventure
  map", "Selected wielder Aleah Ardashir", B's kept End Turn focus, "Game saved". Stores: each
  player's own, nothing of the other's.
- Not verified: "Load as online" (Part B, B8); a physical key on the loading page.
- Owner question: should the mod name the player whose turn a loaded hot-seat game resumes on
  ("{0}'s turn", as at a hand-over the game does not name)? Today the first line is the map's.
  Owner decision 2026-12-12: no "{0}'s turn" line when a hot-seat save is loaded.

### A8. Player documentation

A multiplayer page in `docs_src/src/`: hot-seat, what follows each player and what is shared,
turn timers and the hotkey, the host settings menu. Extended in B10.

**Done 2026-12-12.** `docs_src/src/multiplayer.md`, after Combat in `SUMMARY.md`: Hot-Seat Games
(Handing Over, Whose Turn It Is, What Belongs to Each Player, AI Turns, Turn Timers, Host Settings,
Battles Between Two Players, Allies, Saving and Loading) and Online Games (works where it matches
hot-seat; chat, pings, spectating and disconnects not covered yet). Every key named was checked
against `AccessibilityActions` (Ctrl+T, Enter, Tab, Right, the troop keys) or the existing pages
for the game's own (E, F6). One V1.1 headline line in the changelog. `mdbook build docs_src`
builds without errors.

---

## Part B: online, needs a second copy

### B0. Prerequisites

- A second copy: another PC (or VM) with a second account, or a second store's copy if
  cross-store play works.
- Two copies on ONE machine need two dev server ports. The port is set only by the
  `SOCACCESS_DEV_PORT` environment variable today, and a Steam launch relaunches the game
  without the launcher's environment, so both copies would ask for 8772. A loader config key
  for the port fixes that; it is a loader change and needs a game restart. One copy runs with
  speech muted.
  **Port: done (2026-12-12, `3cc3737f`).** `[Dev] devPort` in the loader config
  (`SOCACCESS_DEV_PORT` still overrides it), `run-game.ps1 -Port` and `wait-game.ps1 -Port`.
  Run in the game: `run-game.ps1 -NoSpeech -Port 8773` answered on 8773 (`wait-game.ps1 menu
  -Port 8773` in 22 s), 8772 refused the connection, and the log said "Dev server listening on
  http://127.0.0.1:8773/"; `POST /quit` to 8773 ended it. The config keeps `devPort = 8773`
  after that run, but the next `run-game.ps1` without `-Port` writes 8772 back: it answered on
  8772, 8773 refused, and the log named 8772. Since 2026-12-13, `run-game.ps1` counts only
  the processes of the install it launches, and `run-game.ps1 -Second` launches the second copy
  (`docs/second-copy.md`), so both copies start through it.
- A fixture: an online game between the two copies on the smallest map, saved as
  `mp-online` (host side). Haven (64x64) served for every hot-seat fixture.
- Setup: **done (2026-12-13)**. The second copy is the Epic install at
  `D:\games\epic\SongsOfConquest` on this machine, set up and launched as `docs/second-copy.md`
  says (how to make a second install ready, launch it, and undo it). In short: Unity's
  single-instance check matches copies by the last 30 characters of the executable's path, so
  `single-instance=` is removed from the Epic copy's `boot.config`; both copies would share
  saves, settings and logs under `LocalLow\Lavapotion\SongsOfConquest`, so
  `rename-product.ps1` renames the Epic copy's product to `SongsOfConques2`
  (`restore-product.ps1` undoes it); the mod is copied over from the Steam install, and the Epic
  copy's dev server listens on 8773. Its path is the optional `SecondGameDir` in
  `GamePaths.props`: the build then deploys to both copies, and `run-game.ps1 -Second` launches
  it (either order works). A separate Epic
  account means the one-account limit does not arise.
  Run in the game 2026-12-13: both copies ran at once, each answered on its own port, the main
  menu moved with `ui_down`/`ui_up` on both, the changelog read the same on both, and each quit
  through Quit to Desktop.

**Run 2026-12-14 (done).** The online session and the `mp-online` fixture. Driven through
`/input`, `/eval`, `/type`, `/speech`, `/gui/graph`, `/gui/unity` and `/screens` only; no mod code
changed.
- Both copies built and deployed by one `dotnet build`, started with `run-game.ps1 -NoSpeech
  -NoWait` (Steam, 8772) and `run-game.ps1 -Second -NoSpeech -NoWait` (Epic, 8773); both reached
  their main menus (45 s, then 4 s more) and both dev servers answered `/screens`. Versions
  matched: `1.12.22_5130_f0d20c566d`, `master_steam_release` and `master_egs_release`.
- Host (Steam): Multiplayer > Host online game, Conquest maps, `/type Haven` in the table,
  Confirm. The lobby is invite-only, region Asia, with game code AY5BH on its "Copy game code"
  button. Join (Epic): Multiplayer > Join with game code; the code was set with
  `((IInputDialogAdapter)((MessageDialogScreen)Current).Live).InputField.InputFieldValue` from
  `/eval` (the box takes the game's keyboard), then Join. The Epic copy joined at once as
  "Player 0001" on team 2. The host added an AI on slot 3, turned Simultaneous turns off in Game
  settings, both pressed Set Ready, and the host pressed Start Game!. Both copies reached the
  adventure map with no "press any key" step left for the dev server.
- Fixture `mp-online`, saved on the host through Kingdom > Game Menu > Save Game (the name set by
  `/eval` as for the hot-seat fixtures): `%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConquest\Savegames\Online\mp-online.sav`.
  Haven, round 1, the host's turn (`CurrentTurnStyle` Strict, `CurrentTurn` 0). Teams:
  Neurrone (host, Steam, team id 0 / lobby team 1, Barya, Sanaz Trueweight at 14,49), Player 0001
  (Epic, team id 1 / lobby team 2, Rana, Itchamo, Marsh Seer at 50,11), Holstein (Fair AI, team
  id 2 / lobby team 3, Lord Sheng Kuang at 50,49), slot 4 empty. Settings: strict turns, turn
  timers off, Humans fight for hostiles on (the default), invite-only, Mixed Factions off, the rest
  default. The client keeps no save: `LocalLow\Lavapotion\SongsOfConques2` has no `Savegames`.
- Each side: the host's End Turn is "End Turn (E)" with the Multiplayer settings button beside it;
  the client reads "Hold on... button, unavailable" on the host's turn, `LocalTeamInControlId` 1,
  `IsCurrentLocal` false, `LocalTeamCount` 1. The turn order on both is Neurrone, Player 0001,
  Holstein (Fair AI).
- Loading it back (from the source, NOT yet run): online saves list under the load menu's
  Online tab, which the menu opens on in an online session (checked: `mp-online` first, then
  the A0 autosaves); `DevProbe.Saves()` does not list them. Loading one never resumes the game
  directly: `GameLoader` hosts a new online lobby for the loaded game
  (`HostOnlineGameType.LoadedGame`, a fresh game code), the other copy joins it with that code
  and takes its seat, and the host starts it. `POST /loadsave mp-online` should work from a
  running online session (the menu opens on the Online tab); from the main menu it needs the
  Online tab first, as the Hotseat tab does for the hot-seat fixtures. The route's wait for the
  "press any key" screen covers five minutes, so the lobby must be started within that.
- Surprising: no Epic sign-in was needed. The Epic copy started directly runs as the game's Epic
  fallback platform (`CurrentVendor` `EGSFallback`, empty network id) and still joined a Steam
  host over Photon. No cross-play option exists on PC: the host's lobby takes the first realm
  `GetAvailableCrossplayRealms` answers (Everyone when the Steam cross-play privilege is granted).
  Both copies kept running in the background with neither window in front.
- Both copies were left running in the online game, on the host's round 1 turn (see the report of
  this run for their state).

Mod bugs seen (not fixed):
1. Client lobby: Mixed Factions reads "checkbox, checked" on the joining copy while the game draws
   its client-only OFF button and the lobby settings say "Mixed Factions No". The adapter reads the
   host's hidden toggle (`MixedFactionsItem.IsChecked` is `_toggle.ToggleValue`) instead of which
   client button is shown, and offers it as an enabled checkbox.
2. Lobby Game settings: on return from the settings page the button was spoken with the old
   summary ("Simultaneous turns Yes") once; the graph a moment later read "No".
3. Lobby Game settings page: the Name field's tooltip is spoken as the raw key
   "Lobby/MapSettings/GameName/Tooltip", and the Simultaneous turns tooltip ends mid-sentence
   ("... take their turns at the same"); whether either is the game's own text was not checked.

**Bug 1 fixed (2026-12-14).** Facts, in a new online lobby (code ASR69, Haven, the Epic copy
joined): the client draws only `MixedFactionsClientOFF` (`/gui/unity`; the host toggle's container
`MixedFactionsHostToggle` is inactive), and the crop shows "Mixed Factions" dimmed with the game's
"off" mark. `LobbyMapSettings` gives the client's ON and OFF buttons details for their tooltip and
no click handler, and refreshes the hidden host toggle only on the host. Before, the client heard
"Mixed Factions, checkbox, checked, Towns and settlements ... 4 of 7" and Enter was offered. The
adapter now reads the host toggle only while its container is drawn; otherwise checked is which
client object is drawn, and the control is unavailable (Focus selects the drawn client button,
Toggle does nothing). After: "Mixed Factions, checkbox, not checked, unavailable, ..." on the
client; the host turned it on and the client read "checked, unavailable" with the summary "Mixed
Factions Yes"; Enter on the client said nothing and changed nothing; the host still reads and
toggles it as before ("checked", "not checked"). Every other drawn control of the client's lobby
(`/gui/unity` interactable) matched the graph: the host's row locked, its own row's faction,
colour, team and player settings enabled, starting wielder locked, Game settings unavailable.
Lobby build 0.16 ms on the client, 0.17 to 0.24 ms on the host.

**Bug 2 fixed (2026-12-14).** Reproduced on the host: Simultaneous turns unticked, Confirm, and
the mod said "Online Conquest", "Game settings, button, Online Settings ... Simultaneous turns Yes
..."; the graph read "No" a moment later. Cause, from the running game: on the frame Confirm is
pressed both the lobby facade's `MapSettings` and the button's `LobbyMapSettingsDetails` still
hold the old value, and both flip together when the lobby server's answer arrives
(`SetMapSettingsLobbyCommand` assigns its `NewSettings` to the facade, then
`OnMapSettingsChanged` redraws the summary), 3 frames later here; the lobby was arrived on before
that. Fix: the page's Confirm first records the facade's current settings object on the lobby
adapter (`SettingsConfirming`), and the lobby's existing arrival hold (the one a dropdown pick
uses, up to 60 frames, ended by the readout changing) also holds while that object is still the
game's (`SettingsAnswerPending`), so a lobby whose answer is already in is not held. After:
"Online Conquest", "Game settings, button, ... Simultaneous turns No ..." once, and again with
Yes; a Confirm with nothing changed is still said once the answer is in; Cancel speaks at once.
Settings page build 0.058 ms.

**Bug 3: the game's own text, nothing changed (2026-12-14).** Each tooltip was drawn by the game's
own tooltip system on the host's Game settings page (`NativeTooltipUtility.ShowVisualTooltip`,
the call the navigator makes on focus) and cropped with `crop-shot.ps1`: the Simultaneous turns
tooltip box reads "If enabled, all human players will take their turns at the same" and the Name
field's box reads "Lobby/MapSettings/GameName/Tooltip". The game's localization answers exactly
these (`GetText("Lobby/MapSettings/SimultaneousTurns/Tooltip")` is the cut sentence, and
`GameName/Tooltip` has no entry, so `GetText` returns the key); `MenuFactoryController.AddInputField`
uses `GetTooltip`, not `TryGetTooltip` as toggles do, so the field carries the key. The mod
speaks what the game draws.

### B1. Disconnect menu

`OnlineClientMenu` ("Common/ClientDisconnectMenu/..."), opened on disconnect, desync, host
migration and loading into an unsynced game. Each player's row: name, coop or defeated or AI,
connected or disconnected; the host's Kill and Set as AI buttons; Save and quit; Quit; the
confirmation questions.
- Acceptance: quit the second copy mid-turn; the host hears the menu, sets the dropped player
  to AI, then repeats with Kill, then with Save and quit; the client side's view of a host that
  drops (host migration).

**Run 2026-12-14 (done).** Muted, both copies, driven through `/input`, `/eval`, `/speech`,
`/gui/graph`, `/gui/unity` and `/screens`.

Facts, from the source and then the running game:
- `OnlineClientMenu` is opened by `AdventureMenuSystem.ShowOnlineClientMenu` (it hides every
  menu, the pause menu and the HUD first) from `ReactiveAdventureMenuSystem` on
  `OnClientDisconnected`, `OnHostMigrated` and a client sync state of NotSynchronized or
  SynchronizingAdventure; in a battle `BattleMenu` opens its own copy on the same three. It is a
  lazy adventure menu (`IAdventureMenuProvider<IOnlineClientMenu>`, `MiscCanvas`); the battle's
  copy comes from a context prefab `BattleSceneInstaller` binds. It closes itself once no living
  human is disconnected or unsynchronised, on game over, and after Kill or Set as AI in a battle.
  It registers no cancel: Escape does nothing.
- Both of the client's ways out open it on the host: Kingdom > Game Menu > Quit to Main Menu, and
  `POST /quit` on 8773. The host first hears the game's notification "Player 0001 disconnected
  from the game. (Round 1)" (on the map only, not in a battle).
- What it draws (host, `/gui/unity`): title "Online Client Status"; "One or more clients
  disconnected. You need to decide what to do in order to proceed." (from the source, a client
  that is not the host gets `ClientDescription` and an unsynchronised client
  `WaitingForClientsToSync`; neither was seen); one row per non-neutral team with the team
  number, the name (the game's own "Holstein (AI Player)", or the defeated form), the status
  "Connected" / "Disconnected" / a sync state, the faction banner, the partnership badge (tooltip
  "Team / Belonging to Team 2") and a ready mark; Kill and Set as AI on a living disconnected
  human's row, host only; "Quit to Main Menu" for everyone and "Save Game & Quit to Main Menu" for
  the host, both unavailable for the first five seconds. Kill and Set as AI ask nothing. Quit asks
  "Are you sure?" / "This will disconnect you from the game and return back to the main menu",
  Save and quit "Are you sure?" / "This will create a save game and return back to the main
  menu", both Yes / No through `IMenuSystem.AskQuestion`.
- Before: nothing covered it. `/screens` showed only `AdventureMapScreen`, which the game had
  emptied to the tile and the chat button by hiding the HUD; nothing of the menu was said or
  reachable.

Fix: `DisconnectMenuScreen` (key `disconnect-menu`, layer 39) over `adapters/DisconnectMenu.cs`.
Sources: `LazyMenus.FromScene<IOnlineClientMenu>` on the adventure scene, and
`ScreenSource<OnlineClientMenu>.FromSubContainer` on the battle scene; present while the menu's
`_isOpen` is set and its container is drawn; one adapter per opening. The screen name is the
drawn title; one stop holds the description, the rows and the bottom buttons. A row is the drawn
name, the drawn status and "Team N" (the existing `Screens.TeamValue`, as the kingdom's player
list says it); a row with Kill and Set as AI is a collapsed group, as in the kingdom's player list
(Right opens it). Every button is the game's `UIButton` clicked natively; the questions are
`MessageDialogScreen`'s. No new spoken text. The faction is not read (the row says it only as a
banner image with a tooltip). Build 0.035 to 0.043 ms on the map and in a battle (the `/eval`
recipe, several runs).

Results:
- Opening (client quit to menu, the screen hot-reloaded over an open menu, and again from a fresh
  open after `POST /quit`): "Online Client Status", "One or more clients disconnected. You need to
  decide what to do in order to proceed. 1 of 6"; then "Neurrone, Connected, Team 1", "Player
  0001, group, Disconnected, Team 2, collapsed", "Holstein (AI Player), Connected, Team 3", "Quit
  to Main Menu, button" (", unavailable" in the first five seconds), "Save Game & Quit to Main
  Menu, button"; Right on Player 0001: "Kill, button, 1 of 2", "Set as AI, button, 2 of 2". Quit
  and Save and quit each read their question ("Are you sure?", the description, No, Yes); No
  returned to the menu ("Online Client Status", the button).
- Set as AI: "Player 0001 is now controlled by a Fair AI (Round 1)", "Adventure map", the map
  line. End Turn: the AI played teams 2 and 3, "Round 2", "Your turn", "Confirm, button".
- Kill (after `POST /quit` on 8773 and a new session): "Player 0001 was defeated (Round 1)",
  "Updated Objective: Defeat all enemies (1/2)", "Adventure map". End Turn: "Round 2", "Your turn".
- Save and quit: Yes said "Adventure map", the map line and "Game saved" while the game saved
  with the menu hidden, then "Main menu". The game names the save itself, `{map}_ONLINE_ROUND_{round}`
  with a 0-based round: `Savegames\Online\Haven_ONLINE_ROUND_0.sav` (new; `mp-online` untouched).
- The host drops (host quit to the main menu, client connected): the client heard "Player 0001
  is the new host of the game. (Round 1)", then the menu with "Neurrone, group, Disconnected,
  Team 1" and the host's buttons: the game migrates the host to the remaining human, no third
  player needed. The new host set Neurrone as AI ("Neurrone is now controlled by a Fair AI"); the
  AI played the turn and the client got "Your turn".
- In a battle (a hostile spawned beside the host's wielder and attacked; with Humans fight for
  hostiles on the client was the defender), the client quit to the menu from its battle Game
  Menu: the host heard "Online Client Status" and the same rows over `CombatScreen`; Set as AI
  closed it ("Combat", the board line) and the battle went on to its result and the map.
- Each new session: `POST /loadsave mp-online` (from the main menu after the Online tab) opens a
  new lobby with a new code, the client joins by code and takes its seat, both Set Ready, Start
  Game!; no "press any key" step on either copy.

Not fixed (not multiplayer-specific, or the game's own):
- Quit to Main Menu's question from the pause menu is read "Are you sure? 1 of 3" with no
  description, and after Confirm "Game Menu", "Quit to Main Menu, button" is said again while
  the game unloads (single-player too).
- Save and quit speaks the map line while the game saves, because the game hides the menu before
  saving and the map is on top for that moment.
  **Checked 2026-12-14, left as it is (no run).** From the source: `HandleSaveAndQuitClicked`
  calls `Hide()` (which clears `_isOpen`, the container and `_async`) before
  `IGameSaver.SaveAs`, and the save and the following `AbandonGame` run in a local UniTask.
  `GameSaver` keeps no saving state (only an `OnGameSaved` event), and the scene loader stays
  `None` until the save is done, so nothing the game holds marks that window; only a Harmony
  patch on the click could, and a patch is not a source of UI state (AGENTS.md). "Game saved" is
  the game's own notification (`AdventureMenuSystem.HandleGameSaved`) and confirms the save, so
  it is right to say. The cost is one extra "Adventure map" and the map line before "Main menu".
  Not rerun: in round 1 the game would name the save `Haven_ONLINE_ROUND_0`
  (`{map}_ONLINE_ROUND_{CurrentRound}`), which exists from B1's run, and the run would overwrite it.

**Faction in each row (2026-12-14, owner's request).** The game draws a row's faction only as its
banner, whose tooltip details are `FactionLobbyDetails { TitleKey = faction.NameKey }`
(`OnlineClientMenuEntry.Initialize`). `DisconnectMenu.Row.Faction` reads those details and
localizes the title through the row's own handler; the screen adds it after the name as
`Screens.FactionValue` ("{0} faction", 13 translations). The collapsed Kill and Set as AI group is
unchanged. Before: "Neurrone, Connected, Team 1". After, on the host (a new Haven game, the client
quit): "Neurrone, Yulan faction, Connected, Team 1", "Player 0001, group, Barony of Loth faction,
Disconnected, Team 2, collapsed", matching that session's lobby choices (Yulan for the host,
Random for the client; the dump's two banner tooltips were "Yulan" and "Barony of Loth", not tied
to rows by position); on the client (`mp-online` loaded through a new lobby, the host quit): "Neurrone,
group, Barya faction, Disconnected, Team 1, collapsed", "Player 0001, Rana faction, Connected, Team
2", "Holstein (AI Player), Yulan faction, Connected, Team 3". Build 0.034 ms (host), 0.042 to
0.052 ms (client).

### B2. Chat in a real game

Built and spoken already, never run between two machines. Acceptance: messages both ways on
the map and in combat, the all and team choice, unread state on the button.

**Run 2026-12-14 (passed, no code changed).** Both copies on the same mod build (one `dotnet
build` deployed the same DLL to both, md5 `c728fa31...`; logs "Mod loaded ... as
SongsOfConquest.Access-r11" on the Steam copy and "-r8" on the Epic copy), muted, in an online
game loaded from `mp-online` (code ADEEA): host Neurrone (Steam, 8772, team 1), client Player
0001 (Epic, 8773, team 2), Holstein Fair AI (team 3), round 1, the host's turn. Driven through
`/input`, `/eval`, `/speech`, `/gui/graph`, `/gui/unity` and `/screens`.

Facts, from the source and then the running game:
- Opening: the game's `Common/ToggleChat` is `O` (`DevProbe.GameBindings("o")`), registered by
  `ChatButtonBehavior` at `InputLevel.Default` and calling the same `HandleButtonClicked` as a
  click on the chat button; the mod claims no `O`, so the key reaches the game. The map draws the
  button in the kingdom bar (`adventure-map:chat`, "Chat, button, Open the chat, 7 of 7"), the
  battle HUD in its menu stop (`combat:chat`, "Menu, Chat, button, Open the chat, 1 of 2"). A
  physical `O` was not pressed (no `POST /key`); invoking `HandleButtonClicked` from `/eval` in a
  battle said "Chat", "Message, editable, 11 of 13", the same as Enter on the button.
- The window (`ChatWindowBehavior`, `ChatScreen`): one stop, the history oldest first (each line
  as the game renders it, "[All] Neurrone: Hello from the host"), "Send to, combo box, All", the
  "Message" field (where the cursor starts), Send and the mod's Close. The channel is the
  window's dropdown, All or Allies (`Chat/All`, `Chat/Allies`); the game remembers the choice
  per team per window, and the battle's window starts on All again. `Common/ToggleChatType`
  (Tab) cycles it in the game; the mod's combo box does it through its drop list.
- A message arriving: `ClientChatSystem.OnTeamReceivedMessage` for every recipient team; the
  window redraws its history and plays `Chat_ReceivedNewMessageWhileActive` or `...Inactive`.
  Nothing else draws the text: with the window closed a sighted player hears the sound and sees
  nothing until the window is opened. The mod reads the line as it lands when the window is
  open, and says "New chat message" when it is closed (`ChatPatches`).
- An Allies message: the server sends it only to the sender's partnership
  (`ChatCommand.ResponseBuilder`); the window prefixes it "[Allies]".
- Unread state: the button's badge (`badgeTransform`, flashing once a second) is set by
  `CheckBadge` from `HasTeamUnreadMessages`. The window's `HandleNewMessage` runs FIRST (the
  invocation list is `ChatWindowBehavior.HandleNewMessage | ChatButtonBehavior.HandleNewMessageReceived`)
  and its `Refresh` reads the history through `GetMessagesForTeam`, which marks it read
  (`TeamChatContainer.ReadMessages`), so by the time the button checks there is nothing unread.
  In this game the badge never lights: after messages arrived with the window closed,
  `_showBadge` was false and `HasUnreadMessages()` false on both copies, on the map and in a
  battle, and the crop of the client's battle chat button showed no badge. The mod's button
  label follows the same state, so it stays "Chat" (the "unread messages" label cannot come up
  in an online game with one human per copy).

Results (what each copy said):
- Map, host to client: the host opened the chat (Enter on the button: "Chat", "Message,
  editable, 2 of 4"), the text was put in the box from `/eval` (`Live.InputField.InputFieldValue`,
  as B0's game code: the box takes the game's keyboard), Down, Enter on Send: host "[All]
  Neurrone: Hello from the host"; client, chat closed, "New chat message". The AI answered by
  itself ("glhf"): host, chat open, "[All] Holstein: glhf"; client "New chat message" again.
  The client then opened the chat: "Chat", "Message, editable, 4 of 6", with both lines above.
- Map, client to host: client "[All] Player 0001: Hello from the client"; host with the chat
  open "[All] Player 0001: Hello from the client"; with it closed (a second message) "New chat
  message".
- Enter in the box: the client's Enter on Message said "editing"; the text was set on the TMP
  field and the field's own Enter was reproduced from `/eval` as `TMP_InputField.OnUpdateSelected`
  does it (`m_ReleaseSelection`, `SendOnSubmit`, `DeactivateInputField`, read from the decompiled
  TMP). Client: "[All] Player 0001: Enter as TMP does it" and nothing else; the edit ended
  without a word, the box was empty and released, the cursor stayed on Message; host "New chat
  message". A physical Enter was not pressed.
- All against Allies on the map: the host chose Allies (Enter on Send to: "All", "Send to",
  "All, selected, 1 of 2"; Down "Allies, 2 of 2"; Enter "Chat", "Send to, combo box, Allies") and
  sent: host "[Allies] Neurrone: Team only from the host"; the client (an enemy) said nothing and
  its history did not hold the line. An allied session was not made: delivery to an ally is the
  same `OnTeamReceivedMessage` path every message takes here, and the server's recipient list
  is the only difference.
- Battle: a `RandomHostile` spawned beside Sanaz (14,48) and attacked through
  `AttackCommanderCommand`; Manual Battle; the client got "You have been selected" and controlled
  the hostile (its countdown ran out on "Set as AI (1)" and it was the defender, "Defender,
  Player 0001"). Host to client: host "[All] Neurrone: Host in combat"; client "New chat
  message". Client to host: client "Chat", "Message, editable, 9 of 11" (the same history,
  through the adventure team the battle hands chat to), then "[All] Player 0001: Client in
  combat"; host, chat open, "[All] Player 0001: Client in combat". Host Allies in the battle:
  "[Allies] Neurrone: Team only in combat"; client silent, not in its history.
- The battle was left by the host's Quit to Main Menu (no surrender); the client got the
  disconnect menu and quit to the main menu too (not Save and quit). `mp-online` and
  `Haven_ONLINE_ROUND_0` are unchanged.

Open decision (owner): a message arriving while the chat is closed says "New chat message", not
who sent it or what it says. The game shows nothing either (a sound, no badge, the text only once
the window is opened). Options: (a) keep "New chat message"; (b) say the line as it is said with
the window open ("[All] Player 0001: Hello"); (c) say "New chat message" and then the line.

Seen, not changed:
- Enter on a combo box says the current value before the list's name ("All", "Send to", "All,
  selected, 1 of 2"): the shared combo box's acted state, the same on every combo box.

**Owner decision (b), done 2026-12-14.** A message arriving while the chat is closed is read as it
is read with the window open: the line the window renders for it (`ChatAdapter.SpokenLine`, which
the open window's `ChatScreen.RefreshAndAnnounce` now uses too), never interrupting, and not for
the player's own lines. Neither path writes a review buffer: the open window's line never went to
the notifications buffer and the closed one does not either; both stay in the window's history.
`Screens.NewChatMessage` had no other user and is removed with its 13 translations (update-pot,
validator passes). No screen build changed (the patch and the hook-called method only).
Run (muted, `mp-online-allies`, code AVM6D, logs "-r14" Steam and "-r12" Epic, sent through
`ChatSource.Current` `Open`, `InputField`, `Send` from `/eval`):
- Host to client, client closed: client "[All] Neurrone: Closed window test", then the AI's
  answer "[All] Kaige: glhf"; host, window open, each line once.
- Client to host, host closed, two lines sent in one frame: host "[All] Player 0001: Second of
  two", "[All] Player 0001: First of two", each once, queued without interrupting; the game
  delivered them in that order and both windows' history holds them in that order too, so the
  lines are said in the order the game draws them.
- Host to client, client open: client "[All] Neurrone: Open window test" once.

### B3. Pings

Receiving: speak "<ally> pinged <place>" with a key to jump the cursor there. Sending: a key
that pings the map cursor's tile through the game's own `IMinimapPingManager.Ping(x, y)`, which
is what the minimap's right click calls. Acceptance: pings both ways between allies; an enemy
never hears one; the quarter-second limit.

**Run 2026-12-14 (done).** Muted, both copies on the same build (logs "-r13" Steam, "-r10" Epic),
driven through `/input`, `/eval`, `/type`, `/speech`, `/gui/graph` and `/screens`.

Facts, from the source and then the running game:
- `MinimapPingManager` is bound in the adventure scene only online (`AdventureSceneInstaller`),
  and only acts while the remote config `co-op.enableMiniMapPings` is on (read `_isEnabled`
  true in both sessions). `Ping(x, y)` drops a call made within 0.25 s (realtime) of the last
  one without a word, then sends message 85 carrying the sender's team and the tile (one byte
  each) to the client of every human team in the sender's partnership, the sender's own client
  included. `OnPingReceived` hands the receiver the team and the tile; `MinimapHUD.HandlePartnershipPing`
  draws a ping in the sender's colour on the minimap and plays `Adventure_Minimap_PartnerPing`
  only when that team is in partnership with the team in control. Nothing else draws or says it.
- Enemies never receive one: the server is not asked to send it to them. In `mp-online` a raw
  handler on the host's `OnPingReceived` caught nothing when the enemy client pinged.
- The sender hears its own ping back (the game draws and sounds it on the sender's minimap too).
- No Harmony patch: the map adapter subscribes to `OnPingReceived` while the map is on the stack
  (`AdventureMapAdapter.Pings.cs`, released in `DetachEvents`/`Dispose`), makes the minimap's
  partnership check, keeps the tile as `LastPingTile` and publishes `MapPingEvent`.

Design: `G` on the map node pings the cursor's tile through `IMinimapPingManager.Ping`; `Ctrl+G`
jumps the cursor to the last ping heard, remembered for `Backspace` as a bookmark jump is (`G`
was unbound by the game and the mod; `Ctrl` jumps as `Ctrl+number` does). Both are claimed only
when the game has a ping manager, so offline the keys do nothing. The place is the tile as the
cursor reads it, from the receiver's own view. An ally's ping says "{0} pinged {1}" and goes to
the notifications buffer; the game's echo of the player's own says "Pinged {1}", which is the
confirmation `G` gets (G says nothing itself, as the game shows nothing but the echo); "No ping
to jump to" for `Ctrl+G` before any. Five new strings, 13 translations. Map build 0.27 ms on both
copies (warm), unchanged code path.

Results (what each copy said):
- Allies (`mp-online-allies`, code AVM6D): host `G` on 14,49: host "Pinged Baron Silverlink,
  friendly, selected, Movement: 12 / 12, reachable, 14, 49, Dirt road, north east south west,
  Movement cost: 0."; client "Neurrone pinged Baron Silverlink, friendly, Dirt road, n e s w, 14,
  49."; client `Ctrl+G` "Baron Silverlink, friendly, Dirt road, n e s w, 14, 49. Baron
  Silverlink Level 1 Allies ...", `Backspace` back to its wielder at 50,11. Client `G` on 50,10:
  client "Pinged Dirt road, reachable, n ne s nw, 50, 10."; host "Player 0001 pinged 50, 10, Dirt
  road, north northeast south northwest."; host `Ctrl+G` and `Backspace` the same way. With the
  client's Game Menu open, a host ping still said "Neurrone pinged Dirt road, ne e se w, 13, 49.";
  the client's notifications buffer held every ally ping.
- Enemies (`mp-online`, code ABLWH): host `G`: host "Pinged Sanaz Trueweight, ..."; client
  nothing. Client `G`: client "Pinged Itchamo, Marsh Seer, ..."; host nothing, and the raw
  handler above saw no message.
- The limit: two `G` presses in the same frames (parallel `/input`) and two `Ping` calls in one
  frame from `/eval` each gave one ping on both copies; presses a second apart gave two.
- `Ctrl+G` on a fresh map (after a reload) said "No ping to jump to".
- Found and fixed (multiplayer only): the first run said "<sprite name=Icons-Font-PlatformIconAgnostic>
  Neurrone pinged ..."; the platform name carries its icon as a sprite tag, now cleaned with
  `SpokenLines.Clean`.
- Not run: `G` in a hot-seat or single-player game (no ping manager is bound there, so the keys
  are not claimed; from the source).

**Ctrl+G silent with no ping (2026-12-14, owner decision).** With no ping heard, `Ctrl+G` now leaves
the cursor where it is and says nothing (`AdventureMapGrid.JumpToPing`); `Events.NoPing` is removed
with its 13 translations (update-pot, validator passes), and the multiplayer page says so. No
screen build changed (a key handler only). Run on the host in `mp-online` (code AMG45, logs "-r30"
Steam, "-r27" Epic), right after the reload: `Ctrl+G` answered `consumed` with no speech and the
cursor stayed on 15,49 (`/gui/graph`); `G` on 15,48 said "Pinged Small Build Site, friendly, ...,
15, 48.", the cursor moved north, and `Ctrl+G` jumped back with "Small Build Site, friendly, ...,
15, 48. Orepoint – Small Build Site".

### B4. Simultaneous turns

Facts first: what the game does when a battle is refused because an ally in your simultaneous
group is fighting (`TeamInteractionState.SimTurnCannotBattle`); whether anything is said when
simultaneous turns end ("LeftSimTurnGroup", which the centered-notification patch should
already speak). Then make the refusal audible, through the game's own feedback if it has any.

**Run 2026-12-14 (done, no code changed).** Muted, both copies on the B2 build ("-r14" Steam,
"-r12" Epic), driven through `/input`, `/eval`, `/speech`, `/gui/graph`, `/gui/unity`,
`/screens` and `crop-shot.ps1`.

Facts, from the source and then the running game:
- `TeamInteractionState.SimTurnCannotBattle` refuses nothing by itself. `GetTeamInteractionState`
  answers it while any other living team of the current turn is in a battle; the HUD treats it as
  fully interactive (`AdventureHUDStateHandler`, `CanLocalTeamUseHUD`), and `MoveCommanderCommand`
  lets the wielder move. The refusal is `IsBattlefieldOccupied(attacker, defender)`
  (`CommonAdventureFacadeExtensions`): with strict turns any active battle; with simultaneous
  turns the attacking or defending wielder is in a battle, or the attacker's or defender's team
  is, or the client that plays either team is (not checked for a neutral defender). So a second
  neutral army is NOT refused while an ally fights another one (its tooltip carried no
  "occupied" line here), and attacking the army an ally is fighting is.
- What the game does when it refuses: on a wielder, `HumanAdventureController.HandleCommanderAttackEnter`
  plays `Adventure_WielderCannotMove_SimTurnsLocked` and raises `OnDeniedMove(BattlefieldIsOccupied)`,
  which `AdventureMenuSystem.HandleDeniedMove` shows as the cursor notification
  `Common/DeniedMoveNotification/BattlefieldIsOccupied` ("Battlefield is occupied"); on a town,
  a guarded entity or a gate the validation answers `Adventure/SimTurns/BattlefieldIsOccupied`
  ("The battlefield is occupied. Wait until it's unused."), shown as a world or entity
  notification. Before the attack the target's tooltip already ends in red with
  `Adventure/Tooltips/BattlefieldIsOccupied` ("The battlefield is occupied"). The crop of the
  host's screen after the refused click showed the tooltip's red line and the cursor
  notification "Battlefield is occupied" under it.
- The end of simultaneous turns: `ReactiveAdventureMenuSystem` shows
  `Adventure/Notification/LeftSimTurnGroup` ("Enemy nearby") as a heavy centered notification in
  two places: when the turn queue is re-sorted mid-round (a wielder hired or revived, an empty
  neutral army removed, a pact changed, an AI mode set, `UpdateAndResortTurnStyleCommand`) and the
  local team was in the old current turn but is not current now; and at a new round whose first
  turn holds no local human. Allies are never split (`MergeSimTurnGroupsBasedOnPartnership`
  always merges a partnership), so it is heard only between enemies whose reach (wielders plus
  two tiles of padding, towns) comes to overlap. Turning simultaneous turns off does not say it:
  the style is already strict when the queue event arrives. Rejoining a group draws nothing but
  the HUD's End Turn button, and the mod says nothing either.

How simultaneous turns were made: the host's in-game Multiplayer settings (A2's menu, B9's
toggles): "Simultaneous turns, checkbox, not checked, 3 of 5", Enter "checked", Close; at the next
round both copies heard "Multiplayer turn style changed to simultaneous turns (Round 2)", the
client's End Turn read "Ready(E)", and both read `AdaptiveSimultaneous` with one turn holding
teams 0 and 1. Two new fixtures from that (`docs/dev-loop.md` §6): `mp-online-sim` (allies, from
`mp-online-allies`) and `mp-online-sim-rivals` (enemies, from `mp-online`), both round 2.

Results (what each copy said):
- Refusal, allies (`mp-online-allies`, code AVM6D, round 2 with simultaneous turns): the
  client's Mehry Wondercraft teleported to 15,47, a `RandomHostile` spawned at 14,48 between
  both wielders, and the client attacked it (its facade's `Commands.Attack`): client "Troop
  placement". Host, `GetTeamInteractionState` `SimTurnCannotBattle`, cursor on the army: "A
  band of Arleon troops, neutral, ... The battlefield is occupied"; `ui_right_click`: "Baron
  Silverlink will Attack A band of Arleon troops."; again: "Battlefield is occupied". The other
  way, after the client's Withdraw ("Wielder retreated from battle") and the host's own attack
  ("Troop placement"): client cursor on the army, the same tooltip line, then "Mehry
  Wondercraft will Attack ...", "Battlefield is occupied". The line is the existing
  `SimpleNotification` patch and goes to the notifications buffer.
- End of simultaneous turns, enemies (`mp-online` loaded through a new lobby, code AHGNG,
  simultaneous turns from round 2): Itchamo teleported to 16,47 beside Sanaz Trueweight, then the
  game's re-sort (`UpdateAndResortTurnStyleCommand`, as a hire would send it): client "Enemy
  nearby", the queue 0,1,2,8, its End Turn "Hold on..."; host nothing (still in turn). Itchamo
  back to 50,11 and a re-sort merged them again (nothing said on either). The host pressed Ready
  ("Ready – Waiting for all players"), Itchamo back beside Sanaz and a re-sort: host "Enemy
  nearby", "unavailable"; the client was current and said nothing. The client's Ready then
  ended the round: host "Round 3", "Your turn"; client "Round 3", "Enemy nearby" (the new-round
  path).
- Not run: a refused attack on a town or guarded entity (from the source the world or entity
  notification, both already spoken by the notification patches).

### B5. Spectating an ally's battle

The spectate button on each turn-order entry (`TeamQueueEntryBehaviour`); the combat screen
as a spectator (no local side: friendly and enemy wording, which keys apply), its Stop
spectating button and the spectator count. Acceptance: spectate a battle to its end, and leave
one early.

**Run 2026-12-14 (done).** Muted, both copies in `mp-online-allies` (code ABJQL, strict turns),
driven through `/input`, `/eval`, `/speech`, `/gui/graph`, `/gui/unity`, `/screens` and
`crop-shot.ps1`; final build "-r17" Steam, "-r15" Epic.

Facts, from the source and then the running game:
- When it is offered: `TeamQueueEntryBehaviour.SetStatus` draws the entry's `_spectateBattleButton`
  (an eye at the banner's top left, tooltip `Adventure/CoopMenu/SpectateBattle` "Spectate battle")
  while the entry's team is in its Battle state, outside gamepad mode, and `CanSpectateBattle`
  passes: `IWantToSpectateBattleCommand` refuses a team that is not human (2), not in a battle (3),
  not in a spectatable battle (9; the server marks both sides spectatable once a MANUAL battle has
  started, `StartBattleCommand`, and clears it at `BattleGameOverCommand`), played by the
  spectator's own client (4) or not in partnership with the spectator's team (8). Strict turns
  allow it: the waiting ally spectates. The kingdom player list has its own copy for gamepad
  mode only (already modelled by `AdventurePlayerMenuAdapter`). The banner also shows a
  crossed-swords badge for the battle state; nothing else on the entry is text.
- The click sends the request; the server answers with the battle's identifier and the client
  loads the battle (`SyncBattleState` as a spectator). In battle, `BattleMenu` draws, in its top
  right `MenuButtons` row before Chat and Game Menu, `NumberOfSpectators` (an eye and the count,
  tooltip `Battle/Coop/SpectatingRightNow` "Spectating battle right now" and one line per
  spectating player) on EVERY copy in the battle while anyone spectates, and
  `StopSpectatingBattleButton` (tooltip "Stop spectating battle") for a spectator only. The
  spectator gets no End Turn, no Auto Battle, no spells and no ability button (the game hides them),
  its board input does nothing (`HumanBattleController.RefreshInputModule`), and at the end
  `BattleResultMenu` shows it no result and loads it back to the map. The game names no side for
  a spectator; it colours troops by team.
- Before: the turn order read only the names; nothing reached the button. As a spectator the board
  was read from the ACTING troop's side (`BattleFacadeState.LocalTeamId` fell back to the current
  troop's team, the battle having no local side): on the hostile's turns the client heard "Horned
  Ones attacks 1 enemy Fist of Order", "Momentum affects your troops", the reverse of the host.
  The menu stop read only Chat and Game Menu on both copies. After the battle the spectator's map
  stayed silent (no screen at all) until the fighter pressed Accept on its result page: the
  client's battle manager keeps the spectated container (`active=False`) until then, and the
  map's battle gate counted it.

Changes:
- The turn-order stop gains "Spectate battle, button" after the entry it is drawn on, while the
  game draws it (`AdventureHudAdapter.IsTeamQueueSpectateButtonVisible`); its name is the button's
  tooltip and Enter is the game's click (`HandleSpectateBattleButtonClicked`).
- A spectator's side is the watched ally's: the game allows spectating only a partner's battle, and
  the map already calls an ally's wielders friendly, so the spectator hears the battle exactly as
  the ally does (`BattleFacadeState.SpectatedTeamId`, the side in partnership with the local
  adventure team). Spectating is read strictly (`BattleFacadeState.IsLocalSpectator`: the local
  client among the spectating clients), because the game's own `IsLocalSpectator` answers true when
  it has no local player.
- The combat menu stop gains, in drawn order, "Spectating battle right now: N" (the game's header
  and drawn count through the existing `UI.LabelValue`; the players are its review buffer lines)
  and, for a spectator, "Stop spectating battle, button" (the game's click,
  `HandleStopSpectatingBattleButton`). Both are read off `BattleMenu`, found once per adapter as the
  parent of the HUD's options container. No new spoken text.
- The map's battle gate (`AdventureMapAdapter.IsBattleClaimed`) ignores a battle the local player
  only spectates (multiplayer only).
- Build: combat 0.14 to 0.19 ms as spectator, 0.17 to 0.29 ms as fighter with the count shown; map
  0.14 to 0.17 ms with the spectate button (0.50 cold).

Results (what each copy said):
- Client spectates the host (host's turn; a `RandomHostile` spawned at 14,48 and attacked through
  `AttackCommanderCommand`, Manual Battle): first click from `/eval` (the before state above). Its
  menu stop then read "Menu, Spectating battle right now: 1, 1 of 4" (buffer "Player 0001"), "Stop
  spectating battle, button, 2 of 4", Chat, Game Menu; the host's "Menu, Spectating battle right
  now: 1, 1 of 3", Chat, Game Menu. On the hostile's turn, after the fix, both copies said "It is 2
  enemy Horned Ones at 6.5, 5's turn" and "11 enemy Footmen ...".
- Leave early: client Enter on Stop spectating: "Adventure map", "Map, Mehry Wondercraft, friendly,
  ..."; the host said nothing and its count went away (the game draws no message either). The
  client's turn stop then read "Neurrone, Belonging to Team 1, 3 of 6", "Spectate battle, button, 4
  of 6"; Enter: "Combat", "Battlefield, acting, 6 Militia, ..." and the host's count came back.
- To the end: the host turned on Auto Battle (the game's AI for its side, not a surrender). Both
  copies said the same lines throughout ("Militia attacks 9 enemy Faey Spirits at 2.5, 5", "Horned
  Ones attacks 6 Militia at 2, 8", ... "Faey Spirits deals 75 melee damage to 1 Militia at 2, 8,
  killing 1"); the host then "Defeat!" and its result page, the client nothing until "Adventure
  map" (that run was before the gate fix: the client's map came only with the host's Accept).
- The other way, after the gate fix: the client's turn, a hostile at 50,10 attacked by Mehry
  Wondercraft, Manual Battle. Host's turn stop: "Player 0001, Belonging to Team 1, 5 of 7",
  "Spectate battle, button, 6 of 7"; Enter: "Combat", the board line; both menu stops read the
  count with "Neurrone" in the buffer, the host's with Stop spectating. The client ran Auto Battle
  to its end: both said the same lines; the client "Defeat!" and its result page, the host
  "Adventure map" at once while the client still held the battle, then the client's Accept.
- Spectator keys: Backslash and Enter on the board say nothing, `,`, `.` and Space work on
  everyone's turn while the cursor is on the board (since 2026-12-16; they were not claimed
  before), `S` reads the threat.
- Not run: a spectator joining an ally's battle against another human (the side rule is the same
  partnership test); two spectators; single-player after the gate change (with no spectating
  client the new checks answer false and nothing else changed).

Seen, not changed: the game gives a spectator no outcome at the end (no popup, no result page),
so the mod says none either; nothing tells a fighter that someone started or stopped watching
beyond the count it draws.

**Single-player regression run 2026-12-14 (passed, no code changed).** The B5 changes to the map's
battle gate and the combat side (`BattleFacadeState.LocalTeamId`, `IsBattleClaimed`) on `test`
(Steam copy, muted, "-r17"): a `RandomHostile` spawned at 51,21 beside Cecilia Stoutheart and
attacked through `AttackCommanderCommand`, Manual Battle. "Combat", the board line, "It is 15 Shield
of Order at 1, 4's turn"; `combat_next_enemy_troop` "10 enemy Footmen ..."; `/screens` read the map
inactive and the combat screen alone on the stack for the whole battle. Auto Battle to the end:
"Fear No Foe affects your troops", "Shield of Order attacks 7 enemy Footmen at 7.5, 3", ... "Footmen
deals 131 melee damage to 7 enemy Footmen at 8, 4, killing 7", "Victory!", "Attacker, Cecilia
Stoutheart, ..." and no map line until Accept: "Adventure map", "Map, Cecilia Stoutheart, friendly,
selected, ...". Single-player is as before.

### B6. Humans fight for hostiles

When the setting is on, an online game hands a neutral army that is attacked in a manual battle
to another human, who is asked first (`StartBattleCommand`: a question popup that closes itself
after 10 seconds; declining or timing out gives the army to the AI). Conditions, from
`HumansFightForHostilesUtility.TrySetHumanOpponent`: online, not a quick battle, the defender is
neutral and not already controlled, and at most one human taking a turn or exactly two humans
in the game.

Four parts, each checked in the game:
1. **The option is read where it is set**: the lobby's map-settings toggle (already read by
   the lobby screen; confirm its tooltip) and the in-game host toggle (B9).
2. **The offer is read the moment it appears**: the popup's header, the message naming the
   attacker, and both buttons, through the message dialog screen. Ten seconds is short once a
   screen reader is speaking; if the popup is not read at once, or its countdown is not
   audible, that is the first fix.
3. **The accepting player can place the army**: the pre-battle page in its `HostilePlacement`
   state (the adapter already names that state; never run).
4. **The accepting player can fight with it**: the combat screen treats the neutral army as
   that player's own side (acting on its turns, friendly and enemy wording, the troop keys,
   the battle timer), and the attacker hears the opponent's actions as they would an AI's.
   The result screens for both.

Acceptance: with the setting on, the second copy attacks a neutral army with a manual battle;
the first copy hears the offer, accepts, places and fights to the end; a second run declines
and a third lets it time out, and both of those battles are played by the AI.

**Run 2026-12-14 (done).** Muted, both copies, driven through `/input`, `/eval`, `/speech`,
`/gui/graph`, `/gui/unity` and `/screens`; final build "-r19" Steam, "-r17" Epic. Each run was a
new session from `mp-online` (codes ACYAU, AF2KL, AA5SZ, ACNGR): the host ended its turn, a
`RandomHostile` was spawned at 50,10 on the host, and the client's Itchamo, Marsh Seer attacked it
from the map (cursor south, Backslash twice) and pressed Manual Battle.

Facts, from the source and then the running game:
- `mp-online-allies` cannot give the offer: `TryGetOpponentHuman` skips the attacker's partners, so
  with two allied humans no opponent exists (error 3). `mp-online` (enemies) meets every condition.
- The opponent is chosen when the battle is initiated, after the attacker's Manual Battle
  (`InitiateBattleCommand`: `ForceJoin` of the host's client into the neutral team, `AiMode.Off`),
  and the host's client claims the battle locally. The question comes with `StartBattleCommand`,
  about 9.5 s after the click, once the host is already in the battle scene ("Combat" and the board
  line come first). `SystemPopupManager.AskQuestion(..., 10f)`: header
  `Battle/HumansFightForHostiles/Header` "You have been selected", message "Do you want to control
  this hostile to defeat Player 0001 or let AI take the fight for you?", "Fight!" and "Set as AI".
  The countdown is drawn only on the decline button (`SystemPopup.Update`: "Set as AI (8)"),
  which it presses at zero; Set as AI or the time-out calls `TurnOnAiAutoBattler` for the neutral
  side.
- Part 3: the accepting player gets no placement page. `HostilePlacement` is the ATTACKER's state
  against a hostile (`PreBattleMenu`: an empty defending commander with its AI on); the client
  was in it before Manual Battle ("Place attacker troops ..."), and the hostile's placement comes
  from the attacker's setup. The host goes straight to "Combat".
- At the end the server hands the army back (`BattleFinalizer.ResetHumansFightForHostiles`,
  `ForceLeave`), so the adventure facade calls both sides remote or AI and
  `ReactiveAdventureMenuSystem.HandleBattleResult` shows the host no result page. The only result
  the game shows it is the battle's banner (`BattleResultMenu.ShowResultUI`, "Victory" or "Defeat"
  for 5 s), then it loads the map. The host's battle container stays until the attacker accepts
  its own page, and the host's HUD stays hidden until then (its team is marked in battle); the
  map itself is drawn and usable.

Before (the first run, which timed out while being read): the popup was read at once ("You have
been selected", the message), but nothing said there were 10 seconds; the count was heard only on
moving to "Set as AI (8)". The host heard no result at all after the last blow, and its map stayed
silent (no screen) until the client pressed Accept: the map's battle gate counted the finished
container, as it did for spectators before B5.

Changes:
- The system popup's countdown is a turn timer (`SystemPopupAdapter` is an `ITurnTimer` over
  `SystemPopup._countdown`, asked first by `TurnTimerAnnouncer`): A4's rules and wording, so the
  start is said once after the popup ("10 seconds remaining", not interrupting) and `Ctrl+T` says
  the seconds left. No new text; A4's thresholds add no warning inside ten seconds.
- `BattleResultBannerScreen` (key `battle-result-banner`, layer 27) over `BattleResultBanner`: the
  banner's own text, present only while the game plays it and the local side is a neutral army
  (fought for, or given to the AI); single-player, hot-seat and the attacker hear the post-battle
  page as before. No new text.
- The map's battle gate (`AdventureMapAdapter.IsBattleClaimed`) ignores a finished online battle
  with a neutral defender in which neither side is the local player's on the adventure facade
  (`IsHostileHandedBack`), the game's own test for showing no result page. Multiplayer only.
- `DevProbe.Battle()`: both sides, local and AI mode, the team in control, the current team and
  the side the battle is worded for.
- Build: map 0.15 ms, the whole screen tick 0.25 ms on the host's map (two runs each). The banner
  screen builds one text node; the popup's build is unchanged.

Results (what each copy said):
- Accept (AF2KL): host "Combat", the board line, "You have been selected", "Do you want to control
  this hostile to defeat Player 0001 or let AI take the fight for you? 2 of 4", "10 seconds
  remaining"; `Ctrl+T` "7 seconds remaining"; Down "Set as AI (7), button, 3 of 4", "Fight!
  button, 4 of 4"; Enter "Combat", "Battlefield, acting, 3 Horned Ones, ...". `DevProbe.Battle()`:
  defender 8 local, AI off, in control. The acting cycle read "acting, 3 Horned Ones", "11
  Footmen"; the enemy cycle "2 enemy Crawlers", "2 enemy Ravagers"; `Ctrl+T` silent (timers off);
  the defender stop "Defender, Neurrone". The host played every one of its turns by hand
  (Backslash: "Horned Ones moves to 6.5, 5", "Horned Ones attacks 2 enemy Ravagers at 1.5, 3",
  "Footmen attacks 1 enemy Ravager at 1.5, 3"; End Turn where nothing reached), the client on Auto
  Battle after its first turn. The client heard the host's moves as an AI's: "Horned Ones moves to
  6.5, 5", "It is 2 Crawlers at 2.5, 5's turn", "Horned One attacks 1 Ravager at 1.5, 3", "It is 10
  enemy Footmen ...". End: host "... killing 1", "Victory", "Adventure map", the map line while the
  client was still on its page; client "Defeat!", "Attacker, Itchamo, Marsh Seer (Player 0001),
  ...", rows with "Troops Lost". After the client's Accept the host's HUD came back (5 stops), with
  nothing said.
- Decline (AA5SZ): the same popup lines and "10 seconds remaining"; Enter on "Set as AI (8)":
  "Combat", the board line, "Horned Ones moves to 5, 6"; the defender read AutoBattle. The client
  on Auto Battle: host "Victory", "Adventure map"; client "Defeat!" and its page.
- Time out (ACYAU before the changes, ACNGR after): no key on the host; the popup closed itself
  10 s after it appeared ("10 seconds remaining" after the changes), "Combat", the board line; the
  defender read AutoBattle. The client on Auto Battle: host "Victory", "Adventure map" at once;
  client "Defeat!" and its page.
- Part 1 (a new Haven lobby on the host): Game settings, "Humans fight for hostiles, checkbox,
  checked, If enabled, human opponents will fight instead of the AI during hostile battles, 4 of
  19", the game's label and tooltip (`/gui/unity`); Enter "not checked", "checked"; Cancel. The
  loaded lobby's Game settings button is unavailable and its summary reads "Humans fight for
  hostiles Yes".
- The player page gains "Fighting for Hostiles".

Seen, not changed:
- After the battle the host's map arrives with the cursor on "Kingdom, Chat, button, unavailable":
  its kept focus (End Turn) is in the HUD the game hides until the attacker accepts, so the
  navigator falls back to the nearest drawn node.
- The pre-battle and result pages say "Itchamo, Marsh Seer" then "(Player 0001)" on a new line:
  the game's own two-line name.

**Focus after the battle, fixed 2026-12-14.** Facts: while the host's team is still marked in the
battle, `AdventureHUDStateHandler.SetHUDStateForLocalPlayer` calls `HideHUD`, which fades every HUD
container's canvas group to 0 (not interactable) and leaves the objects active, the chat button's
container (`Settings.ChatButton`) included. `/gui/unity` in that window: "ChatButton | button |
interactable=false | visible=false", its canvas group alpha 0. Every other kingdom-band check
already asked its container's canvas group (`HudGroupVisible`); the chat button asked only that its
object was active, so it alone survived as "Chat, button, unavailable" and the navigator's fallback
(the nearest surviving node before the kept End Turn) landed on it. Fix: the map's Kingdom stop draws
the chat button only while its HUD container is drawn (`AdventureHudAdapter.IsChatButtonGroupVisible`);
no patch. With the whole HUD hidden only the map node survives, so focus lands on the map, as after a
normal battle. Run (muted, "-r21" Steam, "-r19" Epic, then "-r22"/"-r20"): first in AJ5DQ (the
hostile went to the AI that time): host "Victory", "Adventure map", "Map, Sanaz Trueweight,
friendly, selected, ..."; the graph held only the map stop. Then the Accept case from `mp-online`
through a new lobby (ALTC9): host ended its turn (kept focus End Turn), a `RandomHostile` at 17,49,
the client's Itchamo attacked it and pressed Manual Battle, the host heard "You have been selected",
Fight!, played its turns by hand to "Victory", then "Adventure map", "Map, Within Itchamo, Marsh
Seer's zone of control, 15, 49, ..."; focus on the tile, no Kingdom stop. When the client accepted
its page the HUD came back (Chat "Open the chat", End Turn "Hold on...") with nothing said and focus
kept on the tile. Map build 0.14 ms (two runs).

Seen in that run, not changed: Backslash on the map straight after the host's map arrived said
"Mod error: Could not target tile." (the log: the tile's screen position was outside the camera's
view); after one cursor move it worked ("Not your turn"). Not checked in single-player.

**Battle keys and essence, run 2026-12-16** (both copies, `mp-online` and `mp-online-allies`, and
single-player):

- `,`, `.`, their Shift forms, Space, Ctrl+R and Alt+R answer on both sides' turns, with the host
  fighting for the hostiles: from the first turn (the hostiles' player has no deployment phase),
  after each hand-over, during Auto Battle, on an AI's turn and while spectating an ally. The old
  gate answered true on every turn of the hostiles' own player, so the keys reported dead were
  pressed on the other player's turn. Backslash says nothing on the other's turn.
- `,`, `.`, Space and Backslash need the cursor on the board. After End Turn is pressed as a button
  the cursor stays on it through the other player's turn, and they say nothing until it returns.
  **Decided (owner, 2026-12-16):** a turn another human plays moves the cursor to the acting troop
  as one's own does; a turn the AI plays, Auto Battle included, does not
  (`BattleFacadeState.IsHumanTurnOf`). Run 2026-12-17, below.
- "No essence" for the hostiles, for one's own wielder at zero (Ctrl+R) and for an enemy wielder at
  zero (Alt+R, the client against Sanaz Trueweight).
- A hostile troop's turn says no essence line; a wielder's troop does, also from zero ("+2 order
  essence"). Essence taken from a neutral troop was tested by sending the game's command for it,
  not by using the skill: "+2 chaos essence".

### B7. Online battles against a human

The opponent's turn narrated, the battle timer for each side, surrender. Acceptance: a full
manual battle between the copies.

**Run 2026-12-14 (done).** Muted, both copies, driven through `/input`, `/eval`, `/speech`,
`/gui/graph`, `/gui/unity` and `/screens`; builds "-r21"/"-r22" Steam, "-r19"/"-r20" Epic.

Setup: a new online lobby on the host (code AABT3, Haven, two humans, no AI), Simultaneous turns
off and Turn timers on at the game's defaults (base 1:00, per wielder and per town 0:30, max 8:00,
1:00 after a time-out; battle 2:00 a turn, 0:10 after a time-out); the Epic copy joined by code.
The client's Peradine was teleported to 15,49 beside the host's Ethylle-Ernaline
(`TeleportCommanderCommand` from `/eval`), the host attacked from the map (cursor east, Backslash
twice) and both pressed Manual Battle. A second battle for the keys and surrender was run in
`mp-online` loaded through a new lobby (ALTC9, timers off): Itchamo teleported to 15,49, Sanaz
attacked.

Facts, from the source and then the running game:
- Placement is simultaneous online: both copies heard "Troop placement", the attacker line and "40
  seconds remaining" (the pre-battle timer, A4's), each with its own Manual Battle; then "Combat".
- The opponent's turn is narrated as an AI's turn is: the host heard "It is 5 enemy Rangers at 9,
  0's turn", "Nock arrows!", "+1 creation essence", "Troubadour moves to 4, 4", "Minstrels attacks 1
  Faey Noble at 3, 8", "Minstrels deals 15 melee damage to 1 Faey Noble at 3, 8", "1 Faey Noble at
  3, 8 retaliates against 5 enemy Minstrels at 4, 8"; the client the mirror ("Faey Spirits attacks 5
  Rangers at 6, 0", "It is 1 enemy Faey Noble at 3, 8's turn"). `DevProbe.Battle()` read each copy's
  own side as local and the battle worded for it (`wordedFor` 0 on the host, 1 on the client) on
  every turn; no player name is said (A5's naming is for two local sides only).
- Keys on the opponent's turn (host during the client's turn): End Turn reads "End Turn (E), button,
  unavailable" with no time row; Backslash and Enter on the board say nothing; the acting and enemy
  troop cycles were not claimed in this run (they work on every turn since 2026-12-16, see B6); inspect works ("Inspecting 6 Pikeneers. 10 / 10 health"); Ctrl+T says nothing.
- Battle timer: `BattleTurnTimerManager` runs on every client, and only the client whose team is
  current ends the turn at zero (`Commands.EndTurn`, or a random target for an off-screen troop). Each
  side's own turn starts with "2 minutes remaining" (A4's start line, not interrupting), Ctrl+T says
  its own time ("1 minute 53 seconds remaining" host, "1 minute 14 seconds remaining" client) and the
  End Turn stop has the row "Time left: 1 minute 11 seconds". Left to run on the host's first turn:
  "1 minute remaining", "30 seconds remaining", "10 seconds remaining", then the game ended the turn
  and the host heard the client's next troop ("It is 5 enemy Rangers at 9, 0's turn"); the game draws
  nothing at zero beyond ending the turn, and the client heard nothing about it. A team that timed
  out gets 10 seconds on its following turns until it ends one in time: the host's next turns each
  started "10 seconds remaining" and timed out, until one ended in time and "2 minutes remaining"
  came back.
- The game draws the OPPONENT's countdown too: `BattleTurnTimerHUD` shows for any human's turn below
  45 s (on the client during the host's turn: "TimerText 00:34", `TimeLeftInSeconds` 33.6 on both
  copies). The mod says nothing of it (open decision below).
- Surrender: there is none in an online battle on either side. The battle's Game Menu reads "Load
  Game, Options, Mod options, Tutorials & Codex, Quit to Main Menu, Quit to Desktop, Continue Game"
  on both copies, and `/gui/unity` has the game's SurrenderButton not visible and not interactable:
  `PauseMenu` shows the adventure Surrender only in the adventure scene and the battle-only
  Surrender (`surrenderBattleOnlyButton`, which acts at once with no question) only in battle-only
  mode. Nothing was pressed. On the map the Game Menu reads "Surrender, button, 8 of 11" (the
  adventure surrender, not opened). The battle's only ways out are Auto Battle and the pre-battle
  page's Withdraw (the defender's reads "Withdraw, button, unavailable").

Acceptance (AABT3): a full manual battle, both sides played by hand (attacks through
`combat_next_enemy_troop` and Backslash, moves by the board cursor and Backslash, End Turn where
nothing reached), 7 rounds, to the host's "Faey Spirits attacks 2 enemy Minstrels at 4, 8", "...
killing 2", "Victory!" and its page ("Attacker, Ethylle-Ernaline ( Neurrone), ...", "+695 xp",
"Troops Lost, None"; the defender's rows "Troops Lost, 5 Minstrels", ...), and the client's "Faey
Spirits deals 46 melee damage to 2 Minstrels at 4, 8, killing 2", "Defeat!" and the same page.
Accept on both: the host "Ethylle-Ernaline leveled up to 2", the level-up page; the client
"Adventure map". The `mp-online` battle went the other way, played by hand to the client's
"Victory!" and the host's "Defeat!".

Fixed (multiplayer only): after that battle the host's map turn ran out while it was on the
level-up page (the map timer runs again once the battle is over), the game closed the page, and the
host's map said "1 minute 30 seconds remaining" though the turn had passed to the client: the
server's sync for the client's new turn reached the HUD before the host's facade had moved on, and
the map coming back counted as a restart. `AdventureTurnTimer` now listens for the server's
`AdvTurnTimerEndTurn` on the same network client the HUD uses, and reads no time for a team the
server ended until the turn changes. After: a quick battle against a spawned hostile on the host's
next turn, its result page left open until the map turn ran out ("Team 0 took too long" in the
log); the game closed the page, the host said "Adventure map", the map line and no time, and the
client "Your turn", "1 minute 30 seconds remaining". Map build 0.14 ms.

Open decision: the opponent's battle countdown. The game draws it for any human's turn under 45 s;
the mod says nothing and Ctrl+T is silent on the opponent's turn. Options: (a) leave it (each player
hears only their own time); (b) Ctrl+T on the opponent's turn says the time the game counts for
them, nothing announced; (c) as (b) plus the row on the End Turn stop while the game draws the
countdown. Recommendation: (b), worded "{0} remaining" as A4's lines; it answers "how long until my
turn" without adding speech during the opponent's turn. The map timer has no such case: the game
draws it only on the local turn.

**Opponent's countdown (2026-12-14, owner's decision (c), done).** Facts, from the source and
then the running game: `BattleTurnTimerHUD` is a child of `BattleEndTurnHUD`, beside the End Turn
button. Its `Update` shows the container once `TimeLeftInSeconds` drops under 45 s while the
current team is human (cached at each new turn, local or not), and only a new turn hides it; it
draws an hourglass and "MM:SS" (the time plus one second, floored), with no name or label, the
same widget for your own turn and the opponent's. Cropped on both copies: over 45 s the corner
holds only the End Turn button's hourglass; under 45 s the badge reads "00:40" (host, client's
turn) and "00:38" (client, host's turn). So the opponent's time needs no wording of its own: the
game labels neither, and A4's "{0} remaining" and "Time left: {0}" are used. Over 45 s the game
shows nothing on the opponent's turn, so Ctrl+T stays silent then, matching the screen.

Change: `BattleTurnTimer` finds the HUD once (a walk of the battle scene's roots when the adapter
is built) and reads whether it is drawn (container and text active); `OpponentSecondsLeft` is the
manager's time in whole seconds while it is drawn on a turn that is not the local side's
(`TurnTimerWarnings.OpponentSeconds`, tested). Ctrl+T falls back to it after every timer of the
player's own; the End Turn stop's "Time left" row shows the player's own time, else the drawn
opponent's. Nothing announces it: the announcer still polls only the player's own countdowns.

Run (muted; `mp-online` loaded on the host through a new lobby, code ALHHU, the Epic copy joined
by code; the loaded lobby's Game settings are unavailable, so timers were switched on in the game
by `/eval` `SetMapSettings`: base 480 s, per wielder and town 0, battle 90 s; Itchamo teleported to
15,49, Sanaz attacked, Manual Battle on both):
- Client's Ravagers first; host over 45 s (88 s): Ctrl+T said nothing, End Turn stop "End Turn
  (E), button, unavailable" with no row. Under 45 s: Ctrl+T "45 seconds remaining", row "Time
  left: 44 seconds" (the game's text 00:44). The host heard no other time line.
- The client's own turn meanwhile: Ctrl+T "32 seconds remaining", row "Time left: 31 seconds"
  (unchanged). The client pressed End Turn: the host's row left with the game's badge, and the
  host's own turn said "1 minute 30 seconds remaining" with its own row "1 minute 27 seconds".
- Client during the host's turn: over 45 s Ctrl+T said nothing and no row; under 45 s Ctrl+T "43
  seconds remaining", row "Time left: 42 seconds" (00:42). The host's End Turn: the row left and
  the client heard only the narration of the host's next troop.
- Combat build 0.18 to 0.22 ms on the client with the opponent's row drawn, 0.18 to 0.23 ms on
  the host.
- The battle was played by hand on both sides (moves by the board cursor and Backslash, attacks by
  `combat_next_enemy_troop` and Backslash, End Turn) for 16 rounds to the client's "Victory!" and
  the host's "Defeat!"; Accept put the host back on its map turn. Timers were switched off again by
  `/eval` afterwards, so the session matches `mp-online` (round 1, the host's turn).

Not run: a spell cast against a human (the narrator's spell lines are the AI's); timers in a battle
where a human fights for a hostile (B6's battles were run with timers off).

**Backslash note (2026-12-14, fixed).** B7's "Mod error: Could not target tile" right after the
host's map came back from a battle fought for a hostile: the log read "could not target tile
15,49 because its screen position is outside the current view". The host had no living wielder,
so the new grid kept the tile its cursor stood on before the battle (A3), and the reloaded camera
started elsewhere; the grid moves the camera on moves and jumps but not when it starts. A grid
now brings the camera to its starting tile (`EnsureTileInView`, which moves it only when the tile
is outside the view) the first time the map is focused, after the game has placed its own camera.
Single-player: after a manual battle in `test` (Cecilia against a spawned band, played by hand)
the map came back on the wielder with the camera on it and Backslash worked at once ("destination
set"), before and after the fix; the kept-tile case needs a player with no living wielder whose
scene reloads, which single-player reaches only rarely, so no changelog line. Checked with the
camera moved away by eval and the mod reloaded: before, "Mod error: Could not target tile";
after, the camera came to the cursor and Backslash set the destination. Map build 0.28 ms.

### B8. Online save and resume

Save, everyone leaves, the host loads from the Online tab ("Load as online"), the other player
rejoins and takes their old place; the lobby for a loaded game read in full.

**Run 2026-12-14 (done).** Muted, Steam copy hosting ("Neurrone", port 8772) and Epic copy as
client ("Player 0001", port 8773), driven through `/input`, `/eval`, `/speech`, `/gui/graph`,
`/gui/unity` and `crop-shot.ps1`. New fixture `mp-online-b8` (`Savegames\Online`, round 2, the
host's turn, Strict, `mp-online`'s map with each human's wielder moved); no existing save changed.

Facts, from the source and then the running game:
- The load menu (pause > Load Game, or Multiplayer > Find online game > "Load & Host Game", which
  calls `ShowLoadGame(AdventureGameMode.Online)`) has the tabs Single Player, Online and Hotseat
  and opens on Online in an online session. A selected Online save offers "Delete, Load as
  hotseat, Load, Cancel"; a Hotseat save "Delete, Load as online, Load, Cancel"; a Single Player
  save "Delete, Load, Cancel". So "Load as online" is offered only on the Hotseat tab, and an
  Online save is hosted online by its plain Load (from an online or a single-player session).
- The loaded game's lobby is a new one: a new code and game name, not invite-only whatever the
  original was. The host's row: name, "Not ready", Faction, Colour and Team each unavailable
  with the game's "This is locked for this player", Player settings unavailable, Leave. A human
  seat nobody holds: "Empty, Not ready", Join, Add AI. The AI's row as in a new lobby with its
  faction, colour and team locked. A seat the save has no team for is not drawn.
- There is no identity matching: `AutoJoinTeamsLobbyCommand` puts a joining client in the FIRST
  free human seat (no client, AI off, faction available), and `JoinTeamLobbyCommand` in the
  Loading state gives it that team's stored name and faction. With one returning player that is
  their old seat. The client's own row read "Player 0001" (the stored name) with Rana, blue,
  Team 2, all locked, and Leave; the host's row on the client "Neurrone, button, Not ready, Show
  Player Actions". The host hears nothing when the client joins; the host's row 2 gains Kick.
  The crops of both copies' rows matched.
- Start: both copies hear "Online Client Status", "Waiting for one or more players to
  synchronize their game state... 1 of 4" (new to B1's notes), then "Adventure map" and the tile.
- A client's Find online game list stayed on "Looking for games" (Asia) and never listed the
  host's lobby, perhaps the Epic copy's fallback realm; joining by code works.

Results:
- Fixed: the host's lobby rows read Leave and Kick before Player settings once a client had
  joined the loaded lobby: the row's commands are sorted by their drawn position, but the table
  was built while the game was still laying the rows out and nothing rebuilt it. The commands'
  drawn order is now part of the table's shape, so the table is built again once the layout
  settles; after the fix Player settings came before Leave and Kick on both copies. Lobby build
  0.16-0.19 ms on each copy.
- Fixed: the client could not reach the Game Menu (Kingdom stop) or the objectives while the
  other human played: on another team's turn the game hides its HUD "all except" a list that keeps
  the option buttons and the objectives (`SetHUDStateForLocalPlayer`), which sets the handler's
  `IsVisible` false, and both checks asked that first. They now ask the containers' own canvas
  groups first. The crop of the client's top right showed the gear drawn. Map build 0.27-0.31 ms
  on each copy. Single-player AI turns take the same path, so the menu stays reachable during
  them too; no changelog line, as the visible case is online.
- Played round 1 (host moved Sanaz, End Turn, Unused Movement, Confirm; the client heard "Your
  turn", "Confirm, button" and moved Itchamo), then in round 2 the host saved through Kingdom >
  Game Menu > Save Game as `mp-online-b8`: "Game saved". The client quit through its Game Menu;
  the host heard "Player 0001 disconnected from the game. (Round 2)" and the disconnect menu, and
  quit to the main menu.
- Resume: the host loaded `mp-online-b8` through "Load & Host Game" (details "Online, Players: 3,
  Round: 2"), new lobby AFN39 with the layout above; the client joined by code and took seat 2
  again; both readied and the host started. Host: "Map, Sanaz Trueweight, ... Movement: 12 / 13,
  13, 46"; client: Itchamo at 50, 8. `DevProbe.Game()` (new: round, turn, style, teams with gold,
  living wielders with tile and moves) read the same on both copies and the same as before the
  save; the host's End Turn then gave the client "Your turn".
- "Load as online" from the Hotseat tab (`mp-rivals`, not saved): lobby "Neurrone's Gallant Game",
  host in seat 1 as "Neurrone (1)" (green, Rana), seat 2 "Empty" with Join and Add AI, the AI in
  seat 3. The joining client took seat 2 with the hot-seat player's stored name "Neurrone" (red,
  Barya, Team 2), the crops matched, and the game started as AdaptiveSimultaneous with both humans
  on the map.
- Found, not fixed (also single-player): after switching tabs in the load menu a pooled entry
  can read "selected" while nothing is selected: the game keeps a stale `_selectedSaveEntry`
  while `_selectedSave` is null and the frame is hidden, and `SaveLoadGameMenuAdapter
  .IsEntrySelected` trusts the reference.

**Load menu "selected" fixed (2026-12-14).** Facts: an entry draws its selection as its own
`_selectedFrame`, switched on by its click (`HandleEntryClicked`) and off by `Deselect` and by
`OnDisable` when the pool takes it back; the menu's `_selectedSaveEntry` is only the last entry clicked
and is left pointing at a pooled entry after a tab switch. `SaveLoadGameMenuAdapter.IsEntrySelected` now
reads only the drawn frame. Load screen build 0.11 to 0.13 ms (`test`, warm). Run, nothing loaded or
deleted:
- Online session (`mp-online`, the host's Game Menu > Load Game, Online tab): Enter on AutoSave_6
  said "selected" and only it read selected; Hotseat tab: no entry read selected while
  `_selectedSaveEntry` pointed at the pooled entry now showing "mp-rivals" with `_selectedSave` null
  (the old check would have said "mp-rivals, ..., selected"), and the visible dump drew no selected
  frame; back to Online and to Single Player: none selected; Enter on AutoSave_5 there: "selected";
  then Hotseat: none selected, and the buttons stop held only Cancel, as the game draws.
- Single-player (`test`, Game Menu > Load Game): Enter on AutoSave_6 "selected"; Online, Hotseat,
  back to Single Player: none selected, with the stale reference on the pooled "QuickSave_1". A V1.1
  line.

### B9. The online-only host settings

The simultaneous-turn and humans-fight-for-hostiles toggles in the A2 menu.

**Run 2026-12-14 (done, no code changed).** Muted, both copies in `mp-online-allies` (code ABJQL,
round 1, the client's turn), on the B5 build ("-r16" Steam, "-r14" Epic), driven through
`/input`, `/eval`, `/speech`, `/gui/graph`, `/gui/unity` and `crop-shot.ps1`.

Facts, from the source and then the running game:
- `MultiplayerSettingsMenu.Show` sets both toggles from its copy of the map settings and hides
  them only in hot-seat. The game's labels are `Adventure/MultiplayerSettings/HumanHostileToggle`
  ("Human player fight for hostile") and `.../SimTurnsToggle` ("Simultaneous turns"). Neither
  toggle carries a tooltip in the game (`/gui/unity` reads none without hovering, and the crop
  shows only the label and the box); the lobby's own toggles for the same settings do.
- Picking anything but Never in Force quickbattles makes the humans toggle non-interactable and
  dims it (`HandleQuickBattleDropdown`: `Interactable` false, its canvas group at 0.3).
- A change is held in the menu's copy and sent at the next round by the host
  (`HandleNewRound`, `SetMapSettings`).
- The client never gets the menu: `CanShow` needs `isHosting`, so its turn stop has no settings
  button. The client learns of a changed turn style only through the game's notification
  `Adventure/NotificationHUD/SimTurnsOn` / `StrictTurnsOn`, which `NotificationHUDListener` raises
  on non-host clients only (`!_game.isHosting`), and through its End Turn becoming "Ready(E)". A
  changed Human player fight for hostile is shown to no one in the game (the lobby's settings
  summary aside).

Results (host's menu, opened from "Turn order, Multiplayer settings, button, 3 of 6"):
- "Multiplayer settings", "Force quickbattles, combo box, Never, 1 of 5", "Human player fight for
  hostile, checkbox, checked, 2 of 5", "Simultaneous turns, checkbox, not checked, 3 of 5", "Turn
  time limits, checkbox, not checked, 4 of 5", "Settings will be applied next round, 5 of 5",
  Close. The crop of the menu matched (one box ticked).
- Enter on each: "not checked" and "checked"; the menu's `_settingsCopy` read
  `SimultaneousTurns` true and `HumansFightForHostiles` false.
- Force quickbattles set to "Against neutral enemies": "Human player fight for hostile, checkbox,
  not checked, unavailable, 2 of 5", the crop showed the row dimmed, and Enter on it said and
  changed nothing; back to Never, the row read without "unavailable" again.
- Close and reopen: the same values. The client then ended its turn; at round 2 the client said
  "Round 2", "Multiplayer turn style changed to simultaneous turns (Round 2)" and its End Turn
  read "Ready(E), button, 2 of 5", with no settings button in its turn stop; the host said "Round
  2", "Your turn", "Confirm, button" and no turn-style line, as the game raises it only on
  clients. Both copies' facades read `SimultaneousTurns` true, `HumansFightForHostiles` false,
  `AdaptiveSimultaneous`. (B4's note says both copies heard the turn-style line; from this run and
  the source, only the client does.)
- The game autosaved on the host at the new round (`Savegames\Online\Autosaves\AutoSave_2.sav`, its
  rotating autosave); no fixture changed.

Nothing was wrong in the mod; the player page lists the two toggles.

### B10. Player documentation

Extend the A8 page: chat, pings, spectating, disconnects, resuming online.

**Done 2026-12-14.** The page's Online Games part now replaces "not covered on this page yet" with
Hosting a Game, Joining a Game (join by code, Find online game, the seat a rejoining player gets), The
Lobby, Whose Turn It Is Online ("Your turn", "name's turn" for another human, the turn order's
states), While You Wait, Simultaneous Turns, Chat, Battles Against Another Player (simultaneous
placement, no surrender, each side's timer and the opponent's countdown on `Ctrl+T`), Disconnects and
Saving and Resuming Online, beside the existing Pings, Spectating and Fighting for Hostiles; the
hot-seat turn-order line names the states too. Every fact is from the B-items' run notes and A1's
waiting-player note. Keys named were checked against `AccessibilityActions` (`Ctrl+R`, `R`, `B`, `A`,
`Ctrl+D`, `Ctrl+T`, `G`, `Ctrl+G`, `Backspace`, `W`, `S`) or are the game's own (`O`, `E`, `F6`) as the
adventure map page lists them. `known-issues.md` is untouched (the owner's line); no changelog line.
`mdbook build docs_src` builds without warnings, and the page's link to Whose Turn It Is resolves.

---

## Owner decisions (2026-12-10)

1. A player's map cursor starts their turn where they left it (A3).
2. The "last spoken" review buffer follows the player: it switches to the incoming player's own
   lines at a hand-over and comes back intact on the player's next turn (A3).
3. No mod-authored "player N's turn" line where the game's own popup names the player and the
   mod reads it. Where A0.2 finds a hand-over the game does not name (for example the popup
   without confirmation, which is given no name), the mod adds the line.
4. A player's armed beacons come back on when control returns to them, as today's code
   (`5e550cde`) does; untested in hot-seat until A3 runs it.
5. The turn-timer key is Ctrl+T, silent when there is no timer (A4).

## Risks

- A0.3 may find the map countdown never runs in a local game; the map half of A4 then waits
  for Part B. (Did not happen: it runs, A0 2026-12-12.)
- Most of Part B's table rows are from reading only. B-items start with their own facts step.
- Online games must not regress from Part A: every Part A item's regression run includes an
  online lobby against an AI once Part B's setup exists, and single-player before that.

### Online regression of Part A (run 2026-12-14)

Two humans online (Steam host, Epic client), in `mp-online`, `mp-online-b8` and
`mp-online-allies`, muted, through the dev routes.

| Item | Covered by | Result online |
|---|---|---|
| A1 hand-over | run now | The incoming player hears "Your turn" and, where the game asks for it, "Confirm, button" (the confirm-required popup, which has no name online); a new round adds "Round N" on both copies. The waiting player hears nothing when another human's turn starts: the game draws the turn-order states (Active, Ready, Waiting, Battle, Dead) only as icons. Open decision, below. |
| A2 host settings | B9, and run now | Host's menu in `mp-online-b8`: "Turn time limits" ticked shows the seven time rows and "Settings will be applied next round"; Close; applied at the next round. The client has no menu (B9). |
| A3 per-player state | run now | Each copy holds only its own team's state (`DevProbe.Players`: client team 1 with its cursor and its "Game saved" notification, host team 0); the cursor starts where it was left. Fixed: the client's Game Menu and objectives during the host's turn (B8). |
| A4 map turn timers | B7 (battle timers), and run now | Host's turn: "1 minute 30 seconds remaining" at its start, Ctrl+T "1 minute 5 seconds remaining", then "1 minute remaining", "30 seconds remaining", "10 seconds remaining"; the game ended the turn at zero and nothing was said after it. The client heard no timer during the host's turn and Ctrl+T was silent there; on its own turn "Your turn", "2 minutes remaining" and the turn stop's "Time left: 1 minute 32 seconds". The host's next turn was again 2 minutes: the game's timed-out time applies only from a second strike (`CalculateTurnTimeForTeam`). |
| A5 battles | B6, B7 | Passed there (B7's Backslash note fixed the map's return). |
| A6 allies | B3, B4, B5, and run now | Players menu on each copy: Allies (self, then the ally as a group "friendly" with its treasury, Resource trading and Trade towns), Enemies. Sending 500 gold: the sender hears "-500", both copies' facades and the client's bar read 9,500 and 10,500; the receiver hears nothing (as in hot-seat, A6). Each copy's towns list holds only its own town; the ally's wielder reads "Mehry Wondercraft, friendly" from the host. |
| A7 save and load | B8 | Passed there, including "Load as online" from the Hotseat tab. |
| A8 documentation | B10 | Not run (B10). |

Open decision (A1): what the waiting player hears when another human's turn starts online.
Options: (a) nothing, as now; (b) the turn-order rows say each entry's state (Active, Waiting,
Battle...), new strings; (c) the existing "{0}'s turn" line when another human's turn starts
online. Recommendation: (c), which owner decision 3 already allows where the game does not name
the hand-over, and which hot-seat never reaches (the incoming player's own popup names it).
**Decided (owner, 2026-12-14): (b) and (c), and the waiting player reads whatever the game draws.
Done (A1's waiting-player note).**

### Run of 2026-12-17: own sight, allied words, pillaged structures, comma

Muted, through the dev routes, in `mp-allies` (hot-seat), `mp-online-sim` and
`mp-online-allies` (Steam host, Epic client), and `test` (no ally). Moves were teleports except
where said.

- Own sight. The ally moving out of the player's sight, uncovering objects there, and an enemy
  seen only by the ally: nothing said on the player's copy, during the player's own turn
  (`mp-online-sim`) too, and the scanner lists the objects. Into and out of the range of the
  player's wielder, and of the town alone: "Revealed Mehry Wondercraft", "Mehry Wondercraft no
  longer visible", also when the ally walked out by their own keys. Own finds are said; objects
  the ally had already uncovered are not said again. Fixed: an ally near an artifact in the
  player's sight renamed it ("Revealed Mace (green)", then "Revealed Artifact").
- Pillaged. A dwelling and a peasant hut leave Neutral and the reachable list, read "Pillaged"
  under All, and come back when repaired. Fixed: one pillaged in the fog read "Pillaged" at once;
  the game draws it intact and gives no tooltip until it is seen again, and the mod now reads
  what is drawn.
- Comma and Shift+comma start at the nearest result after one appeared with the cursor still.
- "Friendly" and "Allied" in one Friendly list, two mines of one name in one stop; the words swap
  at the hand-over. In Spanish: "Propio", "Aliado", "Propios y aliados", and "Propio" in
  placement and battle.
- Map build 0.26 to 0.79 ms; own sight 0.015 to 0.03 ms after a command, 0.001 ms otherwise.
- Not run: an AI ally, and a battle with an ally's troops beside the player's.

### Run of 2026-12-17: lobby lines, turn ends, the cursor on another human's battle turn

Muted, through the dev routes, Steam host and Epic client: a new lobby, `mp-online-sim-rivals`,
`mp-online-sim`, `mp-online`; then `test` and `mp-rivals` on the Steam copy. No code changed.

- Lobby: "Player 0001 joined", "left", "was kicked" (at once, with no "left" after; once after a
  reload), "moved to slot 3", "moved to team 1", "chose Rana". Four picks in a third of a second say
  the last; two picks over a second apart say both. A map change says none on the client. Wielder,
  colour and one's own changes say nothing. The lines go on under the chat and the game settings,
  not while the host is choosing another map.
- Ready: "All other players ready", "All players ready", "Player 0001 is not ready"; an AI's seat
  does not count. Both lobby announcers cost 0.02 ms a frame together.
- Simultaneous turns: "All other players ended their turn", "Player 0001 cancelled their end of
  turn", also under the Game Menu, and after the player's own battle for an end made during it. The
  player who had ended already hears nothing for the last one.
- Strict turns: human to human says only "Player 0001's turn". Human to AI said nothing in three
  tries: the AI's turn was over, and the round with it, before the half second the line waits.
- "Spectate Neurrone's battle, button".
- Battle cursor: one turn line and one troop readout from End Turn and from the turn order, for two
  enemy troops in a row, with the other player first, on both sides of a fight for the hostiles,
  and for a spectator. `,`, `.` and Space answered at once. No move on an AI's or Auto Battle's turn,
  online or in single-player, nor under the Game Menu or chat. Inspect mode is left when another
  human's troop starts its turn, as on one's own.
- Not run: "X is ready" and "X ended their turn" beside a third player who is not, a random map
  made again in the lobby, and a ready player losing the connection.

### Run of 2026-12-17: player actions, Report player, the Wait message, the Online tab, the bug reporter

Muted, through the dev routes, `mp-online` (Steam host, Epic client) and both main menus. No player
report and no bug report was sent, and neither Send button was pressed.

- Player actions open from the lobby, the Players menu ("Neurrone, group, Team 1, red, enemy,
  collapsed", then "Show Player Actions, button") and the Online tab's "Muted players, Neurrone,
  button", each time over the page they came from, and closing returns to the same row. In the
  lobby the host's copy has no such button for the client.
- Report player: "Report player", "Player: Neurrone, 1 of 5", reason, description, Cancel, and
  "Send report, button, unavailable" until a reason and a text are given. Cancel closes it and a
  new opening is empty. Fixed: the reasons were read as localization keys, which is what the game
  draws.
- Mute and unmute: the row under "Muted players" goes and the cursor lands on the Online tab.
- Wait message: header and message, changed texts, one over another, a popup over it, and the focus
  coming back; one and two frames say nothing, nor does the one a host migration shows. A real
  reconnect: "Disconnected", "You got disconnected from the game, trying to reconnect... 2 of 2"
  when it lasts; a quick one is gone before it is read. Fixed: the page under a new message read
  its button as unavailable, and the map announced itself between the question and the message.
- Bug reporter: every window read. Fixed: slider tooltips, the text of a found issue, and the game's
  "Wait...". The search was not pressed, because it sends the typed text to the tracker; the
  windows after it were opened by `/eval`, the list with made-up issues. Its known-issues line stays.
- The old host that reconnects after a migration lands on a map with no HUD, round 0 and no
  player in control, while the new host still reads "Disconnected". Seen once, cause not looked for.
- Builds: 0.04 to 0.11 ms.
- Not run: Block, Link, the search in the bug reporter, both Send buttons, Escape as a real key, and
  a reconnect in a battle.

### Run of 2026-12-17: players without a slot, the Name field, the old host after a migration

Muted, through the dev routes, two copies: lobbies, and `mp-online` for the migration.

- Without a slot: "Player 0001 joined, no slot", "Player 0001 has no slot", "You have no slot",
  "Player 0001 moved to slot 3", "Player 0001 was kicked", each once. Leaving a slot and taking
  another at once says only the move. The row "Unassigned Players, Player 0001, no slot, 1 of 1"
  comes and goes with them. The map with too few slots was made by editing a map's player count in
  memory, since the list has none. Game settings: "Name, editable, Neurrone's Arcane Buffoonery".
- Fixed: after Join, the cursor read the slot's old name ("Empty, Not ready") and nothing corrected
  it; the new name is now read when the game draws it.
- The old host after a migration: the game's fault, left alone. It came back with no team in two of
  two valid tries. In one, with the mod's patches and frame update off on both copies, it stood on
  a map with no HUD and only the Game Menu worked. In the other, mod on, the first Reconnect ended
  on the "Disconnected" question again and a second one failed too. The new host's server has no
  record of which team the old host held (`_reconnectMapping`) and no password record for any team,
  so `CheckPassword` refuses every join. Way out: the old host quits to the main menu, the new host
  picks "Save Game & Quit to Main Menu", loads that save from the Online tab and gives the code;
  tried, and both had their own teams back.
- Not run: starting the game while a player has no slot, a map that ships with one slot, three real
  players. Nothing is said when the game itself puts you back in a slot.
