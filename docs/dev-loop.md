# Dev loop: build, reload, verify

This file is only the loop: the dev server, the REPL, and the screen-agnostic verification
patterns. Screen-specific knowledge lives with the screen (`soc-access/screens/README.md`).
The design and its reasons are in the reference mod's `docs/generic/dev-server.md` and
`docs/generic/hot-reload.md` (`../endless-space-2-access`); this repo's copies of the source
are `soc-access/loader/` (loader side) and `soc-access/dev/` (mod side).

## 1. Gates

Off by default for players: `devServer = true` under `[Dev]` in
`BepInEx\config\songs.of.conquest.access.cfg` turns the server on, and `muteSpeech = true`
in the same section keeps the screen reader and all sound silent while `/speech` still captures
every line; `run-game.ps1` writes both (`-NoDev`, `-NoSpeech`). `muteSpeech` is one-shot: the
loader writes it back to `false` as soon as it has read it, so it covers the launch the
script made and never the owner's next launch from Steam (a hot reload stays muted, the
loader remembers the answer). The environment variables
`SOCACCESS_NO_DEV=1`, `SOCACCESS_DEV_PORT` and `SOCACCESS_NO_SPEECH=1` do the same, but only
for a game started by hand: `SongsOfConquest.exe` hands itself to Steam, which relaunches it
without the launcher's environment, which is why the config file is the switch. The server
binds `http://127.0.0.1` only, on port `devPort` from the same `[Dev]` section (default 8772);
`SOCACCESS_DEV_PORT` overrides the key, and a value outside 1 to 65535 is logged and the
default used. `run-game.ps1 -Port N` writes `devPort` (8772 when omitted), and `wait-game.ps1
-Port N`, `crop-shot.ps1 -DevUrl` and `dump-battlefields.ps1 -DevUrl` talk to that port; this
is how a second copy of the game gets a server of its own. Read at start: a change needs a
game restart.

`maxFrameRate = N` under `[Performance]` in the same file caps the game at N frames per second
(0, the default, leaves the game alone), re-asserted every frame because the game's own
`FrameRateManager` rewrites the target rate and vertical sync whenever video settings are
applied. `resolution = WIDTHxHEIGHT` beside it forces the render size the same way (empty
leaves the game alone). Both exist for a development machine without GPU acceleration;
nothing writes them, so set them once by hand. They are read by the loader at start, so a
change needs a game restart.

The REPL needs `mcs.dll` next to the loader DLL; the build deploys it and the release ships
it too, as Endless Space 2's does (the evaluator is built on the first `/eval`, so with the
server off the file is never loaded).

On a Mac the same loop runs through `./run-game.sh` and `./wait-game.sh` (twins of the
PowerShell scripts, same arguments), the game being launched as a launchd job in the GUI
session so the system voice is the Spoken Content one; `docs/macos.md` has the setup. `POST
/key` answers a refusal there. Never select the VoiceOver speech backend from `/eval`: it starts
VoiceOver on the owner's Mac (AGENTS.md, macOS).

## 2. Route reference

Loader routes keep answering while the mod is broken or unloaded:

- `GET /loader/status`: `modLoaded`, `modAssemblyName` (`SongsOfConquest.Access-rN`, a new
  N per load attempt), `reloadCount`, `failedReloadCount`, `lastReloadError`, `staleBuild`
  (the DLL on disk is newer than the one running).
- `POST /reload`: swap in the DLL on disk on the next frame. Answers `{"ok":true}` before the
  swap runs; the swap itself takes 5 to 10 s here because Harmony patching is slow, and
  `/loader/status` reports `modLoaded:false` while the new mod is still starting. Poll it
  until `modLoaded:true` and `modAssemblyName` incremented; never rebuild in the meantime.
  A build that does not load is refused with the old mod untouched (`failedReloadCount`
  goes up, `lastReloadError` says why) and the attempt still consumes an identity number.
