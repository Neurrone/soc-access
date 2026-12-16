# macOS

The mod runs on the Mac build of the game from Steam (Unity 6.3, universal, Mono), on Apple Silicon as its native arm64 slice and on Intel. The player-facing account is the manual's "Playing on a Mac" page, `docs_src/src/macos.md`, which also ships as the README of the macOS release zip. This page is for development.

## Layout

- `macos/run-modded.sh`: the launcher, deployed next to the game's .app.
- `macos/SongsOfConquestModded.app`: the bundle Steam's launch option names; its only content is a script that runs `run-modded.sh --open`.
- `macos/install.sh`, `macos/uninstall.sh`: the player's installer and uninstaller, shipped in the release zip.
- `macos/sign-binaries.sh`, `macos/package.ps1`, `macos/bin/`: the release (see Releasing).
- `soc-access/macshim/`: the Doorstop target on Apple Silicon (see Injection).
- `soc-access/speech/mac/`: the system voice and the native plumbing (Objective-C runtime, dlopen, the log seam).
- `soc-access/input/MacKeys.cs`: the one rule for modifier keys.
- `run-game.sh`, `wait-game.sh`, `decompile.sh`: twins of the PowerShell dev loop scripts, with the same arguments.

## Injection

Doorstop is the Unity injector BepInEx uses; on macOS it is `libdoorstop.dylib`, inserted with `DYLD_INSERT_LIBRARIES`. The game's executable carries the `disable-library-validation` and `allow-dyld-environment-variables` entitlements, which is what lets it load. Doorstop 4.6.0 is the first that hooks a Unity 6.3 player on macOS: 4.5.0 cannot read the chained fixups of Unity 6.3's `UnityPlayer.dylib`, loads, and never hooks, so the game starts without BepInEx and without a word in any log.

On Apple Silicon, BepInEx 5's preloader dies at its first Harmony patch: MonoMod 22 flips JIT-compiled code to read-write-execute, macOS refuses that on arm64, and the preloader ends with a `NullReferenceException` in `DetourHelper.GetIdentifiable` in `Contents/MacOS/preloader_*.log`. So `run-modded.sh` points Doorstop at `BepInEx/core/SongsOfConquest.Access.MacShim.dll` instead (`macshim/Entrypoint.cs`), which installs a MonoMod native platform that writes code through `pthread_jit_write_protect_np` (`macshim/native/jitwrite.c`) and then hands over to BepInEx's preloader exactly as Doorstop would have. Its log is `BepInEx/MacShim.log`. On Intel the plain preloader is used.

The header of `run-modded.sh` covers the rest: why the script resolves the executable itself, asks for the arm64 slice, puts the game's `Contents/Frameworks` and folder on `DYLD_LIBRARY_PATH`, and why it stands in for BepInEx's `run_bepinex.sh`.

## Steam launch

The launch option is `"<game folder>/SongsOfConquestModded.app" %command%`. Steam on Apple Silicon runs natively, but spawns a launch-option command asking for x86_64 first and arm64 second, so a `#!/bin/sh` launch option runs under the x86_64 slice of `/bin/sh` and needs Rosetta. macOS 27 drops Rosetta on upgrade and a new Mac never has it; without it Steam logs "Failed to spawn process", "OS Error 0". An app bundle is opened through LaunchServices instead, which ignores that preference. The bundle runs `run-modded.sh --open`, which opens the game's own bundle through LaunchServices with the loader's variables and every `Steam*` variable, and waits for it, so Steam shows the game as running. The bundle must not exec the game itself: a process LaunchServices started as one bundle that then becomes another never gets keyboard focus.

## Speech

`SpeechService` picks what speaks, on the Mac only, in this order:

1. VoiceOver, through Prism, when the Mac-only setting "Speak through VoiceOver" (`[Speech] SpeakThroughVoiceOver`, off by default, `ModSettings.Speech.cs`) is on and the VoiceOver process runs. VoiceOver's announcement API cannot queue, so one line can cut off the next, which is why it is opt-in.
2. A Prism plugin backend: every `*.dylib` under `~/Library/Application Support/*/prism/` is added to Prism's built-in backends, and the plugin backend with the highest priority that initializes speaks. Prism's built-in backends are not candidates here.
3. The system voice, below.

