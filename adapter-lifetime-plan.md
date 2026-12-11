# Adapter lifetime plan — one adapter per subject

Written 2026-09-18 after the stale-state audit (commits `6a7d95ae`..`56c06aca` on `main`, 55
commits). `multiplayer-plan.md` (item A3) no longer depends on this plan: its per-player state
is looked up through the current player instead of a rebuilt adapter.

## The problem

`LiveScreen.SyncLive` (`soc-access/screens/LiveScreen.cs:88`) and `AdaptedSource.Current`
(`soc-access/screens/ScreenSource.cs:464`) build a new adapter only when the game OBJECT the
source answers with changes. AGENTS.md ("Screen Resolution") turns that into a rule: an adapter
"lives exactly as long as the menu instance it wraps", so a cache "about this menu" is an adapter
field and "needs no reset".

That is true only if one game object serves one subject. The game breaks it constantly:

- one `PreBattleMenu` for every battle the adventure scene does not unload for
  (`PreBattleMenu.cs:281` assigns a new `_mapFormat` per battle);
- one settlement menu, one defence menu, one hostile-join menu, one post-battle menu, one mini
  menu per adventure scene, each re-shown for another town, encounter, battle or entity;
- kingdom overviews refilled from an entry POOL on every `Show(teamId)`; `Hide` only deactivates;
- the project-container menus (options, pause, save/load, codex, tutorials, quit popup) are one
  instance for the whole process, across scenes, games and saves;
- the language changes live, in place, with no object replaced.

14 of the audit's commits (about 1,040 added lines) do nothing but key ONE adapter cache on its
subject, its opening or the language: `6a7d95ae`, `a228128a`, `7a8174ba`, `155c16e2`, `353491c7`,
`c6576280`, `4b51e1c1`, `f0d26986`, `3d49a0fc`, `8541041b`, `a7e4563d`, `eb07d0d8`, `af171931`,
`56c06aca`. Every one was found by audit, not by design. The next cache someone adds will be
wrong by default, because the documented rule says it needs no key.

## The change

The slot that holds an adapter is keyed on the game object AND a subject token. When the token
moves, the slot disposes the adapter and builds a new one, and every cache on it goes with it.

### One slot type, used by both holders

`SubjectSlot<TAdapter>` (new, `soc-access/screens/`), used by `LiveScreen` and by `AdaptedSource`
so the two cannot drift apart. It holds: the menu object, the subject token, the language, the
presence flag, the adapter. `Sync(menu, subject)` answers the adapter and rebuilds when any part
of the key moved.

### The key, every part read from the game each frame

1. **The menu object** — as today.
2. **The subject token** — `protected virtual object SubjectToken(object menu)` on `LiveScreen`
   (and a `Func<TMenu, object>` on `AdaptedSource`), compared by `Equals`. Default null. A screen
   whose menu is re-shown for another subject answers with that subject: the `MapFormat` for the
   pre-battle page, the `IBattleResult` for the post-battle page, the two commanders for hostile
   join, the map entity for the settlement, defence and mini menus, `_async` for the kingdom
   overviews, the current tutorial entry for the tutorial screens.
3. **One continuous presence** (default ON, opt-out): an adapter that has been present and is
   then seen not present is SPENT. It is kept, because `IsPresent` is asked through it and an
   adapter must not be built per frame while a menu is closed; on the frame a spent adapter
   answers present again, the slot disposes it and builds a new one before anything else reads
   it. Rebuild happens on the RISING edge of presence. This covers every "closed, then opened for
   something else" case with no per-screen code.
   - The known hole: a Hide and a Show inside one frame (the kingdom HUD re-toggling a tab,
     `TutorialManager.ShowTutorialInternal`, `MapEntityMiniMenu.Show` for another entity). Those
     screens MUST name a subject token; the lint below cannot prove which screens need one, so the
     list in Phase 3 comes from the audit and is checked against the decompiled `Show` methods.
4. **The language** (default ON): `GlobalLocalizationVariables.LocalizationHandler.CurrentLanguage`
   by reference. A language switch rebuilds the adapter; every string it froze goes with it.

### Two kinds of change

The slot reports WHY it rebuilt: `SubjectChanged` (menu, token or presence) or `LanguageChanged`.
`LiveScreen` reacts differently:

- `SubjectChanged`: say the screen's name while focused (as `Live`'s setter does today) and drop
  the navigator's kept state for this screen (`Navigator.ScreenClosed(this)` when the navigator
  is not attached to it, `Blur()` when it is — `af171931` found `ScreenClosed` detaches the
  navigator and nothing re-attaches it while `Current` is unchanged).
- `LanguageChanged`: rebuild silently and keep the cursor. The focused node's live text re-speaks
  through the navigator's own live watch.

This replaces the three "start from the top" fixes (`a7e4563d`, `af171931`, `56c06aca`):
`KeepStateOnPop` goes back to a constant `true` on the four screens that have it, because the
kept state is now dropped by the subject changing, not by which pop it was.

### Opt-outs from presence

- `AdventureMapScreen`: popped for every story sequence and quick battle with the same adapter
  coming back; the adapter holds the event listener, the grid, scanner state and beacon voices.
  Presence OFF.
- `CombatScreen`: the game already gives it a new scene and adapter per battle; the story gap
  inside a battle must keep the adapter. Presence OFF.
- The four community-maps screens that keep a selection across open/close
  (`CommunityMapsSources`, not `ScreenSource`): presence OFF; language ON replaces their
  `SyncLabelLanguage()`.
- Anything whose adapter constructor measures over 2 ms (Phase 0 measures them all).

### Reload safety (the rule this must not break)

A hot reload starts every slot empty; the first frame builds the adapter and records the key
read from the game at that moment. No part of the key is an event, a counter a patch increments,
or anything a hook writes. Verified 2026-09-18 on the current code: reload with the troop
overview open and on the siege pre-battle page, tree identical both times.

New lint (`soc-access/tests/Lint/`): a `SubjectToken` override, and every member it calls in the
mod, may not read a `[HookWritable]` member or a static of a class under `soc-access/patches/`.
An exception is reported to the owner before it merges, like the existing lints.

## What gets deleted, and only after its screen is migrated

Each deletion is its own commit, made after reading that the slot key covers the case, with the
spoken tree diffed before and after (`GET /gui/graph?buffers=1`).

| Today | Replaced by |
|---|---|
| `TroopPlacementHexGrid._snapshotState` + `RebuildAfterStateChanged` (`a228128a`), carry release in `WatchInstruction` (`8cc474d7`) | token = `MapFormat` + placement state name; the grid is keyed on adapter identity already |
| `CommunityMapsHomeAdapter` row-label miss re-probe (`8541041b`) | KEEP (presence is off for it) |
| Per-site language guards left from `4b51e1c1`: `AdventureMapAdapter._mapInstructionKindsLanguage`, `CombatAdapter._combatInstructionKindsLanguage`, `AdventureMapScreen`'s tile and tooltip memos | language in the key, once the map and combat screens track it (neither does); the map's two memos are screen fields and would first have to move to the adapter |

KEEP the language guard inside `SlotSnapshot` and `ContainerMemo` (`c6576280`): `ModDialog` and
other non-`LiveScreen` users read through them, and it costs one reference comparison.

## What this does not touch

Staleness inside one subject that is already read from the game every frame: the HUD lists keyed
on entity id, the combat inspect, tooltip and preview keys (keyed on the battle turn), the mini
menu's rows and deferred-destroy frame, `MenuRows` survivor indices, the keybind retry. These
are correct by construction and stay as they are. Everything else that the 2026-09-18 audit
fixed outside adapters moves under one rule in Phase 7.

## Phases

**Phase 0 — groundwork, no behaviour change.**
- Correct AGENTS.md, "Screen Resolution", the paragraph beginning "Per-menu state lives on the
  adapter". Done 2026-12-10 as an interim correction (the old rule is false; key on the subject
  until this plan lands). The final text below replaces it when Phase 5 lands, because before
  then it would describe a slot that does not yet key on subject, presence or language: *"A screen object lives for the whole mod load. An adapter lives as
  long as the SUBJECT it describes: the slot that holds it (`SubjectSlot`) is keyed on the menu
  object, the subject the menu is showing, one continuous presence and the language, all read
  from the game every frame, and builds a new adapter when any of them moves. The game reuses
  its menu objects - one pre-battle page for every battle, one settlement menu for every town,
  one options window for the process - so 'one adapter per menu object' was never 'one adapter
  per subject'. A cache about the subject is an adapter field and needs no key of its own; a
  cache that can go stale WITHIN one subject (a list the game re-sorts, a pooled row, a turn
  passing) is keyed on something read from the game each frame."*