- `POST /eval?settle=MS&speech=0`: C# REPL, body = source. Answers `{ok, result, error,
  speech:[...]}`; the speech field holds what the code made the mod say, gathered by waiting
  for a quiet settle window (700 ms default). `speech=0` skips the wait entirely.
- `POST /wait?timeout=MS`: body = a C# boolean expression, compiled once and evaluated every
  frame until true or the timeout (capped at 60 s). Catches single-frame transients that
  polling from outside cannot see.
- `GET /gui/game?path=&depth=`: the raw Unity hierarchy as JSON.
- `GET /screenshot`: the rendered frame as PNG. Never read a full frame into an agent's
  context; crop it first (§5).
- `GET /log?since=N&grep=TEXT`: the BepInEx log ring. Without `since` only the last 100
  entries come back (`capped:true`); `grep` searches the whole ring first.
- `POST /quit`: exit the game (answers first, quits next frame).

Mod routes answer 404 while the mod is down:

- `GET /status`: `version`, `modAssemblyName` (as the mod itself sees it), `modEnabled` (false after
  `toggle_mod`; the server stays up and the screen fields are empty), `speechAvailable`,
  `muted`, `lastSpoken`, `screenStack` (bottom first, a child screen listed after the
  page it was opened on), `topScreen`, `focusedNodeId`, `focusedNodeType`, `gameObjectCount`.
- `GET /speech?since=N&wait=MS`: everything spoken since sequence N, `{entries:[{seq,text}],
  next}`; `wait` holds the answer until the next line (capped at 30 s). The ring resets on
  reload. The ready line spoken at start is captured too.
- `POST /mute`: body = `on` or `off`. On, nothing reaches the screen reader and the game's and
  the mod's sounds are silent, while `/speech` still captures every line; the player's saved
  volume is untouched, and the answer survives a hot reload. Test runs are muted: launch with
  `run-game.ps1 -NoSpeech`, which starts in this state, and turn it off when the owner asks.
- `POST /input`: body = one action key from `AccessibilityActions` (`ui_down`,
  `ui_left_click`, `ui_back`, `map_move_north`, `hex_grid_east`, ...). The action runs inside the
  input router's own frame tick through the same claim check and dispatch a key press takes,
  after the same speech stop every key press meets (the spatial voice, and the Mac system voice).
  Answers `{ok, action, outcome, speech:[...]}` with `outcome` one of `consumed`,
  `consumed (global)`, `claimed, not handled`, `unclaimed`, `no screen`, `standing down` (a text
  field has the keyboard), `mod disabled` (only `toggle_mod` answers then); an unknown key is a
  400 listing every registered action. No physical key is down during an injection, so
  anything that branches on held-key state (the release debounce in the router, the game's
  own key scans) is not exercised.
- `GET /screens`: every registered screen, one line each - key, type, layer, whether its
  `IsActive()` answers true, whether it is on the stack, whether the player is on it, and the
  last exception its predicate threw. The answer to "why is the mod not on the page I am
  looking at". Side-effect free.
- `GET /gui/graph?buffers=1&flat=1&edges=1&screen=KEY&lines=N`: the whole accessible tree of the
  focused screen (`screens/GraphScreen.cs`): one line per node in navigation order, indented by its
  depth, with `-- stop:` markers between Tab stops and `(collapsed)` on a shut group;
  `buffers=1` adds each node's review-buffer lines, `flat=1` answers one
  `label | status | buffer` line per leaf for diffing, `edges=1` adds where each arrow
  goes from every node (a wired edge, `adjust value`, `expand`, `descend to`, `collapse`,
  `ascend to`). `screen=KEY` dumps that registered screen instead, built over a throwaway state
  whether or not anyone is on it; an unknown key answers 404 listing the keys. `lines=N` raises
  the 800-line cut-off, which a few of the biggest screens overflow. Side-effect free:
  two calls answer identically, and the cursor is never moved. Grammar in §2a below.
- `POST /type`: body = characters typed into the focused graph screen's type-ahead search,
  through the same per-frame tick a keypress takes. Answers `{ok, searchText, searchActive,
  results, speech:[...]}`; 409 when no screen is focused.
- `GET /gui/unity?path=&depth=&visibleOnly=&fields=`: the game's own UI read as accessible
  meaning - the coverage baseline the mod's tree is diffed against. Per node `name`, `kind`
  (button/toggle/slider/dropdown/input/text/image/canvas/panel), `text` (markup stripped),
  `tooltip` (read without hovering), `value`, `interactable` (computed over the whole ancestor
  chain), `visible` when false, and `rect` as `[x,y,w,h]` in screen pixels with a top-left
  origin, which is what `crop-shot.ps1` crops by. Roots are every root canvas in the loaded
  scenes, topmost sorting order first; the top-level `windows` array names them all, visible or
  not, so a caller can pick a `path=`. `path=` matches a root by name, then any named transform
  under the roots (exact, then case-insensitive substring); a name nothing answers to is a 404
  carrying `windows[]`, and a match emptied by `depth=` or `visibleOnly=` says which. Decoration
  is pruned, but a node at the `depth=` frontier is kept and carries `"more": true`. `fields=`
  answers plain text instead: one line per node, two spaces of indent per level, the requested
  fields separated by ` | `. Side-effect free: it never hovers, selects or focuses anything.
- `POST /loadsave`: body = save name (empty = newest), through the game's own load menu.
  Answers `{"result":"loading '<name>'"}` once the native load button was clicked, 404 for a
  name that is not a save, 422 with the menu's details text when the game itself refuses
  the save ("Content not available", version mismatch), 409 while a load this route started
  is still running, and a retryable 503 `[not ready]` from any state that cannot start a
  load (loading screen, combat, lobby, dialog, menu not yet interactable). From a running
  session it opens the same load menu the pause menu's Load button opens, without showing
  the pause menu. Every load ends on a "press any key to
  continue" screen (`State()` says `loading`); the route keeps watching for up to five
  minutes and presses it natively, so waiting for `ingame` is enough. A game loaded some
  other way is continued with `/eval DevProbe.ContinueLoading()`. The one exception is a
  campaign save made between maps (the autosave written when a campaign map is won, such as
  a small `AutoSave_N` of a few KB): it holds no adventure map, and the game's own load opens
  the campaign map to choose the next one. The route loads it the same way and says so,
  `"lands":"campaign map"` with a `note`; wait for `menu` (top `CampaignMapSelectScreen`),
  not `ingame`.
- `POST /key?hold=MS&gap=MS&text=1`: body = a key sequence pressed as real OS key events at
  the game's window (`Return`, `Escape`, `Ctrl+I`, `Shift+Tab`, `DownArrow`; `+Name` holds
  and `-Name` releases; `text=1` types the body's characters). Unity `KeyCode` names plus
  `Ctrl`, `Shift`, `Alt`, `Enter`. The only route where a key is physically down, so the only
  way to exercise the mod's raw `InputSystem.onEvent` subscription, the release debounce, and
  the game's own handling of the same key. It raises the game window and REFUSES with 409,
  sending nothing, unless the foreground window then belongs to the game, re-checked before
  every step; 400 for a key name it does not know (the answer lists the vocabulary). It
  takes the desktop's focus while it runs, so never call it while the owner is working.

Every route declares its query parameters; an undeclared one answers 400 naming it. A
bodyless POST answers 411 before any handler runs: always send a body, even an empty one.
From Bash, `curl -s -X POST --data-raw '' http://127.0.0.1:8772/reload` works; from the
PowerShell tool use `Invoke-RestMethod -Method Post -Body ''` because `curl.exe --data-raw ''`
drops the empty argument there.

