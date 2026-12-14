# A second copy of the game on this machine

Online multiplayer testing (`multiplayer-plan.md`, Part B) needs two copies of the game running at
once on this machine. Out of the box the second copy will not start, and the two copies share
their save and settings data. This page makes a second install ready and undoes it again.

Status: done on the Epic install and run end to end on 2026-12-13 (see "First run" at the end).

## The installs

- Steam copy (the main one, `GamePaths.props`): `D:\games\steam\steamapps\common\SongsOfConquest`.
  Leave its game files alone: Steam restores them on every update or verify.
- Second copy (Epic, installed through Heroic, which uses Legendary; app name
  `537f7351f9fb4b67a2fea2273e9c8277`): `D:\games\epic\SongsOfConquest`. Every change below is
  made to this copy only. Heroic records its path in
  `%APPDATA%\heroic\legendaryConfig\legendary\installed.json`.

The second copy is optional: nothing in the repository needs it unless a command names it. Its
path lives in the local `soc-access\GamePaths.props` as `SecondGameDir`, next to `GameDir` (the
template shows the line, commented out). Once it is set:
- `dotnet build` deploys the mod to it as well, and only warns if a copy there fails (its loader
  is locked while it runs);
- `.\run-game.ps1 -Second` launches it, on port 8773 unless `-Port` says otherwise;
- `rename-product.ps1` and `restore-product.ps1` work on it (they read nothing else).

Without the line, all of these behave as before and `-Second` refuses with a message.

Both copies must be the same game version to play each other online; check the version on both
main menus before a session.

## Why two copies collide

1. **Single instance.** `SongsOfConquest_Data\boot.config` holds `single-instance=`, Unity's
   "Force Single Instance" setting. With it, a starting copy registers the window message
   `<identity>IdentityMessage` and sends it to every top-level window; a window that answers is
   brought to the front and the new copy exits. The identity is the executable's full path with
   every character other than a letter or digit turned into `-`, cut to its last 30 characters:
   `OfConquest-SongsOfConquest-exe` for both installs, since both end in
   `\SongsOfConquest\SongsOfConquest.exe`. It is not the product or company name (checked
   2026-12-13 by sending candidate messages to the running window; only the path answered).
   Removing the line from one copy is enough: a copy without it neither asks nor answers.
2. **Shared data.** Unity builds `Application.persistentDataPath`
   (`%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConquest`: `Savegames`, settings under
   `[User]`, `Logs`, `Player.log`, mod.io's `Mods`), the temporary cache folder and the
   `PlayerPrefs` registry key (`HKCU\Software\Lavapotion\SongsOfConquest`) from the company name
   `Lavapotion` and the product name `SongsOfConquest` baked into
   `SongsOfConquest_Data\globalgamemanagers`. No launch option or environment variable moves
   them. Renaming the product in the second copy gives it its own folder and key. The game reads
   `Application.productName` otherwise only for log labels, so the rename changes nothing else
   that matters (the window title follows it).

The mod's own files (config, bookmarks, beacon sounds, translations, battlefield tables,
`LogOutput.log`) live under each install's `BepInEx` folder and are already separate.

## Making the second copy ready

Close both copies first. Run from PowerShell.

### 1. Remove the single-instance line

Delete the line `single-instance=` from `D:\games\epic\SongsOfConquest\SongsOfConquest_Data\boot.config`
and leave the other lines as they are.

### 2. Rename the product

Set `SecondGameDir` first (above), then:

```powershell
.\rename-product.ps1 -Name SongsOfConques2
```

The new name must be exactly as long as the old one (15 characters): the file stores the string
with its length in front, and offsets later in the file point past it, so the script refuses any
other length. `SongsOfConques2` is the name this page uses. The script finds the product name
right after the company name `Lavapotion`, as Unity serialises them (length, text, padding to 4
bytes; offset 1288 in the 2026-12 build), refuses if that is not found exactly once, keeps the
store's file as `globalgamemanagers.orig` on the first rename, and says so when the name is
already set. Both scripts read the install from `SecondGameDir` and take no path. Tested
2026-12-13 on a copy of the file (rename, rename again, restore with and without the backup), then
on the Epic install itself (restore, rename, rename again; the file came back byte for byte).

### 3. Put the mod on the second copy

With `SecondGameDir` set, `dotnet build` deploys the mod DLL, the loader, `mcs.dll`, the
translations and the battlefield tables to the second copy too. Two files the build does not
deploy have to be copied once by hand: `prism.dll` (the screen reader library, in the game folder)
and the sounds folder. The person's own data in the Steam copy (`bookmarks`, `backups`,
`install.json`) stays behind:

```powershell
$steam = 'D:\games\steam\steamapps\common\SongsOfConquest'
$epic = 'D:\games\epic\SongsOfConquest'
Copy-Item "$steam\prism.dll" "$epic\prism.dll" -Force
robocopy "$steam\BepInEx\config\SongsOfConquestAccess\sounds" "$epic\BepInEx\config\SongsOfConquestAccess\sounds" /E
```

A changed loader DLL needs the second copy restarted, as on the Steam copy; the mod DLL reloads
through `POST /reload` on the second copy's port.

### 4. Its dev port

`.\run-game.ps1 -Second` writes `devServer`, `devPort` (8773) and `muteSpeech` into the second
copy's `BepInEx\config\songs.of.conquest.access.cfg` on every launch, as it does for the main
copy. Set them by hand only when starting the copy another way.

### 5. Launch and check