- Measure every adapter constructor (eval recipe in `docs/dev-loop.md` §4a, timing `Adapt`), put
  the table in this file. Anything over 2 ms is a finding to fix or an opt-out.
  Measured per screen when its phase reaches it (2026-12-10 change): presence rebuilds per
  opening only for screens migrated in Phases 2, 3 and 5, and each of those is visited in-game
  in its own commit anyway. `DevProbe.TimeAdapt()` times the current screen's `Adapt`.
- Done 2026-12-10: `soc-access/screens/SubjectSlot.cs`, `tests/SubjectSlotTests.cs`. Write `SubjectSlot` with unit tests over a fake `IPresent` adapter: same key keeps; menu,
  token, language each rebuild; spent adapter rebuilt on the rising edge and never while closed;
  the previous adapter is disposed exactly once; a throwing `Dispose` does not lose the new one.

**Phase 1 — the slot, behaving exactly as today.** `LiveScreen` and `AdaptedSource` use
`SubjectSlot` with token null, presence OFF, language OFF. Prove no change: `GET /gui/graph` on
every reachable screen before and after, and a hot reload on three of them.
  Done 2026-12-10. Spoken trees identical between the Phase 0 build and this one on the main
  menu, the adventure map (`test` save) and the pre-battle page; hot reloads on the pre-battle
  page and twice on the map, trees identical and no exception logged; a countdown system popup
  (an `AdaptedSource`) read, answered and closed back to the map. Two deliberate differences:
  `AdaptedSource` now disposes a replaced adapter (`SystemPopupAdapter` and `PopupMenuAdapter`
  only detach a handler, so a second dispose from the message dialog screen is harmless), and
  an adapter constructor that throws leaves the slot empty instead of keeping the previous
  adapter undisposed.
  Finding for Phases 2 to 5: where a screen's `Adapt` is a cast because its source already
  answers with the adapter (message dialog, story text, troop management, platform user menu),
  the subject and presence keys go on the `AdaptedSource`'s slot, never the screen's. The
  screen's slot would dispose the adapter and then be handed the same object back.