Main-thread routes answer 503 when a frame takes longer than 5 s (boot, loading, the first
Harmony pass): retry, and confirm state-changing requests through their status route rather
than assuming they failed.

## 2a. Dump grammar

Tree mode (default). A child screen is written onto the page it was opened on as
`<Page>+<Child>`:

```
screen: <ScreenType> | stack: <Bottom> > ... > <Top>
<indent>[*] <WidgetType> #<id> "<line as spoken on arrival>"
<indent>    buffer: <line 1>
<indent>    buffer: <line 2>
<indent>[ ] <MultiPositionType> #<id> (multi-position) current="<GetFocusMessage()>" key=<GetAnnouncementKey()>
```

`[*]` marks the focused widget. Hidden widgets (`IsVisible` false) are omitted; a container
with no visible children still prints, marked `(empty)`.

Flat mode (`flat=1`): one line per leaf, no indentation, no focus marker, no role word,
no position text, no context prefix:

```
<label> | <status> | <buffer lines joined " / ">
```

Labels come from `GetLabel()`, status from `GetStatus()`, buffer lines from the same
composition the UI review buffer uses (label lines, status, tooltip lines with the duplicated
heading dropped). Multi-position widgets print one flat line
`<Type> (multi-position) | <current focus message>`. The graph dump maps its node parts onto
the same three columns.

## 3. Probes (`/eval` one-liners)

`SongsOfConquestAccess.Dev.DevProbe` is compile-checked and answers JSON, never throws:

- `State()`: `{"state": menu|loading|ingame|combat|dialog|lobby|none, "top": "<Screen>"}`,
  read off the mod's own screen stack. `wait-game.ps1` polls it. `ingame` means the
  adventure map is the top screen; any screen stacked over the map (a popup, the wielder
  sheet, the load menu) answers `dialog`, and a battle answers `combat` whatever is on top.
- `Screen()`, `Stack()`: the top screen's type name; the whole stack, bottom first.
- `Saves()`: the saves the load menu would list, newest first, with `corrupt` flagged.
- `ContinueLoading()`: press "any key" on the loading-complete screen through the game's own
  `FinalizeLoadingScreen`; `continued:false` when that screen is not up.
- `TilesAround(radius)`: the tiles around the selected wielder, no fog applied, each
  `free:true` or with the `obstacle` (entity, commander or impassable terrain) that stops a
  spawned map entity from covering it.
- `MapThings(grep)`: the wielders and the owned, pillageable or recruitable structures, with id,
  team, blueprint, tile, fog state, whether the team's own side sees them, and `PILLAGED`.
- `TimeOwnVision(runs)`: the cost of the own-sight computation after a command and otherwise.

`DevFixtures` moves things through the host's server (so only in a local game or on the host):
`Walk` and `Teleport(commanderId, x, y)`, `PillageOrRepair` and `Claim(commanderId, entityId)`.

`SongsOfConquestAccess.Dev.BattlefieldDump` and `BattlefieldEditor` are the battlefield dumps
(`BattlefieldDump.All(dir)` from a loaded adventure map; the editor calls from the main menu),
driven by `dump-battlefields.ps1` at the repo root, which is the way to rerun them; the
descriptions built from the dumps come from `build-battlefields.ps1`.

`SongsOfConquestAccess.Dev.DevFixtures` is the same idea for calls that change the game to
set a test up, kept apart from the probes because a probe never writes:

- `SpawnAt(blueprint, x, y)`: spawn a map entity blueprint with its origin on a tile through
  the game's own debug route, after checking the blueprint's whole footprint (`footprint`,
  `blocked`); `accepted` is the validator's answer. Read `TilesAround` first.

