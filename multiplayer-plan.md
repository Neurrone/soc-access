# Multiplayer plan: online and hot-seat games, fully accessible

Written 2026-12-10. Replaces `hotseat-plan.md`, whose design survives here as Part A, item A3.

## Goal

A blind player can play a whole multiplayer game, hot-seat or online, without sighted help:
know whose turn it is and how long they have, hand control over, play battles against a human,
work with allies, recover when someone disconnects, and save and resume the game.

## How this plan is worked

- **`adapter-lifetime-plan.md` runs first** (owner, 2026-12-10). A3 is designed not to need it;
  once it has landed, A3 may key the map adapter on the player instead, if that is simpler.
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
| Chat | no | the chat button is shown only online (`AdventureHUDStateHandler`) |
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

### A3. Per-player state in hot-seat (from the old hot-seat plan)

Today player B can page back through player A's map notifications, and the cursor and scanner
position carry over between players. Three separate watchers already handle the revealed list,
the discovery baseline and the beacons (`f0d9e2af`, `4450c14a`, `540f78d2`).

Design, changed from the old plan so it no longer waits for `adapter-lifetime-plan.md`:
- `PlayerToken`: the adventure game identity and `Teams.LocalTeamInControlId`, both read from
  the game every frame. Constant in single-player and online games.
- `PlayerScope` (owned by `SocAccessMod`, `Reset()` in `Stop`): `Get<T>(PlayerToken)` gives the
  one `T` for that game and team; entries for a game are dropped when the game identity
  changes. In memory only.
- Each piece of per-player state is looked up through the CURRENT token when it is used, so
  nothing has to be told about a hand-over. This replaces the old plan's "rebuild the map
  adapter on hand-over", which needed the adapter-lifetime refactor first.
- Moves into the store: the revealed registry, the armed beacons, the map-notifications review
  buffer, the "last spoken" UI review buffer (decision 2), and the cursor and scanner position
  (decision 1).
- Stays shared: mod settings, keybinds, custom scanner slots. Stays per battle: the combat
  review buffer and the narrator.

Acceptance (`mp-rivals`), the old plan's script:
1. A reveals something, arms beacon 1 on a bookmark, moves the cursor off A's wielder, leaves
   the scanner on a non-default category, ends turn.
2. At the hand-over A's beacon goes silent and nothing of A's is spoken.
3. B's revealed list holds only B's finds; B's bookmarks, not A's.
4. Nothing A discovered is announced to B as newly revealed.
5. B's kingdom overviews, wielder list and town list are B's.
6. Back to A: beacon 1 is on again and A's revealed list is intact.
7. Neither player can page into the other's notifications.
8. A's cursor and scanner are where A left them.
9. A's last-spoken buffer holds A's lines again, none of B's; B's held B's during B's turn.
10. A hot reload during B's turn: everything is B's afterwards (armed beacons excepted).
Regression: single-player turn, quick and manual battle, loaded save, all trees unchanged.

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

Acceptance: `mp-rivals` with timers on (set through A2), base time 2:30 and battle time 1:30.
Capture `/speech` across a whole map turn: the start line, "2 minutes", "1 minute", "30
seconds", "10 seconds", in order, none of them cutting off other speech. Then a manual battle
between the two humans: the start line on each troop's turn, warnings on a turn left to run.
The hotkey and the rows on both screens. Timers off: Ctrl+T says nothing and nothing
is announced. If A0.3 found the map countdown does not run in hot-seat, the map half moves to
Part B and only combat is tested here.

### A5. Battles between two local humans

From the old plan's Phase 5, scoped by A0.4. Likely: the friendly and enemy wording and the
troop cycles follow the side whose turn it is, not a fixed local side. Hot-seat placement
(`a228128a`, `8cc474d7`) is already in and gets its acceptance run here.
- Acceptance (`mp-rivals`): A attacks B with manual battle; both placements; each player's
  turn says their own troops as friendly; inspect, the next and previous troop keys and the
  threat key behave from the acting player's side; the result screen.

### A6. Allies

Mostly verification; fix what fails.
- Acceptance (`mp-allies`): send resources and gift a town to the ally (`SendResourcePopupScreen`,
  `GiftTownPopupScreen`); the receiving player hears the notification on their turn; the
  player menu shows the ally; the AI defeats one ally (or `/eval` surrender) and "partner
  defeated" is spoken; claimed beacons notifications; win and loss screens for the team.

### A7. Save and resume a hot-seat game

- Acceptance: save `mp-rivals` mid-turn through the pause menu, quit to the main menu, load it
  with "Load as hotseat" through the mod's load screen, play a hand-over. The lobby step for a
  loaded game, if there is one, read in full.

### A8. Player documentation

A multiplayer page in `docs_src/src/`: hot-seat, what follows each player and what is shared,
turn timers and the hotkey, the host settings menu. Extended in B10.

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
- A fixture: an online game between the two copies on the smallest map, saved as
  `mp-online` (host side).

### B1. Disconnect menu

`OnlineClientMenu` ("Common/ClientDisconnectMenu/..."), opened on disconnect, desync, host
migration and loading into an unsynced game. Each player's row: name, coop or defeated or AI,
connected or disconnected; the host's Kill and Set as AI buttons; Save and quit; Quit; the
confirmation questions.
- Acceptance: quit the second copy mid-turn; the host hears the menu, sets the dropped player
  to AI, then repeats with Kill, then with Save and quit; the client side's view of a host that
  drops (host migration).

### B2. Chat in a real game

Built and spoken already, never run between two machines. Acceptance: messages both ways on
the map and in combat, the all and team choice, unread state on the button.

### B3. Pings

Receiving: speak "<ally> pinged <place>" with a key to jump the cursor there. Sending: a key
that pings the map cursor's tile through the game's own `IMinimapPingManager.Ping(x, y)`, which
is what the minimap's right click calls. Acceptance: pings both ways between allies; an enemy
never hears one; the quarter-second limit.

### B4. Simultaneous turns

Facts first: what the game does when a battle is refused because an ally in your simultaneous
group is fighting (`TeamInteractionState.SimTurnCannotBattle`); whether anything is said when
simultaneous turns end ("LeftSimTurnGroup", which the centered-notification patch should
already speak). Then make the refusal audible, through the game's own feedback if it has any.

### B5. Spectating an ally's battle

The spectate button on each turn-order entry (`TeamQueueEntryBehaviour`); the combat screen
as a spectator (no local side: friendly and enemy wording, which keys apply), its Stop
spectating button and the spectator count. Acceptance: spectate a battle to its end, and leave
one early.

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

### B7. Online battles against a human

The opponent's turn narrated, the battle timer for each side, surrender. Acceptance: a full
manual battle between the copies.

### B8. Online save and resume

Save, everyone leaves, the host loads from the Online tab ("Load as online"), the other player
rejoins and takes their old place; the lobby for a loaded game read in full.

### B9. The online-only host settings

The simultaneous-turn and humans-fight-for-hostiles toggles in the A2 menu.

### B10. Player documentation

Extend the A8 page: chat, pings, spectating, disconnects, resuming online.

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
  for Part B.
- Most of Part B's table rows are from reading only. B-items start with their own facts step.
- Online games must not regress from Part A: every Part A item's regression run includes an
  online lobby against an AI once Part B's setup exists, and single-player before that.