**Phase 2 — project-container menus** (options, pause, save/load, codex, tutorial simple and
slideshow, quit popup, message dialog's popup sources, platform user menu, bug report): presence
and language ON, tutorial token. Delete the options capture reset and the tutorial baselines.
In-game per screen: open, close, reopen from another scene; switch language with it open.
  Done 2026-12-10. `LiveScreen` builds its slot on the first `SyncLive` from three virtuals
  (`TracksPresence`, `TracksLanguage`, `SubjectToken`, all off by default) plus
  `RestartsOnNewSubject`, which blurs the navigator on a subject change for the two tutorial
  screens only (their page and body keys are the same for every tutorial); `AdaptedSource` takes
  `trackPresence` and `trackLanguage` as optional arguments. The language is
  `GlobalLocalizationVariables.LocalizationHandler.CurrentLanguage` (`GameLanguage.Current`), read
  each time a tracking slot syncs; `SetCurrentLanguage` assigns another definition, so a
  reference compare sees the switch. Options' capture reset, the tutorials' `_lastTutorial` and
  their two roster entries are deleted. Verified per screen on the `test` save: tree identical to
  the Phase 1 build, language to German and back with the cursor moved (new adapter, cursor kept,
  nothing spoken; options switched through its own `HandleLanguageChanged`), close and reopen,
  hot reload with it open; options, codex, bug report and quit popup also opened from the main
  menu, and pause and options again after reloading the save. Tutorial replacement in place
  (14 -> 10, 4 -> 2) says the new title and starts at the top, as `af171931` did. Every
  `Adapt` under 0.15 ms and every build under 0.6 ms. NOT verified: the platform user menu (no
  platform user to show it for).
  Findings: a language switch under a screen whose `Adapt` is a cast reaches its slot as a new
  menu object, so it is reported as `SubjectChanged` and would say the screen name if the name
  moved with the language (the three popups tested keep their title text, so nothing was said).
  A hot reload puts the cursor back on the screen's landing (seen on save/load); that was so
  before this phase.

**Phase 3 — adventure-scene menus**, one commit per screen, in this order (highest audit yield
first): pre-battle, post-battle, kingdom overviews, hostile join, settlement + defence + their
draft/upgrade sub-pages, mini menu, spellbook, the town and trade menus, level-up, world choice
and confirm, claim, teleport, dialogue, random event, player menu. For each: name the token (or
state that presence is enough and why), delete what the table lists, run the two-subjects test
(open for A, close, open for B: the tree is B's and the arrival starts at the top).
  Done (batch 1) 2026-12-10: pre-battle, post-battle, kingdom overviews, hostile join, one commit
  each. Pre-battle: presence ON, token = `MapFormat`, language OFF (the board's tile cursor lives
  on the grid, built per adapter, so a language rebuild would reset it; the adapter keeps nothing
  in a language); `GetMap()`'s invalidation is deleted. The placement state is NOT in the token,
  so `_snapshotState`, `RebuildAfterStateChanged` and the carry release in `WatchInstruction` are
  kept: a new grid on a hot-seat hand-over would not read the new side's tile out, and the carry
  is the navigator's, which no adapter rebuild releases (hot-seat is not reachable from the dev
  server). Post-battle: presence and language ON, token = `IBattleResult`; the result and language
  list keys are deleted, `ShownCommanderId` kept. Overviews: presence and language ON, token =
  `_async` (`OpeningOf`); `SyncOpening()` deleted. Hostile join: presence and language ON, no
  token (a new encounter only starts after the last window went down); the `_seenStage` reset
  deleted. Each: tree identical to the old build on the same state, two-subjects test passed
  (two battles with equal defender counts for post-battle), language to German and back, hot
  reload with it open. Every `Adapt` under 0.4 ms, every build under 0.11 ms. Findings: a Hide
  and Show of an overview inside one frame keeps the navigator's cursor on the pooled entry
  object, which then draws another row (Phase 4's kept-state drop); a language switch under a
  focused troop row re-speaks its live parts in the new language through the live watch.
  Done (batch 2) 2026-12-10: settlement + defence with their sub-pages, mini menu, spellbook, one
  commit each. Settlement and defence: language ON, token = the map entity (`EntityOf` on each
  adapter), presence OFF: their `IsPresent` is the landing page, which the game deactivates under
  every troop sub-page, so presence would rebuild on every return from Draft or Upgrade, and
  Phase 4's kept-state drop on `SubjectChanged` would then lose the cursor that comes back to the
  button. The draft and upgrade sub-pages take the same token plus presence and language on the
  town's and the defence menu's `AdaptedSource` (their `Adapt` is a cast), which now takes a
  `subject` function. Nothing deleted there: the kept-state handling is the two `KeepStateOnPop`
  conditionals (Phase 4) and the adapters held no subject-keyed cache. Mini menu: presence and
  language ON, NO token, against the list above: `Show` redraws the open menu in place for another
  entity, and on that frame the adapter skips the previous entity's rows, which Unity destroys only
  at the end of the frame, by the identities it read them by (`7c2fc519`); a token would build a
  new adapter with no such list on exactly that frame. Spellbook: presence and language ON, no
  token; the header miss key (`eb07d0d8`) is back to a probed flag. Each: trees identical to the
  old build's, two-subjects test passed (Crowpoint and Hazelpoint; the castle for the mini menu;
  the two wielders' books), language to German and back with the cursor moved, hot reload with it
  open. Every `Adapt` under 0.22 ms; builds under 0.15 ms except the spellbook's, 0.53-1.26 ms
  (a finding; the build path is unchanged). Findings: a town closed while one of its sub-pages is
  up leaves the landing's kept cursor on Draft or Upgrade, so the next town opens there rather than
  at the top (`KeepStateOnPop` was true at the cover; Phase 4); the mini menu redrawn in place for
  another entity says nothing and keeps the cursor (unchanged, and why it has no token); the game
  leaves some drawn text in the old language until it redraws it (the settlement's Draft and
  Upgrade lines and building name, the upgrade cards' troop names, the mini menu's rows).
  Done (batch 3) 2026-12-10: the town and trade menus (build, research, marketplace, artifact
  market, trading, hire, rally point, the dwelling's troop pages), level-up, world choice and
  confirm, claim, teleport, dialogue, random event, player menu and its gift-town and
  send-resource popups, one commit each. Phase 3 is complete. Every one: presence and language
  ON. Token = the menu's own per-opening `_async` (`OpeningOf`; teleport's `_currentAsync`),
  because each of these menus can be shown again over itself or closed and reopened inside one
  frame, which presence cannot see; the dwelling's host source takes the building (`EntityOf`),
  the two popups the team they show (`TargetTeamOf`). Teleport, dialogue, random event and the
  dwelling host put the keys on their `AdaptedSource`. Deleted: the build menu's
  `_buildTimeLanguage`, the marketplace grid snapshot's language key, the artifact market's
  `_categoryLabelsLanguage`; the artifact market's slot snapshot is kept (keyed on game state).
  `_inTeleportMode` untouched (Phase 7). Each: tree identical to the old build's, language to
  German and back with the cursor moved, hot reload with it open, no exception logged. Two
  subjects passed for build (two sites), marketplace, artifact market, hire, rally point,
  dwelling, level-up, world choice and confirm, claim, teleport, dialogue, random event.
  Unverified: research, trading and the player menu have only one subject in this save (two
  openings and an in-place re-show tested instead; a trade with an enemy wielder throws in the
  game's `InventoryHUD.Setup`); the popups were shown for enemy teams, the save has no ally;
  neither dwelling has an upgrade page. Every `Adapt` under 0.24 ms; builds under 0.8 ms except
  trading's, 0.54-1.06 ms (a finding; the build path is unchanged). Findings: shown again over
  itself, a menu gets a new adapter but keeps the cursor and says nothing when the name is
  unchanged (Phase 4); the marketplace's player-owned `Show` throws in the game when the team owns
  no marketplace; the random event's text and the build menu's size names stay in the language
  they were drawn in.
  Mini menu redrawn in place, 2026-12-11: now handled, still without a token. The adapter asks the
  menu's `_entity` every frame and compares its game id (`TakeEntityChange`), so two farmhouses
  of one name differ; on a change the screen's `IsActive` runs the slot's own subject-changed step
  (`SayNameIfChanged`, then `Blur`, so the cursor lands on the first detail line), on the same
  adapter that keeps the outgoing rows' skip list. Verified wood → castle → settlement, quarry →
  quarry, farmhouse → farmhouse (the cursor moves, the name is not repeated because it has not
  moved), same entity again silent, hot reload with it open clean.
  Mini menu build, 2026-12-11: 1.36 ms on a quarry with Upgrade and Sell, because every build
  composed each action's label and its tooltip's lines from the game's details. The label is now
  composed when read, and whether the tooltip has lines is remembered per button against the
  details object the game filed on it (read every build); builds 0.015-0.04 ms, output unchanged.
  Done (leftovers) 2026-12-11. The adventure-scene screens Phase 3 did not list, from a pass over
  `soc-access/screens/`: the move-troop popup (presence and language, no token: its source answers
  with no ghost between two drops), the wielder sheet, the message dialog's three adventure
  sources (map message, custom message, the mini menu's confirm popup), the story text's lore
  panel and letterbox, the post-adventure result and statistics pages. Left off: the chat window
  (`ChatSource` is one static adapter shared with the map's, the battle's and the lobby's chat
  button bands and the lobby's window, not an `AdaptedSource`; its history is keyed on the team
  and the game's rendered text already). Out of scope: battle-scene screens, the map, Phase 7.
  Move-troop popup: verified tree identical to the old build's over the open popup (the reload
  doubles as the hot-reload check), German and back with the cursor on Move all left (new
  adapter, cursor kept, the hotkey tooltip back in German), two drops (Footmen, then Archers onto
  another empty slot: B's amounts, arrival on the slider); `Adapt` 0.07 ms first, 0.001 ms mean;
  build 0.03 ms.
  Wielder sheet: presence and language, no token (every `Open` caller asks `IsOpen` first, so the
  sheet is never shown over itself for another wielder). Deleted: `InventorySlotReader`'s
  mouse-instruction language key (`4b51e1c1`); its three readers (the sheet, artifact market,
  trading) are all on language-tracking slots now. Verified tree identical to the old build's for
  both wielders, two subjects (Peradine with the cursor on Defence, closed, Cecilia: her tree,
  arrival on the tutorial button), German and back with the cursor on the helmet (new adapter,
  cursor kept, no game mouse-instruction line in the German tooltips), hot reload with it open
  (tree identical but for the cursor, which goes back to the landing as Phase 2 found);
  `Adapt` 0.08 ms first, 0.003 ms mean; build 0.26-0.48 ms.
  Message dialog: the map message and the custom message take presence, language and their own
  `_async` (`OpeningOf`) on their `AdaptedSource`, because `ShowHintPopup` and
  `ShowCustomMessageMenu` start with `HideAll`, so one message replaces another inside one call;
  the mini menu's confirm popup takes presence and language with no token, as the project's
  confirm popup did in Phase 2 (`Show` refuses while it is open). Nothing deleted (the three
  adapters keep no cache across frames). Player-facing fix: a message replacing another used to
  keep the old adapter and say nothing; it now says the new title, the cursor staying where it
  was (Phase 4 would seat it on the body). Verified for each: tree identical to the old build's,
  two subjects (closed and reopened with other text: the new text, arrival on the body), German
  and back with the cursor on a button (new adapter, cursor kept), hot reload with it open. Each
  adapter constructor under 0.001 ms; builds 0.016-0.026 ms. Found, the game's: the custom
  message, the first time it is shown after a hint popup, draws its prefab's placeholder text
  ("Pouch of gold", "button") and its buttons do not answer; the next `Show` draws correctly.
  Story text: the lore panel and the letterbox take presence, language and their own
  `_loreAsync` (`OpeningOf`) on their `AdaptedSource`, as the dialogue did in batch 3: the next
  line is shown over a panel or band that is still up. The node keeps its key, so the cursor stays
  and the live watch reads the new line exactly as before (nothing else is said: the screen has
  no name). Nothing deleted. Verified for both: tree identical to the old build's, a line shown
  over the open one (new adapter, the same speech as the old build: the panel's line through the
  live watch, the letterbox popping and arriving again because it fades between lines), closed and
  reopened, German and back, hot reload with it open. Constructors 0.0001 ms; builds 0.012 ms.
  Post-adventure statistics: presence and language, no token (it describes the one game that
  ended and opens only from the result page's Statistics button, which its blocker covers).
  Nothing deleted: the table rows are keyed on the graph type and the team and round counts, the
  team list on the frame. Reached by surrendering (`SurrenderAdventureGameCommand`) and opening it
  through the result menu's `_statsMenu`, the campaign's defeat page drawing no Statistics
  button. Verified tree identical to the old build's, German and back with the cursor in the
  table (new adapter, cursor kept), closed and reopened (new adapter, arrival on the graph type),
  hot reload with it open. `Adapt` 0.06 ms first, 0.001 ms mean; build 0.15-0.36 ms. Found, the
  game's: each opening lists the teams in the reverse order of the last (the old build too).
  Post-adventure result: presence and language, no token (shown once, for the game that ended,
  and the scene is left from it). Nothing deleted. Verified tree identical to the old build's on
  the campaign defeat page, the new build reloaded over it (the hot-reload check), German and back
  with the cursor on Main Menu (new adapter, cursor kept), the statistics window opened and closed
  over it (same adapter, cursor kept: the page stays present under it). Not verified: a second
  subject (one ended game per scene) or a victory page. `Adapt` 0.07 ms first, 0.001 ms mean;
  build 0.09 ms.
  Hostile join: the mass-move text's language key
  (`_massMoveLanguage`, `4b51e1c1`) is deleted, its probe flag kept; the screen's slot has built
  one adapter per language since batch 1. Verified on a join-stage encounter: tree identical to
  the old build's, a new adapter on German and back with the text read again, hot reload with it
  open clean (the text stays English in German: the game's tooltip keeps the wording it was
  given).

**Phase 4 — navigator kept state follows the subject.** `SubjectChanged` drops it; revert the
three `KeepStateOnPop` conditionals to constants; delete `CombatScreen`'s `ScreenClosed` call.
  Done 2026-12-11. `LiveScreen.StartOver` runs on every `SubjectChanged`: it says the new name
  while the page is focused AND still drawn (a token that moves as the menu closes, as an opening
  token does, says nothing), then `GraphNavigator.ForgetState` drops the cursor, every Tab-stop's
  remembered position, the expanded groups and any pending landing - in place for the focused
  screen (the subject can be seen to change inside a build the graph is running, so the state
  object is emptied, never replaced), as `ScreenClosed` for any other. `RestartsOnNewSubject` and
  the tutorials' two overrides are gone; the mini menu's in-place redraw calls `StartOver`, which
  also clears the action position remembered on the pooled buttons. There were two conditionals,
  not three: settlement and defence `KeepStateOnPop` are constant `true` again, and their token is
  now the menu's own opening (`OpeningOf`, `_async`) instead of the map entity, so the same town
  reopened also starts at the top while Draft and Upgrade, which do not touch `_async`, still
  return to their button. `CombatScreen`'s `ScreenClosed` is deleted (a new battle is a new
  installer, so the slot's change drops it). Two things the plan did not foresee: the map opts
  out (`ForgetsStateOnNewSubject` false), because a manual battle reloads the adventure scene and
  the map's installer with it for the same game, and the old build kept the map's cursor across
  it; and a cast screen's slot now tells a language rebuild from a new subject - `SubjectSlot`
  is passed the language even when it does not key on it, and a menu object replaced on the call
  the language moved, with the token unchanged, is `LanguageChanged` (the Phase 2 finding).
  Verified on the `test` save, each finding reproduced on the old build first: Crowpoint closed
  from its Draft page, Hazelpoint opened on Draft before and on the portrait after; the same town
  closed from Upgrade and reopened, the portrait; Draft and Back, Upgrade and Back, still on their
  buttons, and the defence menu's Draft and Back on Draft; the defence menu with the cursor on the
  garrison, closed, the other town's opened on its landing; the hire menu shown again over itself
  with the cursor on Defence: before silent and kept, after the selected wielder read; the troop
  overview hidden and shown in one eval with the cursor on a troop row: before on another town's
  row through the pooled entry, after on the first town; a hint over a hint and a custom message
  over a custom message with the cursor on a button: before on the button, after on the new body;
  the mini menu redrawn from a quarry (cursor on Sell) to the lumbermill: Tab before on Sell,
  after on Upgrade; a tutorial replaced in place with the cursor on OK, on the new body. German
  and back with the cursor moved on the hire menu, the troop overview, the settlement landing, the
  Draft page and the hint (a cast screen: a new adapter each switch, cursor kept, only the focused
  row's live parts re-spoken). Two manual battles and a quick battle: the map's cursor on the
  second army row before and after each, as on the old build; the second battle opened on the
  board although the first ended on the attacker's portrait. Hot reload with the defence menu and
  the settlement open: tree identical but for the cursor back on the landing (Phase 2's finding);
  no exception logged. Settlement build 0.13 ms; `ScreenManager.Tick` 0.53-0.86 ms on the town.
  Not verified: a defence menu closed from its Draft page (its landing IS Draft, so the two
  outcomes read the same), the platform user menu, a language switch over the story text and the
  troop management pages' other hosts.

**Phase 5 — menu scenes and lobby.** Language ON; delete the per-site language guards in the
lobby, campaign and community-maps adapters.
  Done (community maps) 2026-12-11: the six community-maps screens, language ON. Their source
  answers null while the browser is shut, so each browser opening already got new adapters, and
  that is unchanged. Presence OFF for home and collection (the adapter keeps the selected row or
  item whose actions it offers while the page is hidden under another), search results (built
  when the browser opens, long before its panel is drawn, and already re-reads its texts per
  showing) and the modal (the source answers null between popups; the authentication flow walks
  panels under one object). Presence ON for details (one panel for every map, closed between two
  maps, which is also why it has no token) and the search filter. No tokens. Deleted:
  `SyncLabelLanguage` and `_labelLanguage` on the home, collection, details, search filter and
  search results adapters (`4b51e1c1`, `8541041b`'s filter title); the home row-label miss
  re-probe is kept. Verified: trees identical to the old build's on the modal, home, collection,
  search results, filter and details; German and back with the cursor moved on each of the six
  (new adapter each switch, cursor kept, mod-authored words follow); two maps' details in turn (the
  second's tree, arrival on the title); the browser closed and reopened (new adapters, home tree
  identical); hot reload over home, collection, search results and filter, trees identical, no
  exception logged. `Adapt`: home 1.27 ms mean (2.36 first; once per browser opening and language),
  collection 0.67, details 0.36, filter, results and modal under 0.01; builds: filter 0.69-0.95 ms,
  home 0.55-0.61, results 0.51, others under 0.21. Found, the game's: the browser's text does not
  come back from another language to the one the game started in, because
  `LavapotionModIOTranslationManager.ForceChangeLanguage` never sets `Language`, so
  `TranslationManager.ChangeLanguage` answers "already set"; mod.io's words the adapters read then
  stay in the other language until the game restarts.
  Done (lobby) 2026-12-11: the nine lobby screens (map type, map select, challenge maps, random
  layout, players, game settings, player settings, icon dropdown, invite providers), presence and
  language ON, no tokens. The pages are fields of one `LobbyNavigation` for the lobby scene and are
  shown again on every way back, so presence gives one adapter per showing; nothing on them is
  shown for another subject without being left first (another map is chosen on the pages before
  the lobby page; the game settings and player settings popups and the one icon dropdown every
  row opens are each closed before the button under their blocker can open them again), and the
  lists and selections are read from the game every frame. Deleted: `SyncLabelLanguage` and
  `_labelLanguage` on the map select page and its row, the challenge map row and the players page
  (`4b51e1c1`). Verified: trees identical to the old build's on every reachable page (the lobby
  and game settings differing only in the random AI name and seed a new lobby draws, the map list
  by a community map mod.io had installed meanwhile); German and back with the cursor moved on
  each (new adapter, cursor kept, the row buttons' names, filter captions and win conditions in
  German); two subjects on the icon dropdown (starting wielder, then the AI difficulty: its tree,
  arrival on the selected entry) and on player settings (the hotseat lobby's two teams); hot
  reload over each, trees identical, no exception logged. Not reachable: invite providers (one
  invite provider here, so the game never draws the list). `Adapt` under 0.003 ms mean on every
  page; builds under 0.2 ms except the map list, 0.85-0.9 ms (58 maps, build path unchanged).
  Found, not this plan's: the player settings popup for the hotseat lobby's second team says
  "Neurrone" where its row says "Neurrone (1)" (the team's stored name, not the drawn one).
  Done (campaigns) 2026-12-11: the campaign menu, tale select, community campaigns and the
  campaign map page, presence and language ON, no tokens: each is a scene of its own, loaded for
  each visit (the campaign menu and the map page were new objects on the second visit) and for
  each campaign or tale the map page opens for, and every list is read from the game each frame.
  Deleted: the campaign menu's fallback labels resolved when read (`4b51e1c1`); they are words
  again, taken when the adapter is built. Verified: trees identical to the old build's on all four
  and on two campaigns' and two tales' map pages; German and back with the cursor moved on each
  (new adapter, cursor kept, labels follow); hot reload over each, trees identical, no exception
  logged. `Adapt` under 0.03 ms mean; builds: tale select 0.20-0.46 ms, campaign menu 0.16-0.42,
  community campaigns 0.05-0.22, map page 0.04. Found, the game's: after a language switch the
  shared header's Back button reads "Main Menu" on the tale select and map pages (its localizer
  redraws its key's text). Found, not this plan's: the community campaigns' cards vanish from the
  page after a language switch, on the old build too: the game destroys and repopulates them
  (`CustomCampaignSelectMenuBehavior.HandleLanguageChanged`), and `CustomCampaignSelectAdapter`'s
  entry list is keyed on the child and active counts, which the new cards match, so it keeps the
  destroyed ones; it needs an identity in its key.
  Done (main menu) 2026-12-11: the main menu, the changelog and the switch version popup,
  presence and language ON, no tokens: each shows the same thing on every opening, read from the
  game each frame. The main menu stays present under the changelog and the popup, so closing
  either keeps its adapter. Nothing to delete: none of the three had a language guard. Verified:
  trees identical to the old build's; German and back with the cursor moved on each (new
  adapter, cursor kept, labels follow); hot reload over each, trees identical; the popup closed
  and reopened (new adapter, cursor back on its button); no exception logged. `Adapt` under
  0.01 ms mean (first under 0.14 ms); builds: main menu 0.06-0.09 ms, changelog 0.62-0.86 (155
  lines), popup 0.02.
  Done (online and statistics) 2026-12-11: the game list, its host popup and player
  statistics, presence and language ON, no tokens: the list and statistics pages are scenes of
  their own, loaded per visit; the host popup is drawn by the list's menu object, which stays
  the same, and asks for the same thing every time. Nothing to delete. Verified: trees identical
  to the old build's (the host popup's default game name is random); German and back with the
  cursor moved on each; hot reload over each; the host popup and statistics closed and reopened
  (new adapter each, cursor back on Host Game); no exception logged. `Adapt` under 0.003 ms mean
  (first under 0.48 ms); builds: game list 0.05-0.07 ms, host popup 0.05-0.16, statistics
  0.22-0.67. Not verified: joining or hosting a game (the lobby's online side, the join-by-code
  dialog), which needs a second player.
  Done (AGENTS.md) 2026-12-11: the "Per-menu state lives on the adapter" paragraph replaced by
  the final text from Phase 0, adjusted for what Phases 1-4 built: presence, language and the
  subject token are per-screen opt-ins on `LiveScreen`, a new subject drops the navigator's kept
  state (the adventure map opts out), a new language keeps the cursor; the sentences on screen
  fields, `Dispose` and hook-dropped caches kept.
  Fixed 2026-12-11: closing the community-maps browser left the main menu's cursor on Continue.
  Not presence: the browser is a scene of its own (`MainMenuSceneLoader.LoadLegacyScene`), so the
  main menu is unloaded and a new menu object is loaded when it closes, and the old menu's cursor
  was dropped twice, by the pop (`KeepStateOnPop` false) and by Phase 4's `SubjectChanged`. v1.0.2
  and the build before Phase 4 did the same. `MainMenuScreen` now keeps its cursor across the pop and
  the new menu only when the cursor kept for it stands on Community Maps (read through the new
  `GraphNavigator.KeptFocus`); a lobby, the campaign page or a game still brings the next menu back
  at the top, as before. Verified: browser closed onto Community Maps (also in German), the mod.io
  failure dialog's Cancel, Options, changelog and version popup back on their buttons, campaigns and
  lobby back on Continue, language switch keeps the cursor, hot reload trees identical but the cursor
  (a reload over the browser lands on Continue, nothing kept); no exception logged; build 0.08 ms.
  Fixed 2026-12-12: the community campaigns' cards vanishing after a language switch (found above).
  `CustomCampaignSelectAdapter`'s content key now also hashes the content container's children's
  instance ids, read in the walk it already made, so the repopulation's new cards rebuild the list.
  Reproduced on the old build (German to English: three cards drawn, none in the tree); fixed
  build: German and back four times, cards present and read each time, the cursor kept on its card
  with only the live status re-spoken (once, on the first switch, it fell to Find More while the
  page repopulated, as the old build always did), trees identical to the old build's but the
  cursor, hot reload identical, no exception logged; build 0.18-0.42 ms.

**Phase 6 — the lint**, then remove this file's "What gets deleted" rows as they land.
  Done (lint) 2026-12-11: `tests/Lint/SubjectTokenLintTests.cs`, armed, `subject-tokens.allow`
  empty. Unlike the other lints it reads the compiled mod, not its text, because the rule is
  transitive and a call graph guessed from member names is the collision list
  `HookCalledMemberLintTests` describes. The roots are every `SubjectToken` override of
  `LiveScreen` and every `subject` function handed to an `AdaptedSource` (the last constructor
  argument: the method under the last `Func<T, object>` built before the `newobj`); a third test
  checks both counts against the sources (22 overrides, 10 subject functions), so a root the IL
  scan misses fails rather than going unwalked. From each root it follows every call, method
  group and lambda into the mod (a virtual or interface call follows every mod override), and a
  site is any reference to a member marked `[HookWritable]` (method, property or field) or to a
  static field of a type declared under `patches/`, named by the root's file and the chain that
  reached it. Bodies are read with Mono.Cecil (BepInEx's copy, now referenced by the tests):
  reflection's `GetMethodBody` loads every local's type, and the game's `ITooltipable` has a
  default interface method .NET Framework refuses, which made six of the mod's bodies unreadable.
  Every root today reaches its adapter's static `OpeningOf`/`EntityOf`/`MapOf`/`ResultOf`/
  `CurrentTutorialOf`/`TargetTeamOf` and `Reflect.Get`, nothing else. Proved to bite with two
  temporary breaks, both reported: `ClearAttackPreviewCaptures` called from
  `TutorialSimpleAdapter.CurrentTutorialOf` (transitive, `[HookWritable]`) and a static added to a
  `patches/` class read from `TutorialSlideshowScreen.SubjectToken`.
  Done (deletions) 2026-12-11: the codex's article-list language key (`_articleLanguage`,
  `4b51e1c1`) is deleted; `CodexScreen`'s slot has built one adapter per language since Phase 2.
  No other per-site guard is left on a screen whose slot tracks language: the map's and combat's
  (`AdventureMapAdapter`, `CombatAdapter.Inspect`, `AdventureMapScreen`) stay, because neither
  screen tracks language, and so do `SlotSnapshot`, `ContainerMemo` and `TroopHudRows`' shared
  caption (not a screen's adapter). The table above is down to the rows that have not landed:
  the placement grid's snapshot and carry release (the placement state is not in the
  pre-battle token, batch 1), the community-maps home re-probe (a KEEP), and the language guards
  just named. Removed as landed, each checked against the code: the pre-battle `GetMap()`
  invalidation, the overviews' `SyncOpening`, the post-battle result and language keys, the
  hostile join and options `IsPresent` resets, the spellbook's header key, the tutorials'
  `_lastTutorial`, the settlement, defence and combat kept-state fixes. Verified from the main
  menu: the codex's tree on an open Wielders article identical to the old build's (both read
  after the article finished drawing); German and back with the cursor moved, on the Wielders
  and Tutorials tabs (new adapter each switch, cursor kept, the Tutorials tab's section labels
  in German: "Hüter", "Schlacht", "Städte und Siedlungen"; the article titles stay English
  because the game does not redraw them, as `/gui/unity` shows); hot reload with it open, tree
  identical but for the cursor back on the tab row (Phase 2's finding); no exception logged.
  Build 0.36-0.39 ms.

**Phase 7 — state outside adapters: one context, one rule** (added 2026-12-10, owner-approved,
from a read-only survey of every piece of state the mod keeps outside adapters). The goal is a
foundation for multiplayer where stale state is hard to add by accident.

*The context*, read from the game once per frame by `SocAccessMod` and compared by value:
- **game identity**: today read three different ways (the facade, checked lazily at
  `SocAccessMod.cs:352`; a weak reference of its own in `StoryCameraFocusPatches.cs:39`; the
  bookmark file hash). One reading, used by all of them;
- **team in control** (`Teams.LocalTeamInControlId`): today read by two private watchers
  (`AdventureMapEventListener.SyncDiscoveryTeam`, `AdventureMapGrid.SyncBeaconTeam`) and not
  at all for the carry, the notifications buffer, the cursor or the HUD;
- **battle identity and local side**: the battle is the installer today (`CombatScreen.cs:138`)
  and only `IsLocalTurn` exists; nothing says whether the battle HAS a local side, which a
  spectated battle (multiplayer B5) does not.

*The stores*: `PlayerScope<T>` (one `T` per game and team) and `BattleScope<T>` (one per
battle), owned by `SocAccessMod` with a `Reset()` step in `Stop`, in memory only. Entries for a
game are dropped when the game identity changes.

*The slot*: `SubjectSlot`'s key gains the context, so a hand-over rebuilds every adapter that
describes the player's own things.

*The rule*: anything kept longer than one frame is an adapter field, lives in `PlayerScope` or
`BattleScope`, or names the context it belongs to and compares it against the current context
every time it is read. Private watchers are replaced by the context.

*The lint*: a mutable static field, or a mutable field on a screen or on a singleton the mod
owns, fails the tests unless it is marked `[Scoped(...)]` (naming the context it is keyed on) or
`[ModOwned("reason")]` (deliberately the person's own: settings, keybinds, custom scanner
slots, bookmarks on disk). Exceptions are reported to the owner, like the existing lints.

*What moves* (survey ratings: b = correct only through a one-off check, c = likely stale today):

| State | Where | Rating | Goes to |
|---|---|---|---|
| Troop carry | `GraphNavigator.cs:73`, released only when its owner screen leaves the stack | c | keyed on the context: a hand-over or a forced turn end on the map releases it (today it survives, keeps saying "drop target", and the next Enter can move a same-named troop of the next player's via the label check at `TroopHudRows.cs:609`) |
| Map-notifications review buffer | `SocAccessMod.cs:354,373` | c | `PlayerScope` |
| Cursor, scanner position, "last spoken" review buffer | grid, navigator | c | `PlayerScope` (owner decisions in `multiplayer-plan.md`) |
| `AttackPreviewTroopIds`, `AttackPreviewAdditionalTexts` | static, `CombatAdapter.AttackPreview.cs:75,101` | c | `BattleScope` (today cleared only in `Stop`, so they grow across battles and a pooled preview keeps its last text) |
| `CombatEventNarrator` statics, combat-events buffer | `CombatEventNarrator.cs:35-42`, `CombatScreen.cs:149` | b | `BattleScope` |
| Revealed registry | `AdventureMapRevealedRegistry.cs:55` | b | `PlayerScope` |
| Discovery baseline | `AdventureMapEventListener.cs:47,479` | b | `PlayerScope`; its team watcher goes |
| Beacons and arming | `AdventureMapGrid.cs:55,771`, `AdventureBeaconArming` | b | `PlayerScope`; its team watcher goes |
| Teleport flag, sweep cancel | `AdventureMapScreen.cs:150,219` | b | adapter fields or keyed on the context |
| Story-camera dedupe | `StoryCameraFocusPatches.cs:39` | b | the context's game identity |

Done (foundation: context and stores) 2026-12-11. `scopes/GameContext.cs` is the context, read
at the top of every frame by `SocAccessMod.ReadContext` through `adapters/GameContextReader.cs`
before any screen ticks, and compared by value (`With` answers the same instance when nothing
moved; the game-and-team `PlayerKey` stays one object across a battle). One reading of the game:
the adventure scene's installer, else the battle's, resolves the game's `IGame` from its container
once per installer and takes `client.Context`'s `IClientAdventureFacade`, so a manual battle,
which unloads the adventure scene, reads the same facade as the map (verified in-game: the same
object before, during and after a manual battle). Team: `Teams.LocalTeamInControlId`. Battle: the
battle scene's installer; local side: the battle facade's `Teams.LocalTeamIdInControl`, -1 for a
battle with no local side (spectated). No game readable (main menu, loading, the frames between
scenes) is `GameContext.None`'s null game and is never taken as a change of game. Moved onto it:
the revealed registry's game check (`SocAccessMod.AdventureRevealedRegistry` now reads the
context; `AdventureMapAdapter.AdventureGame` is deleted). Left for the moves: the story-camera
weak reference (its own row) and the bookmark identity, which is the persistent, on-disk name of
the game the context names, not a second reading of which game is running. Stores:
`PlayerScope<T>` (one `T` per game and team, created on first ask, every entry dropped and
disposed when the context names another game, nothing dropped for no game, the game held weakly)
and `BattleScope<T>` (one per battle, dropped when the battle ends or another begins), owned
through `ContextScopes` (one store per entry type, told every new context, `Reset` in
`SocAccessMod.Stop`), reached by `SocAccessMod.ForPlayer<T>()` / `ForBattle<T>()`. Tests:
`GameContextTests`, `PlayerScopeTests`, `BattleScopeTests`. The context read costs 0.0001 ms
(2,000 reads timed on the map; the scene key the two sources compare is computed once per frame
for every source).

Done (foundation: the slot) 2026-12-11. `SubjectSlot.Sync` takes the part of the context the
adapter describes as a key of its own, compared with `Equals`; a change is `SubjectChanged`, so
`LiveScreen.StartOver` says the name while focused and drops the navigator's kept state, as for
any new subject (Phase 4). `LiveScreen.TracksPlayer` (off by default, asked every frame) and
`AdaptedSource`'s `trackPlayer` pass `GameContext.Player`, the game and the team in control.
The rule: a screen keys on the player when its adapter describes the team in control's own
things - its kingdom, towns, wielders, armies, and what it can do with an entity - which a
hot-seat hand-over makes another player's. On: the player menu and its gift-town and
send-resource popups, the two kingdom overviews, settlement, defence, the draft and upgrade pages
(on their three host sources, the screens' `Adapt` being a cast), rally point, build, research,
marketplace, artifact market, trading, hire, wielder sheet, spellbook, level-up, claim, mini menu,
move-troop popup, world choice and confirm, hostile join. Off: the map (its adapter is rebuilt by
a manual battle for the same game, and its per-player state - cursor, scanner, beacons,
discovery, revealed list - moves into `PlayerScope`, where a hand-over switches it and handing
back returns it; a rebuild would lose it), combat (its battle is its menu object already, and the
local side changes with every acting troop in a two-human battle), the pre-battle page (both sides
place on one page in hot-seat; batch 1's placement-state watch handles the switch), the
post-battle and post-adventure pages (one battle or one ended game), story text, dialogue, random
event, message dialogs and tutorials (the story's, not the player's), the project menus, menu
scenes and lobby (the person's, no game). The main menu's kept focus across the community-maps
browser is untouched (no game, so no player key). In single-player the team in control never
moves, so nothing is rebuilt that was not before: the wielder sheet's and the map's trees are
identical to the old build's (old and new DLL swapped by hot reload over the same state, no
exception logged). Test: `SubjectSlotTests.AnotherContextRebuildsAsASubjectChangeAndAnEqualOneKeeps`.
NOT verified: a hand-over (hot-seat is not reachable from the dev server; `multiplayer-plan.md` A3).

Done (foundation: rule and lint) 2026-12-11. The rule is in AGENTS.md, Screen Resolution, after
the adapter-lifetime paragraph. `tests/Lint/StateLintTests.cs` reads the compiled mod: every
static field, and every instance field of `SocAccessMod`, of a mod class it holds and of every
screen, that is written outside a constructor, or holds a collection or mod object written
outside one, is marked `[Scoped(ContextPart...)]` or `[ModOwned("...")]` (`scopes/StateMarks.cs`;
`ContextPart.Subject` names what a slot's key names, or a game object compared on every read; a
mark on a type covers its fields and every readonly field holding one) or is on
`tests/Lint/kept-state.allow`, kinded by the move that removes it: carry (1), notifications (2,
`MainMenuArrival._wasAtMainMenu` and `ReviewBufferManager._buffers`, the latter also last-spoken),
cursor (12: the navigator's `_states`/`_state`, the map screen's grid and tile/tooltip memos, the
grid also scanner and beacons), teleport (1), revealed (3), attack-preview (2), narrator (9),
beacons (1), story-camera (2), and engine (19, the copied `ui/graph/` statics, which are the
engine's and re-synced, not edited). 52 entries, none outside the plan's moves. Not on the list
because the lint cannot see them: the discovery and scanner state live in objects the map
screen's adapter and grid hold (`AdventureMapEventListener`, the scanner's cursor in
`AdventureMapGrid`), reached through the allow-listed `_grid`, not as fields of a holder; the
moves find them by name. 151 marks are in place, 40 of them on a type: settings, keybinds, bookmarks, the
mod's plumbing, reflection handles, log-once flags, said-text baselines and cursor intents
`ModOwned`; combat's grid, troop-cycle and tooltip memos `Scoped(Battle)`; slots, sources, node
memos, the pre-battle grid and `NativeTooltipUtility.LongByComponent` `Scoped(Subject)`.
`ScreenStateLintTests` steps over an attribute line when it looks for a field's comment. Proved
to bite: an unmarked static int, static list and instance int on `MainMenuScreen` failed it,
reverted. In-game on the `test` save with the final build: a turn ended (round 20 to 21; the
team in control stayed 0 through the AI turns), a quick battle redone as a manual battle (the
context read the battle and side 0; a `ForBattle` entry kept through the battle and was gone
after it, a `ForPlayer` entry kept), the save loaded again (a new game identity; the `ForPlayer`
entry gone). The map, pre-battle, both post-battle and combat trees were identical between the
old and new DLLs swapped by hot reload over the same state, on the map and in the battle; no
exception logged. The context read costs 0.0001 ms on the map and 0.00025 ms in a battle.

Done (move: attack-preview) 2026-12-12. The two captures the attack-preview hooks write (the
extra sentence, the troop a preview is drawn over) are one `CombatAdapter.AttackPreviewCaptures`
entry in a `BattleScope`, marked `[Scoped(Battle)]`, reached through `ForBattle`; the three
`[HookWritable]` hook methods stay the patch's only surface and drop a capture outside a battle.
`CombatAdapter.Reset` keeps only the hover owner. Allow list 52 to 50. In-game on the `test` save:
the combat tree with an attack preview on the cursor (archers on an enemy stack: damage, kills,
the game's sentence) was identical between the old and new DLLs swapped by hot reload in the
battle; the old build held its one capture past the battle's end, the new one had no entry once
the battle was over; a quick battle, then the same fight redone as a manual battle, started with
no captures, and hovering its enemy stacks left none behind; no exception logged. Combat build
0.19 ms. Not player-facing: the game's previews are destroyed with the battle scene and a hidden
preview already let go of its captures, so the old statics only grew.

Done (move: narrator) 2026-12-12. `CombatEventNarrator`'s nine statics (the planner, the
suppressed native notifications, the turn troop, the flush schedule and its generation, the
ability batch, the wielder-essence capture, and the adapter it reads) are one
`CombatEventNarrator.Narration` entry in a `BattleScope`, marked `[Scoped(Battle)]`. The narrator
is still a static class of methods; each entry point takes the battle's entry once and does
nothing outside a battle. The batch wait remembers the entry it was started for and gives up when
the battle's entry is another. `EndNarration` now puts to rest only the narration whose adapter it
is given (it used to reset whichever battle was current), and `CombatEventNarrator.Reset` and
`CombatPatches.Reset` are gone: `Stop` resets the stores. The combat-events review buffer is the
battle's own `BattleCombatEvents` entry: `ReviewBufferManager` is built with a getter for it,
keeps the visible kinds itself and applies them to whichever battle's buffer it is handed, and
without the getter (the tests) keeps its own buffer as before; `CombatScreen.Adapt` no longer
empties it. Allow list 50 to 41. In-game on the `test` save: the combat tree was identical
between the old and new DLLs swapped by hot reload in a battle; after the reload the moves,
turns, attacks, retaliation, essence and kills were narrated as in the battle before it and the
events buffer reviewed them; when the battle ended both entries were gone; the next manual battle
started with no suppressed notifications, nothing pending, its own adapter and an empty events
buffer ("Events. Buffer empty"), and its first move was buffered; no exception logged. Combat
build 0.22 ms; the per-frame visibility pass 0.00025 ms. Not player-facing.

Done (recheck: combat troop cycles) 2026-12-12. `CombatScreen`'s local and enemy troop cycles
stay `[Scoped(Battle)]`, unchanged but for a comment saying why: the side that is "local" in a
two-human battle is the game's `LocalTeamIdInControl`, which answers the current team when both
are local, so it changes only with the acting troop; both cycles' anchors are reset whenever the
acting troop changes, the lists they walk are read from the game on every key against that side,
and they are empty unless it is a local turn. An anchor set on one side's turn can therefore never
be used on the other's, and keying them on the context's side would add nothing. In-game: two
presses of next acting troop went to the archers then the rangers; after a move and the enemy's
turns, the next press started again at the first troop (the archers, now acting) rather than
after the rangers. NOT verified in a two-human battle (`multiplayer-plan.md` A3).

Done (move: carry) 2026-12-12. The context gains the turn: `GameContext.Turn` is the game's
`Teams.CurrentTurn`, read with the team, which moves on at every team's turn end, forced or not,
and so at every hand-over; `IsSameTurn` compares game, team and turn, and `ContextPart.Turn` names
it. `GraphNavigator._carry` is marked `[Scoped(Turn)]`: the navigator keeps the context the carry
was picked up in (`_carryContext`, following the context while nothing is carried) and, every
frame, drops the carry silently, as a page change does, when the context names another game, team
or turn; a frame with no game readable is not a change. The page rule is unchanged (a menu opened
over the owner keeps the carry). Allow list 41 to 40. Test:
`GameContextTests.AnotherTurnIsAnotherTurnOfTheSamePlayer`. In-game on the `test` save: Footmen
picked up on the map's troop bar, the End Turn button pressed with the carry live (the game's
"Unused Movement" popup opened over the map and the carry was kept under it), Confirm: the popup
closed, the turn ran 100 to 105 (round 21 to 22), the carry was gone and the troop bar read
"draggable" again where the old build kept "drop target" on every slot (round 20 to 21, checked
first); the map tree with the troop bar focused was identical between the old and new DLLs swapped
by hot reload; no exception logged. Player-facing: changelog V1.1. NOT verified: a hand-over
(`multiplayer-plan.md` A3).

Done (move: notifications and revealed registry) 2026-12-12, one commit because the registry's
game check was what emptied the notifications. The map-notifications review buffer is the
player's `PlayerNotifications` entry (`[Scoped(Player)]`), which `ReviewBufferManager` reads
through a second getter as it reads the battle's events (without one, in the tests, it keeps its
own); where no game is readable there is none to show or append to. The revealed registry is
itself the `PlayerScope` entry (`AdventureMapRevealedRegistry`, `[Scoped(Player)]`): its own
per-team partition is gone, and the adapter and its event listener take a getter and ask for the
team in control's list at every read and write, so a hand-over moves to the incoming player's
list without a rebuild. `AdventureMapScannerState`, `SocAccessMod.AdventureRevealedRegistry` and
`MainMenuArrival` are deleted: another game drops both entries (the store's game check), and the
main menu, where no game is readable, reaches neither. Allow list 40 to 36. Test:
`ScannerSnapshotTests.TheRevealedListIsThePlayersOwnForOneGame` (the four scanner-state tests went
with the class). In-game on the `test` save: a rally point spawned beside the wielder was
announced "Revealed Rally point", was the one entry of the player's list, read in the scanner's
Exploration > Revealed, and was the notifications buffer's one line through Next buffer
("Notifications. Revealed Rally point"); after the save was loaded again (a new game identity)
the player's list and notifications were empty and the store held one player; hot reload on the
map, no exception logged. Player-facing (hot-seat): changelog V1.1. NOT verified: a hand-over
(`multiplayer-plan.md` A3).

Done (move: discovery baseline) 2026-12-12. What the map's event listener remembered of what has
been found (the known entities and what each one's name is made of, which other wielders are
seen and which were announced, the finds and departures not yet spoken, the exploration length
and the sweep key) is the player's `AdventureMapEventListener.DiscoveryMemory` entry
(`[Scoped(Player)]`), asked of the store once a frame. Its team watcher (`SyncDiscoveryTeam`,
`_discoveryTeamId`) is gone: a player whose memory has no baseline yet gets one taken from their
own fog on the next update or event, so the incoming player's view is not news and handing back
finds the first player's memory as they left it. `Attach` still empties and retakes the memory of
whoever holds the map, as before, so a story or a battle that revealed something while the map was
off the stack stays silent; `Detach` leaves the player's memory alone. Not allow-listed (the lint
cannot see into the adapter's listener). In-game on the `test` save: after a hot reload on the map
nothing was announced (the baseline: 89 known entities), a rally point spawned beside the wielder
was announced "Revealed Rally point" and entered the revealed list; no exception logged. Not
player-facing in single-player. NOT verified: a hand-over (`multiplayer-plan.md` A3).

Done (move: cursor, scanner, last spoken) 2026-12-12, per owner decisions 1 and 2 in
`multiplayer-plan.md`. The map's tile cursor is the player's `PlayerMapCursor` entry
(`ui/AdventureMapGrid.cs`, `[Scoped(Player)]`, disposable): the grid - the cursor's tile, the
scanner's position, the jump anchor, the look-around radius, the beacons sounding - and the adapter
it was built over, rebuilt over a new adapter as before. `AdventureMapScreen.Grid()` asks the store
for it and compares it with the grid it last used (`_liveGrid`): another player's falls silent (not
destroyed, so it sounds again on that player's turn) and the tile and tooltip memos are dropped,
which is how those memos stay the player's (`[Scoped(Player)]`). A frame with no player readable
uses a cursor of the screen's own, keyed on the adapter. The navigator keeps the map's cursor per
player: `GraphScreen.KeepsStatePerPlayer` (the map only) puts its `GraphState` in the player's
`PlayerGraphStates` entry, and `StateFollowedThePlayer` re-attaches the navigator to the incoming
player's (or a fresh) state when the entry changes under the focused map, reading the arrival as
any arrival is read; every other screen's state stays in `_states`, now `[Scoped(Subject)]` with
`_state`, since those screens either describe no player or track the player through their slot and
start over (Phase 7 foundation). The "last spoken" (UI) review buffer is the player's
`PlayerLastSpoken` entry while a game is readable and the manager's own otherwise
(`ReviewBufferManager._buffers` is `ModOwned` for that and the tests); the navigator's buffer memo
also remembers the buffer it filled, so a switch refills it from the focused control. Allow list
36 to 23 (`screen-state.allow`: `_grid`, `_gridAdapter` replaced by `_liveGrid`). In-game on the
`test` save: the map tree with the cursor walked three tiles and the scanner moved one category,
and with the troop bar focused, was identical between the old and new DLLs swapped by hot reload;
the player's cursor read (51, 23), the UI buffer was the player's and reviewed the tile; a hot
reload landed on the map; a save loaded with the troop bar focused now lands on the map (the old
build kept the troop bar focused across the load, from the previous game); no exception logged.
Map build 0.22 ms, the navigator's per-frame update 0.04 ms. Player-facing: changelog V1.1 (the
load). NOT verified: a hand-over (`multiplayer-plan.md` A3); a manual battle is in the closing run.

Done (move: beacons) 2026-12-12, per owner decision 4 in `multiplayer-plan.md`. The beacons
themselves sound from the player's own grid (`PlayerMapCursor`, the cursor move), which the screen
silences, not destroys, when another player's grid is in use, so a player's beacons fall silent at
a hand-over and sound again on their next turn. The arming that outlives a grid (a manual battle
rebuilds it) is the player's `AdventureBeaconArming` entry (`[Scoped(Player)]`, a set of slots;
the static dictionary keyed on the bookmark file name, and its `Stop` step, are gone). The team
watcher (`SyncBeaconTeam`, `_beaconTeamId`) is gone; the screen's update asks for the grid every
frame, which is what switches players. Allow list 23 to 22. In-game on the `test` save: bookmark 1
saved beside the wielder and its beacon turned on; through a manual battle (ended by the enemy
side surrendering) the map came back with a new adapter and grid and beacon 1 sounding again, the
arming and the cursor kept; the pre-battle and post-battle trees of a quick battle were identical
between the old and new DLLs swapped by hot reload (the post-battle page compared once its
experience row had been drawn); no exception logged. A change the owner should know of: a save
loaded in the same session no longer brings beacons back. The old arming was keyed on the bookmark
file's name, which the same save loaded again shares, so the old build sounded beacon 1 again after
the load (checked); a loaded save is another game, whose store starts empty. Changelog V1.1 says
so. NOT verified: a hand-over (`multiplayer-plan.md` A3).

Done (move: teleport) 2026-12-12. `AdventureMapScreen._inTeleportMode` and its reset in `Grid()`
are replaced by `_teleportSaidFor`, the map adapter over which the mode's entry was said
(`[Scoped(Subject)]`), compared with `Live` on every read (`InTeleportMode`): a new adventure has
said nothing, without the reset that rode on the grid's rebuild (which, with a grid per player,
would also have fired at a player's first grid). The row's "sweep cancel" needed nothing more: the
sweep's own schedule is `ModOwned` audio, cancelled on every landing and on pop. Allow list 22 to
21 (`screen-state.allow`: the field renamed, still a baseline). In-game on the `test` save: a
teleport menu shown through `ShowTeleportMenu` (portal 902, two destinations) said "Pick
destination" and read the first destination; its tree was identical between the old and new DLLs
swapped by hot reload, the new build re-entering the mode after the reload as the old one does;
Cancel said "Cancelled." and put the cursor on the wielder; with the menu up, a save loaded
arrived on the map with no "Cancelled." and no forced landing; no exception logged. Map build
unchanged. Not player-facing.

Done (move: story camera and bookmark identity) 2026-12-12. `StoryCameraFocusPatches` compares
its dedupe key's game with the context's game (`GameContext.Game`) instead of the facade the hooked
camera manager or trigger hands it; both statics are marked `[Scoped(Game)]`, and the weak
reference and the `Reset` stay (the patch rule). The bookmark identity is left as it is, by
judgement: it is not kept state but the on-disk name of the game the context names, recomputed from
the running game's facade at each bookmark gesture and never cached, and since the cursor move each
player's grid loads its own file (the team is half the name), so there is nothing for it to go
stale against; caching it per player would only save a hash per keypress. Allow list 21 to 19. In-game on the `test` save:
the dedupe's publish path invoked from `/eval` with a probe target said "Camera focuses on the area
around Probe at 48, 19." once and swallowed the repeat, its game was the context's; after the save
was loaded again the same focus was said again; no exception logged. Not player-facing. No real
story trigger was run (none is reachable on demand on this save).

Done (engine marks) 2026-12-12, owner ruling of the same day (mark what is safe rather than only
report it). All 19 `engine` entries were process-wide and are marked `[ModOwned]` in place; none
held game, player or battle state, so nothing moved. The wiring `InstallWiring` puts in once per
load and `ResetWiring` clears (the carry's three action names, the announcer's position and
expansion words and part filter, the sheet's three words, the frame clock, the hint chord
renderer); `KeyGraph.GroupingAncestor`, a hook the mod never installs (only the tests do);
`GraphAnnouncer.Carry`, which points at the navigator's one carry, whose cargo is itself kept for
one turn of one player (the carry move); the announcer's four memo fields, keyed on one render's
node object (a new one every render) and on the filter and carry instances; and two never-written
constants (`AutoPositionProbe`, `NodeBuffer.None`). `kept-state.allow` is now empty (19 to 0).
DIVERGENCE FROM ENDLESS SPACE 2 ACCESS: `ui/graph/Carry.cs`, `GraphAnnouncer.cs`, `GraphSheet.cs`,
`KeyGraph.cs`, `NodeBuffer.cs` and `NodeHint.cs` each gain `using SongsOfConquestAccess.Scopes;` and
one attribute line per field above (25 lines, no code change), because the state lint reads marks
at the declaration; a re-sync from upstream must keep them or put the entries back on the list. In-game on the
`test` save after the change: the troop bar's pick-up, move and cancel read as before, the map,
combat, pre- and post-battle trees were identical to the old build's (closing run below); no
exception logged.

Done (closing run) 2026-12-12, with every move and the engine marks in: on the `test` save the map
tree, a manual battle's combat tree, and a quick battle's pre- and post-battle trees were identical
between the old (pre-move) and new DLLs swapped by hot reload; after the manual battle (ended by
the enemy side surrendering) the player's cursor, beacon arming, revealed list and notifications
were kept; a turn ended (turn 95 to 100) kept the cursor, the revealed list, the notifications and
the discovery baseline; loaded saves started every player store empty; no exception logged.
Timings, new against old: map build 0.21 ms against 0.22 ms, the whole mod frame on the map 0.21 ms
against 0.19-0.21 ms, combat build 0.20 ms, the navigator's update 0.04 ms. **Phase 7 is complete**
for single-player: every move in the table is done and `kept-state.allow` is empty. What remains is
`multiplayer-plan.md` A3, the hot-seat runs (hand-over, hand-back, a forced turn end), none of
which the dev server can reach.

Effort estimated at three to four days: the context, stores and lint about one; the moves about
one and a half; in-game runs the rest. Each move is its own commit with its in-game check.

Acceptance, in-game: single-player regression on every moved item (a turn, a quick and a manual
battle, a loaded save, trees identical); a carry started on the map's troop bar is released by
a forced menu close and by a turn change; two battles in a row leave no preview text or
narrator state behind. The hot-seat runs of these items are `multiplayer-plan.md` A3.

## Verification, every phase

1. `dotnet test` and the localization validator.
2. Spoken-tree diff per touched screen, before and after.
3. Hot reload with the touched screen open: `modAssemblyName` increments, stack and tree
   identical, no exception in `/log`. (A `POST /reload` needs `-d ""`; without a body the server
   answers 411 and nothing reloads.)
4. Build time per touched screen in the commit message; over 1 ms is a finding.
5. The two-subjects test where the screen has a token.

## Risks

- A presence default that is wrong for a screen nobody listed as an opt-out: the symptom is a
  cursor or a selection lost on reopen. Phase 1's no-change proof and the per-screen commits
  bound the blast radius to one screen per commit.
- Constructor cost per opening instead of per scene. Measured in Phase 0 before anything moves.
- A token that does not move when the subject does is the same bug in a new place. The
  two-subjects test per screen is what catches it; the lint cannot.
- Every claim about which game objects are reused comes from the decompiled source plus one
  in-game session (2026-09-18: pre-battle page reuse, facade identity across a manual battle and
  a loaded save, overview per-opening token). The rest is unverified until its phase runs.

## Out of scope

Hot-seat and online multiplayer (see `multiplayer-plan.md`); the copied graph engine under `soc-access/ui/graph/` (two
upstream notes from the audit: the search scope frozen for the life of a search, `ControlId`
hashing at construction); custom scanner keywords matching localized names; the persisted default
custom slot names (owner decision: leave).