REPL facts observed on this Mono (Unity 2022.3, `mcs.dll` built for net35):

- Multi-statement bodies work; top-level `var` declarations persist until the next reload.
  No `using` directives: fully qualify everything (`UnityEngine.Application.unityVersion`).
- Bare `Time` binds to `InteractiveBase.Time(Action)`; write `UnityEngine.Time`.
- `/reload` rebuilds the evaluator against the new assembly, so mod type names resolve to the
  build now running; every variable declared before the reload is gone.
- A `foreach` over a `List<T>` of a game type does not poison the session here, unlike the
  older Mono under ES2 (checked 2026-09-05 with `List<SongsOfConquest.Common.LoadGameDefinition>`;
  `1+1` still answered afterwards). Constructed generics over game types are safe to write.
- Private game members are reached with plain reflection
  (`typeof(T).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)`), which
  is how a game-owned menu is closed when the mod does not claim the key that closes it.
- The REPL cannot name an `AutoGeneratedDef` enum: pass `Enum.ToObject(parameterType, n)`
  where a game method takes one. Reusing a top-level variable name with another type in the
  same load fails with "Internal compiler error"; pick a new name.
- A game menu the mod tracks through a patch's static bookkeeping (`CommanderSheetPatches.ActiveSheets`)
  loses that record on a hot reload while the menu is open, so its close is missed until the
  next reload; close and reopen the menu after reloading over it.
- Mod types are public, as in ES2, so `/eval` can name them directly
  (`SongsOfConquestAccess.SocAccessMod.Instance.ScreenManager.Current`); a question
  asked more than once still belongs in `DevProbe` (mod side, hot-reloads), compile-checked.
- The evaluator references a FIXED list of assemblies (`CSharpEvaluator.ReferencedAssemblies`:
  the UnityEngine modules, the game's Lavapotion assemblies, Zenject, TextMeshPro, the
  InputSystem, Newtonsoft.Json) plus the mod. `HarmonyLib` (0Harmony) and BepInEx are NOT
  among them: reach a private member with
  `typeof(T).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)`, never
  `HarmonyLib.AccessTools` (verified 2026-09-08: `The name HarmonyLib does not exist`).
- A name that does not resolve CASCADES: a `var` whose initializer names a missing namespace
  or member gets an error type, and every later statement touching it fails with an
  unrelated-looking error (`StringBuilder does not contain a member Append`, or an
  `Internal compiler error: not implemented`). Read the FIRST `CS0103`/`CS0234` in the list;
  the rest are its shadow. Verified 2026-09-08.
- NEVER WRITE A MOD OR GAME TYPE NAME FROM MEMORY IN AN EVAL. Grep first:
  `grep -rn "class UITextMeshTextUtility" soc-access` answers the namespace
  (`SongsOfConquestAccess.Adapters`, not `.UI`), and `grep -n "^namespace" <file>` in
  `decompiled/` answers a game type's. A guessed namespace is the commonest way an eval
  dies, and the whole body dies with it.
- `UnityEngine.UI` (uGUI: `Image`, `Button`) is not referenced either; only the UI *module*
  is. And a `for` loop whose body calls `Append` on a top-level `StringBuilder` failed twice
  on 2026-09-08 with `Internal compiler error: not implemented` at the call, while the same
  walk as one LINQ expression (`string.Join(" | ", array.Select(...).Where(...).ToArray())`)
  worked every time: prefer LINQ over a loop for a one-off hierarchy dump.
- SIZE RULE: an eval is ONE question of a few statements, usually a call into `DevProbe` or
  `DevFixtures`. Anything that walks a hierarchy, reflects over fields, loops, or runs past
  about five statements goes into those two files instead: they are compile-checked, and a
  build plus reload is about 20 s, less than one failed exploratory eval and its retries,
  and the answer is kept. `DevProbe.TilesAround` and `DevFixtures.SpawnAt` began as evals
  that failed this way.

## 4. The loops

**Session.** `.\run-game.ps1 -NoSpeech -NoWait -LoadSave "<a save DevProbe.Saves() lists>"`
builds, launches `SongsOfConquest.exe`, turns the server on, and drives the load;
`.\wait-game.ps1 ingame` blocks until the map is up (exit 1 prints the state it saw, exit 2
means the process died). Both are run from the PowerShell tool. One game at a time: the
script refuses to launch over a running one and never kills anything; `POST /quit` first
(the process is gone about 6 s later). A Steam install (recognised by its app manifest) is
launched through `steam://rungameid/867210`; a GOG install starts the executable. Never start
`SongsOfConquest.exe` by hand on a Steam install: it boots BepInEx, the loader and the mod,
answers on the dev port, then the game's own Steam check (`RestartAppIfNecessary` in
`Bitwave.Platform.Steam`) asks Steam to relaunch it and exits, and that relaunch was seen to
fail. The Steam-launched process is a full Steam session: the DLCs the account owns read as
owned (`IAddonManager.OwnsAddons`).