Prism's own "best backend" choice is never used. Its VoiceOver backend speaks through an AppleScript command that starts VoiceOver when it is off, and reports itself supported whether VoiceOver runs or not, so VoiceOver is picked by name and only while its process runs; the mod never starts VoiceOver, and a dev-server test never selects it. The choice is made once and again only when the VoiceOver setting changes (`SpeechService.VoiceOverSettingChanged`, called by the Speech tab). With a Prism backend, an interrupting line first stops the backend, so nothing it had queued is spoken after it, as on Windows. The log says what was chosen.

The system voice (`MacSystemVoice`, `MacSpeechStream`) is the voice and rate chosen under Spoken Content in System Settings, read once at startup, at full volume. It speaks the way a screen reader does: lines queued without interrupt follow each other with a 50 ms pause, and an interrupt cuts the current line at once. `AVSpeechSynthesizer` on its own cannot do either: its queue leaves a long gap between utterances, and stopping it waits for a word boundary. So the synthesizer never plays audio. Each line is rendered to PCM buffers with `writeUtterance:toBufferCallback:`, much faster than it plays. The silence around the line is trimmed and the edges are faded in over 2 ms and out over 4 ms, so a line cut mid-waveform does not click (`SpeechAudio`). The result is scheduled on an `AVAudioPlayerNode` of the mod's own `AVAudioEngine`, which plays scheduled buffers back to back. An interrupt stops the player node, which drops what it holds. A render cannot be aborted, so an interrupt abandons the synthesizer together with its render, and a fresh synthesizer takes the next line at once.

A line's audio is complete when the synthesizer's delegate reports the utterance finished or cancelled, or when a nil buffer arrives. It is not complete at the first empty buffer: AVSpeech splits a text longer than about 200 characters at sentence ends and sends an empty buffer after each piece, so ending there would drop every sentence after the first. The delegate is an Objective-C class the mod registers at runtime under a name unique to each load, so a hot reload never meets the previous load's class. A render that delivers nothing for 5 seconds is abandoned, and abandoned synthesizers are released once AVSpeech can send them nothing more. If the audio engine cannot start, lines go to AVSpeech's own queue instead, gaps included.

Every key press, modifiers included, stops the system voice (`AccessibilityInputRouter`), as a screen reader stops its own speech; on Windows the screen reader does this and on the Mac nothing else would. A Prism backend is left alone, since it stops its own speech.

## Keys

`MacKeys.cs` holds the one rule and says why it is as small as it is:

- Ctrl stays the physical Control key, because the game reads it inside its own handlers: Ctrl+Enter is the game's Ctrl+click and Ctrl+digit its troop split. Alt is Option (Unity reports Option as Alt), and spoken key names say Option.
- A Ctrl binding on one of the four arrow keys is Cmd on the Mac, Shift stacking, because all four Ctrl+arrow combinations are Mission Control shortcuts macOS keeps. That moves the review buffer's four keys to Cmd+arrows and the table corners' Ctrl+Alt+arrows to Cmd+Option+arrows, which also keeps them off VoiceOver's Ctrl+Option.
- Command is a modifier of its own: a binding declares whether it wants it, and every binding is matched with Command's state included, so Cmd+Q on its way to the app menu never fires a bare Q gesture.
- Chords macOS or the app menu take first stay unusable and are documented, not remapped: Cmd+Q, Cmd+H, Cmd+M, Cmd+Tab, Cmd+Space, Ctrl+Space with several input sources, F11.

## Files on the Mac

- Game: `~/Library/Application Support/Steam/steamapps/common/SongsOfConquest/SongsOfConquest.app`; BepInEx, `libdoorstop.dylib`, `libprism.dylib`, `run-modded.sh` and `SongsOfConquestModded.app` sit beside it.
- Logs: `BepInEx/LogOutput.log` and `BepInEx/MacShim.log` in the game folder for the mod, `~/Library/Logs/Lavapotion/SongsOfConquest/Player.log` for the game.
- Saves: `~/Library/Application Support/Lavapotion/SongsOfConquest/`.

## Building and developing