1. Start the Steam copy with `.\run-game.ps1 -NoSpeech -NoWait` and the second with
   `.\run-game.ps1 -Second -NoSpeech -NoWait`, in either order. Each counts only the processes
   running from its own install and keeps its own lock, so one refuses only while its own copy
   runs. Without `-NoWait` the script waits for its game to exit, so the two need separate shells.
2. `-Second` runs the second copy's `SongsOfConquest.exe` directly, which works for the Epic copy.
   To sign in to Epic first instead, launch through Heroic's bundled Legendary (set the dev
   settings by hand, step 4):

   ```powershell
   $env:LEGENDARY_CONFIG_PATH = "$env:APPDATA\heroic\legendaryConfig\legendary"
   & 'C:\Program Files\Heroic\resources\app.asar.unpacked\build\bin\x64\win32\legendary.exe' launch 537f7351f9fb4b67a2fea2273e9c8277
   ```
3. `.\wait-game.ps1 menu` and `.\wait-game.ps1 menu -Port 8773`. On the first launch after the rename the copy has fresh
   data, so the game asks for statistics consent before the main menu (`MessageDialogScreen`
   over `MainMenuScreen`); answer it once (`ui_down`, `ui_left_click` picks Decline).
4. Check:
   - both processes are running (`Get-Process SongsOfConquest` lists two);
   - `%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConques2` now exists;
   - each copy answers on its own port (`GET /screens` on 8772 and 8773).

The second copy starts with default settings and no saves. Set it to windowed in its options so
the two copies do not fight over the screen. For online sessions the host keeps the saves.

## Undoing it

Close the second copy first.

1. Put the single-instance line back: add `single-instance=` to `boot.config`, after
   `gc-max-time-slice=3`.
2. Give the product its name back:

   ```powershell
   .\restore-product.ps1
   ```

   It patches the name back to `SongsOfConquest` and removes `globalgamemanagers.orig` when the
   file matches it again. Verifying the game in Heroic also restores both files from the store,
   and so does a Heroic update, which undoes this whole page: run the setup again after updating
   the second copy.
3. Optionally delete the second copy's own data, which nothing else uses:
   `%USERPROFILE%\AppData\LocalLow\Lavapotion\SongsOfConques2`, the registry key
   `HKCU\Software\Lavapotion\SongsOfConques2`, and the `SongsOfConques2` folder under
   `%TEMP%\Lavapotion` if present. Look at what is there before deleting.
4. Optionally set `devServer = false` in the second copy's mod config, or remove the mod there
   (`BepInEx\plugins\SongsOfConquestAccess`).

## Not checked

- Caches platform SDKs keep for themselves outside the game's folders (the Epic Online Services
  SDK under `%LocalAppData%`) do not move with the product name. Each copy signs in to its own
  account, so no conflict is expected.
- Whether the Epic copy can host for the Steam copy: in the 2026-12-14 run the Steam copy hosted
  and the Epic copy joined (see "First run"). The Epic copy, started directly, plays as an Epic
  fallback platform with no Epic sign-in and is named "Player 0001"; whether a copy signed in
  through Legendary behaves differently was not tried.
- Whether the game pauses when its window loses focus over a long session: in the 2026-12-14 run
  both copies, neither in front, answered every lobby change and reached the map together.

## First run

2026-12-13, Epic copy at `D:\games\epic\SongsOfConquest`, Steam copy through `run-game.ps1
-NoSpeech`:
- Setup: `single-instance=` removed from the Epic `boot.config`, product renamed to
  `SongsOfConques2`, mod copied (the Epic copy's loader dated from 2026-12-04, before `devPort`,
  so the line was added by hand), `devServer`, `devPort = 8773` and `muteSpeech` set.
- Steam started first and reached its main menu on 8772; the Epic copy then started through
  Legendary while Steam ran, and both processes stayed up. The Epic log said "Dev server
  listening on http://127.0.0.1:8773/". `LocalLow\Lavapotion\SongsOfConques2` appeared.
- The Epic copy showed the statistics consent dialog (fresh data); Decline was picked with
  `ui_down`, `ui_left_click`.
- Main menu on both: `ui_down`, `ui_down`, `ui_up` moved and spoke the expected buttons. Steam
  listed 8 entries and Epic 7: Epic has no Continue, as it no longer sees Steam's saves.
- Exit on both: `ui_end` to Quit, `ui_left_click`, then Yes on "Quit to Desktop"; both processes
  ended.
- Second launch the same day: Steam through `run-game.ps1`, the Epic copy by running its
  `SongsOfConquest.exe` directly; both reached their main menus. The changelog read the same on
  both, section headings included.
- With `SecondGameDir` set the same day: `dotnet build` deployed to both; with it unset or naming a
  missing folder the build deployed to Steam only and succeeded. `run-game.ps1 -Second` started
  the Epic copy first and `run-game.ps1` then started Steam while it ran; each found its own
  process, both reached their main menus and answered `ui_down`, and a second `-Second` was
  refused while that copy ran.
- 2026-12-14, online session: both copies at 1.12.22 (`1.12.22_5130_f0d20c566d`, `_steam_release`
  and `_egs_release`), both started through `run-game.ps1 -NoSpeech -NoWait`. Steam and Epic copies
  CAN play each other: the Steam copy hosted an invite-only online lobby (region Asia) and the
  Epic copy, started directly and not signed in to Epic (the game's vendor reads `EGSFallback`,
  no network id), joined with the game code through Multiplayer > Join with game code. No
  cross-play setting exists in the PC options: the host's lobby takes the widest cross-play realm
  the platform's privilege allows. Both reached the adventure map in one game; the host saved it
  as `mp-online` (`multiplayer-plan.md` B0).