**Reload.** `dotnet build soc-access\soc-access.csproj` (deploys) → `POST /reload` →
poll `GET /loader/status` until `modLoaded:true` with `staleBuild:false` and the new
`modAssemblyName` → then interpret results. The screen stack is rebuilt from the game's
runtime state on start (`ScreenDetector.RecoverRuntimeState`, which points every screen's slot
at whatever is showing and lets the poll decide the rest), so reloading on the map or in combat
keeps speech going. A loader change (`soc-access/loader/`) needs a restart: the
build cannot overwrite the locked loader DLL and says so.

**Verify a key.** `POST /input <key>` and read the `speech` it answers with; for a sequence,
one request per key about 0.4 s apart, then `GET /speech?since=N` with the `next` cursor
read before the sequence. Silence is evidence only for a control that would have spoken.
An action the top screen does not claim answers `unclaimed` and nothing happens: with a
physical key the game would have seen it instead (Escape closing a game menu is the common
case), so close such a menu through its native method from `/eval`, and treat "the key
reaches the game" as untestable from here.

**Prove a change altered no spoken line.** `GET /gui/graph?buffers=1` before and after,
diffed; `flat=1` when the tree shape is what changed. Capture every reachable screen the
change could touch.

## 4a. Measuring a screen's build

Graph screens rebuild every frame, so a slow `Build` is a slow game. On the screen in question:

```
POST /eval?settle=0&speech=0
var scr = (SongsOfConquestAccess.Screens.GraphScreen)SongsOfConquestAccess.SocAccessMod.Instance.ScreenManager.Current; var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) { var b = new SongsOfConquestAccess.UI.Graph.GraphBuilder(); scr.Build(b); b.Build(); } sw.Elapsed.TotalMilliseconds / 200.0
```

is one build in ms; run it twice, the first run of a cold path includes JIT. `scr.Navigator.Update()`
timed the same way is the whole per-frame graph cost; reflecting the mod's private `Update` and
invoking it is the whole mod frame; `UnityEngine.Time.smoothDeltaTime` is the frame. Time an
adapter getter through the screen's own `Live` slot. Reference: a `FindObjectsOfTypeAll`
scan costs about 19 ms here; a build should be under 1 ms. `ScreenManager.Tick()` timed the same
way is the cost of asking every registered screen whether it is showing.

## 5. Evidence

`.\crop-shot.ps1 -Rect x,y,w,h [-Out path]` fetches `/screenshot` and keeps one region
(top-left origin pixels) with a margin. Never read a full-frame screenshot into an agent's
context; the crop is both the evidence and its region. Invoke it from the PowerShell tool;
`powershell -File` mangles the `-Rect` array.

## 6. Observed here

Filled in as the loop is used; keep entries to one line each with the date.

- 2026-09-05: `POST /reload` on the main menu takes about 6 s end to end; `/loader/status`
  read 4 s after the request still said `modLoaded:false`.
- 2026-09-05: truncating the deployed DLL and reloading answered `failedReloadCount:1` with
  the running mod untouched and `/eval` still working; the next good build recovered.
- 2026-09-05: cold launch to the main menu about 50 s; `run-game.ps1 -LoadSave test` to
  `ingame` 75 s; `POST /loadsave` to `ingame` 12 s on a warm game; `POST /quit` to process
  exit 6 s. Three reloads on the map after using the
  sonar sweep and tile cues left `gameObjectCount` unchanged (1583).
- 2026-09-05: once, a reload on the map after the wielder sheet, the options screen and the
  load menu had been opened and closed resynced with `SaveLoadGameScreen`, then
  `OptionsScreen` and `PauseMenuScreen`, stacked over the map although nothing was open.
  Two replays of the same sequence resynced cleanly. If `State()` answers `dialog` on a bare
  map after a reload, read `GET /screens` before touching anything and keep the answer; that is
  the evidence the fix needs.
- 2026-09-05: the "The Enemy Revealed" campaign saves (`QuickSave_*`, `AutoSave_*`) are
  refused in-session with "Content not available" ONLY while a base-campaign save such as
  `test` is running: the Yulan addon profile prevents use in older campaigns, and
  `IsSaveValid` asks `AllowedInCurrentCampaign` (verified 2026-09-07; the addon manager
  reports Rise Eternal, Vanir, Roots and Yulan owned). From the main menu they load. Loading `QuickSave_4` from the main
  menu crashed the game natively while building the scene (`The file 'none' is corrupted`,
  no mod frame). Use `test` (Vassals and Villains, round 20) as the fixture.
- 2026-09-05: `POST /key` with `Tab` from the map raised the game window, the mod's raw input
  subscription dispatched `next_widget` exactly once (no debounce duplicate) and answered
  `speech:["Cecilia Stoutheart button."]`; the wielder button had the focus afterwards.