- Prerequisites: the .NET SDK, the Xcode command line tools (clang, for the shim's C file), Steam with the game installed and launched once, and `ilspycmd` for the decompile (`dotnet tool install -g ilspycmd`).
- Put BepInEx's core next to the .app once, since the build references it: `mkdir -p "<game folder>/BepInEx" && cp -R macos/bin/BepInEx/core "<game folder>/BepInEx/"`.
- Copy `soc-access/GamePaths.props.template` to `soc-access/GamePaths.props` and adjust the macOS block's `GameDir` if the game is elsewhere; each platform reads only its own block. The repo may be built from a Windows VM as well as from the Mac it lives on, so build outputs go to `bin/mac` and `obj/mac` and the two builds never see each other's files.
- `dotnet build soc-access/soc-access.csproj` builds and deploys into the game folder as on Windows: the mod and loader into `BepInEx/plugins`, the shim into `BepInEx/core`, and `run-modded.sh`, the bundle and the signed `libdoorstop.dylib` and `libprism.dylib` from `macos/bin` next to the .app. Set the launch option above once.
- `./run-game.sh [--no-build] [--no-speech] [--no-dev] [--no-wait] [--load-save "<name>"]` launches the game through the deployed `run-modded.sh` with the dev server on; Steam must be running. `./wait-game.sh <menu|ingame|loading|combat|dialog|lobby>` blocks until the game is there. The launch goes through launchd's GUI domain: a game started from an SSH login cannot reach the Eloquence voices and speaks with the compact default voice instead.
- `./decompile.sh` refreshes `decompiled/` from the Mac bundle.
- `dotnet test soc-access/tests/SongsOfConquestAccess.Tests.csproj` runs the offline tests. The Mac BepInEx build's `ConfigFile` static initializer runs eagerly under Mono, so the tests set BepInEx's paths first (`tests/BepInExPathsFixture.cs`).
- The dev server's `POST /key` (real OS key events) is Windows-only and answers a refusal on macOS; `POST /input` runs actions everywhere.

## Releasing

Releases ship prebuilt native libraries, so a release is cut on Windows as before. The libraries are signed with a Developer ID and notarized so that macOS runs them after a download, whether or not the quarantine flag was cleared.

- Whenever `soc-access/macshim/` changes, or a pinned version in `macos/sign-binaries.sh` is bumped, run that script on a Mac and commit `macos/bin`. It needs `SOC_SIGN_IDENTITY`, the Developer ID Application identity, and `SOC_NOTARY_PROFILE`, a `notarytool` keychain profile, both from the environment, so no identity is committed. It refuses to run if `soc-access/macshim/` has uncommitted changes. It fetches the pinned Prism, Doorstop and BepInEx releases and checks their SHA-256, builds the shim against that BepInEx, signs the three dylibs with the hardened runtime and a secure timestamp, submits them to Apple's notary service and waits for acceptance, verifies the signatures, and writes `macos/bin` with BepInEx's macOS core and the license texts. A dylib cannot be stapled, so Gatekeeper checks the notarization online on first load.
- `macos/bin/SOURCE` records the git tree of `soc-access/macshim/` the shim was built from. `macos/package.ps1` compares it with `HEAD:soc-access/macshim` and fails when they differ, so a release cannot ship a shim older than its source.
- `build_release.ps1` runs `macos/package.ps1` after the Windows zip, and `create-release.ps1` uploads `SongsOfConquestAccess-macOS-v<version>.zip` with the other assets. The zip holds `macos/bin`, the Release build from `release-template`, the launcher, the bundle, the two scripts and the "Playing on a Mac" page as `README.md`, all under one top folder. Each entry carries Unix permissions, so the scripts stay executable when the zip is made on Windows.
- `.gitattributes` keeps shell scripts LF on every checkout; the packager refuses a script with CRLF line endings.

## Third-party code

- Prism by Ethin Probst, MPL-2.0: the release build of `libprism.dylib`, unmodified, with its NOTICE and the licenses of the libraries it bundles.
- UnityDoorstop by NeighTools, LGPL-2.1: the release build of `libdoorstop.dylib`, unmodified.
- BepInEx 5.4.23.5, LGPL-2.1: its macOS core, unmodified.