- 2026-09-06: an `/eval` that fails AFTER parsing (wrong namespace, misspelled member) leaves an
  unfinished type in a dynamic assembly that can never be unloaded, and every `GetTypes()` scan
  over the domain then throws `Type '<InteractiveExpressionClass>' is not finished`. The game
  scans on every game creation (`AssemblyCommandLookup`), so Conquest failed with "Error during
  construction of type 'Game'" and the main menu stayed faded out. `DynamicAssemblyTypesPatches`
  (dev-only, a finalizer on `AssemblyBuilder.GetTypes`) now reports the finished types instead;
  the warning "A dynamic assembly holds an unfinished type" in the log says it fired.
- 2026-09-07: the wielder sheet opens with the game's `ToggleInventory` key, `C` by default (`POST /key` body `C` from the map); `CommanderHUD` is not a `UnityEngine.Object`, so `/eval` cannot find it, and the HUD's wielder button only selects the wielder.
- 2026-09-07: REPL recipes for phase D fixtures. The game object is not in the project
  context: resolve it from the AdventureScene's `Zenject.SceneContext` (`FindObjectsOfTypeAll<SceneContext>()`,
  `Container.TryResolve<Lavapotion.Networking.IGame>()`); the same container answers
  `IAdventureMenuSystem` and `IHUDActionSignals`. To put a map entity beside the wielder, first
  read `DevProbe.TilesAround(2)` (the radius is the argument; 2 is 5x5): every tile around the
  selected wielder, `free:true` or the `obstacle` (an entity with its name key and id, a
  commander by name, impassable terrain). Never assume a neighbour is free. Pick a free tile
  and call `DevFixtures.SpawnAt(blueprint, x, y)`, the debug console's own route
  (`CreateAdventureMapEntityCommand`). Blueprints can cover more than one tile (a market is
  two, origin and the tile east); the game's validator checks only the origin and shoves a
  wielder standing on the rest of the footprint aside, so `SpawnAt` checks the whole footprint
  first and answers `footprint` plus `blocked` without spawning when any of it is taken. The
  state appears a frame later, and the mod's "Revealed ..." line in the eval's `speech` confirms
  it landed. (`IGame` has no `state` member; do not guess one to check the tile.)
  174 is an artifact market
  (Raider's Market; 156 is the resource market), 285 a standalone rally point (claim it with
  `ClaimMapEntityCommand.Request(commanderId, entityId)`). Menus open through the menu system:
  `ShowArtifactMarketMenu(entityId, commanderId)`, `OpenDefenceMenu(entity)`,
  `PurchaseTroopToWielder(entity.GetComponent<IRecruitmentPoolComponent>(), commanderId, TroopParentType.Commander, null)`
  (town, dwelling or rally point by the pool's type), `ShowHostileJoinMenu(attacker, defender, payload)`
  with a hand-built `OnHostileOffersToJoinPayload` (`Type` under `SongsOfConquest.Common.Adventure.FightOrFlight`),
  `IHUDActionSignals.OnTradeInitiated(new TradeInitiatedPayload(a, b, false))`; the world choice menu is
  `container.Resolve<WorldChoiceMenu>()` from a loaded `WorldChoiceMenuInstaller` then
  `ShowMenu(commander, header, body, List<string>)`. The wielder sheet is `CommanderSheet.Open(commanderId)`
  and the spellbook `AdventureSpellbookOpener.ShowForCommander(state)`. The REPL rejects `foreach`
  bodies with pattern matching or `List<T>` constructors over game types with an internal compiler
  error; plain loops and field assignments work.
- 2026-09-07: a trade opened by `OnTradeInitiated` between wielders that are not adjacent refuses every cross-side artifact drop (`GiveArtifactCommand` requires `AreNeighbors`); troops still move. Put the two wielders side by side first for the artifact cases.
- 2026-09-08: more menu recipes. The hire menu of a settlement opens without walking there:
  `menus.ShowPurchaseWielderMenu(facade.MapEntities.GetAt(new Vector2Int(x, y)))` with any tile
  of the settlement (`IAdventureMenuSystem` and `IClientAdventureFacade` both from
  `DevFixtures.ResolveFromScenes<T>()`); the settlement's own landing page has no such method
  and only opens by walking in. A spawned fixture is removed with
  `game.server.Commands.ProcessServerRequest(new DestroyMapEntityCommand.Request(entityId))`
  (`SongsOfConquest.Common.Entities.Adventure`). Prefer these over walking: `map_move_north`
  RAISES the row number and south lowers it, the grid's secondary action (`ui_right_click`) is
  the game's own right click (the first press previews the path, "Cost: 1 this turn. X will
  move e.", the second walks; Enter is the LEFT click, which selects what stands on the tile
  and does nothing on empty ground), and a walk the game refuses says nothing
  at all - a two-tile market spawned on the road between the build sites and Gravekeep's
  entrance (`GetInteractionPoints(82)`: 74..76,49) boxed the wielder in silently, which
  `DevProbe.TilesAround` showed and the walk did not.
- 2026-09-08: a battle from the REPL. A hostile army spawns with `DevFixtures.SpawnAt(69, x, y)`
  (blueprint 69 is `RandomHostile`; 68 `Hostile` is the other current one; 37
  `ArleonHostileEasy` and every other `Arleon*Hostile`, 37 to 39 and 56 to 64, carry the game's
  `DeprecatedComponent` and `SpawnAt` refuses them). A hostile spawn answers
  `spawnedCommander` with `accepted: true`: the hostile's server component creates its
  commander inside its own Initialize and destroys its map entity, which nulls the entity's
  component array, so the game's initialisation loop throws a null reference on its next
  iteration with the commander already on the map (found 2026-09-13; `SpawnAt` treats that
  throw as the expected end of a hostile spawn and rethrows any other).
  `DevFixtures.SpawnDiagnose(blueprint, x, y)` walks the creation path one component at a
  time when a spawn throws for another reason. The map's
  Enter on the army did nothing here; `game.server.Commands.ProcessServerRequest(new
  SongsOfConquest.Common.Adventure.AttackCommanderCommand.Request(attackerId, defenderId))`
  (`game` from `DevFixtures.ResolveFromScenes<Lavapotion.Networking.IGame>()`, the defender from
  `DevFixtures.CommanderAt`) opens the placement page; Manual Battle starts the fight. Nothing
  ends a battle from outside but playing it or loading a save through the pause menu;
  `POST /loadsave` refuses during one. `POST /key` refuses while the game window cannot take the
  foreground; every menu above was driven with `/type`, `/input` and native `Show`/`Hide` calls.
- 2026-09-11: an `/eval` that re-declares a top-level `var` name an earlier eval used can fail
  with `Internal compiler error: The method or operation is not implemented`; wrap the body in
  `((System.Func<string>)(() => { ... }))()` with fresh names and it compiles every time.
- 2026-09-11: the REPL cannot see `UnityEngine.UI` or `UnityEngine.EventSystems`; read a
  `ScrollRect` through `GetComponent("ScrollRect")` and its `content` property by reflection.
- 2026-09-11: after the Options window closes, the main menu's landing is sometimes the Continue
  button and sometimes the Options button; read `focusedNodeId` before walking, because a blind
  `ui_next`, `ui_down`, `ui_left_click` activated Continue and loaded the last campaign save twice.
- 2026-09-11: `InputSystem.QueueStateEvent` from `/eval` drives the router like a real key (a
  `KeyboardState(Key.LeftShift, Key.Tab)` press, then `KeyboardState(Key.Tab)` for the Shift
  release, then an empty state) and is how the Shift+Tab double fire was reproduced and proved
  fixed; but while the game window is unfocused `backgroundBehavior` is
  `ResetAndDisableAllDevices` and the keyboard is disabled, so queued events go nowhere. Set
  `InputSystem.settings.backgroundBehavior = IgnoreFocus` and `EnableDevice(Keyboard.current)`
  for the test and put the setting back after. `/input` bypasses the device and needs none of it.
- 2026-09-17: a manual battle can be ended from the REPL in the player's favour with
  `game.server.Commands.ProcessServerRequest(new SongsOfConquest.Common.Battle.SurrenderBattleCommand.Request("<attackerId>v<defenderId>", <enemyTeamId>))`,
  the identifier and the team ids read from
  `game.server.Context.Container.TryResolve<IBattleManager>().GetLocalContainer().BattleFacade`,
  because `DevFixtures.ResolveFromScenes<IBattleManager>()` answers null once the adventure scene
  is unloaded.
- 2026-12-12: hot-seat fixtures, all on Haven, in `%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConquest\Savegames\Hotseat\`: `mp-rivals` (two humans on teams 1 and 2, a Fair AI on team 3, timers off, round 1), `mp-allies` (both humans on team 1, AI on team 3, round 1) and `mp-rivals-battle` (round 4, second player's turn, the two wielders 9 tiles apart; run `KillCommanderCommand.Request(109)` after loading, then the second player's cursor to 43,41 and Backslash twice, then 40,43 and Backslash twice attacks; details in `multiplayer-plan.md` A0). Load one with `POST /loadsave mp-rivals` from a running hot-seat session (it resumes in hot-seat), then `wait-game.ps1 ingame`; `DevProbe.Saves()` does not list them. To make new ones: main menu Multiplayer > Start hotseat game, Conquest maps, `/type` the map name in the table, Confirm; the lobby starts with two humans; Add AI; Start Game! then `DevProbe.ContinueLoading()`; save through Kingdom > Game Menu > Save Game, setting the name with `((SaveLoadGameScreen)ScreenManager.Current).Live.InputField.InputFieldValue = "..."` from `/eval` because the name box takes the game's keyboard.
- 2026-12-12: the hot-seat hand-over popup (`AdventureNewRoundPopup`) has no screen; close it from `/eval` with `UnityEngine.Object.FindObjectOfType<SongsOfConquest.Client.Adventure.AdventureNewRoundPopup>().Hide()`. During the AI's turn `GameContext.Team` is -1 (no one's, since A3; it was the first local team before), so `/wait` for the team itself when waiting for a human's turn. With turn timers on, a hot-seat pre-battle phase left idle for 40 s moves on by itself and an idle "Ready to battle" became a quick battle: click Manual Battle at once. Every start area on Haven is closed by a "Futile" hostile; `KillCommanderCommand.Request(id)` (`SongsOfConquest.Common.Adventure`) removes one for a fixture.
- 2026-12-12: the confirm-required hand-over popup now has a screen (`HandOverPopupScreen`, key `hand-over`): `ui_left_click` on its Confirm node closes it; the `/eval` `Hide()` above is no longer needed. A second copy's port was verified: `run-game.ps1 -Port 8773` answers there only, and the next run without `-Port` writes 8772 back.
- 2026-12-12: from the main menu, `POST /loadsave mp-rivals` answers 404 until the load menu shows its Hotseat tab: open Load Game, select the "Hotseat" tab (`ui_prev`, `ui_down` twice, `ui_left_click`), then `/loadsave`; the same for `test` from a hot-seat session (Single Player tab). The host settings menu (`MultiplayerSettingsScreen`) applies at the next round; the client `MapSettings` lags the server's by a few seconds after "Map settings updated" in the log.
- 2026-12-12: `DevProbe.Players()` answers the context, the team the game names now, and per team every per-player store (revealed keys, armed beacons, cursor tile with scanner category and whether its beacons sound, the map's kept focus, the tail of the notifications and last-spoken buffers, the discovery memory's sizes): the one call for a hot-seat hand-over check. `TeleportCommanderCommand.Request { CommanderId, Location }` through `game.server.Commands.ProcessServerRequest` puts a wielder anywhere for a fixture.
- 2026-12-12: `DevProbe.TurnTimers()` answers the three turn timers' seconds left (pre-battle, combat, map; -1 none running, null page not up) and what Ctrl+T would say; `DevProbe.GameBindings("t")` lists the game's own bindings on a key. Turn timers on at once: copy the map screen's `Live.Facade.MapSettings` into a new `MapSettings` (`CopyFrom`), set `TurnTimesEnabled`, `TurnTimeBase`, `TurnTimePerCommander` and `TurnTimePerTown` 0 for an exact turn, `TurnTimeBattleNoStrike`, and pass it to `Facade.Commands.SetMapSettings`.
- 2026-12-14: online fixture `mp-online` (host side, Steam copy) in `%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConquest\Savegames\Online\mp-online.sav`: Haven, Neurrone (host, team 1, Sanaz Trueweight at 14,49), Player 0001 (the Epic copy, team 2, Itchamo, Marsh Seer at 50,11), Holstein Fair AI (team 3), strict turns, timers off, round 1, host's turn; details in `multiplayer-plan.md` B0. To make a session: host on 8772 with Multiplayer > Host online game, Conquest maps, Haven, Confirm; read the game code off the lobby's "Copy game code" button; on 8773 Multiplayer > Join with game code, set the code with `((SongsOfConquestAccess.Adapters.IInputDialogAdapter)((MessageDialogScreen)ScreenManager.Current).Live).InputField.InputFieldValue = "CODE"` from `/eval`, then Join. Loading `mp-online` (not yet run) makes the host open a new online lobby with a new code, which the other copy joins the same way; in an online session the load menu opens on its Online tab, and `DevProbe.Saves()` does not list online saves.
- 2026-12-14: online fixture `mp-online-allies` (host side, Steam copy), beside `mp-online` in `Savegames\Online\`: Haven, Neurrone (host, team 1, Arleon, Baron Silverlink at 14,49) and Player 0001 (the Epic copy, Mehry Wondercraft at 50,11) both on lobby team 1 (team ids 0 and 1 in one partnership), Kaige Fair AI on team 3, strict turns, timers off, round 1, host's turn; the allied session pings need (`multiplayer-plan.md` B3), while `mp-online` stays the enemies check. Load it as `mp-online` is loaded.
- 2026-12-14: online fixtures with simultaneous turns (host side, Steam copy), beside `mp-online` in `Savegames\Online\`, both round 2 with both humans in one turn, timers off, made by ticking Simultaneous turns in the host's in-game Multiplayer settings at round 1 (it applies at the next round): `mp-online-sim` (allies, from `mp-online-allies`) and `mp-online-sim-rivals` (enemies, from `mp-online`; teleport Itchamo, Marsh Seer (645) beside Sanaz Trueweight (636) at 16,47 and send `UpdateAndResortTurnStyleCommand.Request(TurnStyle.AdaptiveSimultaneous)` through `game.server.Commands.ProcessServerRequest` to split the turn, "Enemy nearby"); details in `multiplayer-plan.md` B4. Load them as `mp-online` is loaded.
- 2026-12-14: online fixture `mp-online-b8` (host side, Steam copy), beside `mp-online` in `Savegames\Online\`: `mp-online`'s game played to round 2, the host's turn, strict turns, timers off, Sanaz Trueweight at 13,46 and Itchamo, Marsh Seer at 50,8; saved and resumed in `multiplayer-plan.md` B8. Its plain Load on the Online tab (or Multiplayer > Find online game > Load & Host Game) opens a new online lobby; the joining copy takes the first free human seat, its old one. `DevProbe.Game()` compares the two copies' state.
