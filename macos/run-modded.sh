#!/bin/sh
# Launches Songs of Conquest with BepInEx and the accessibility mod on macOS. Steam's launch
# option names SongsOfConquestModded.app beside it, which runs this script with --open (see
# below); run directly, from Terminal or a double-click, it starts the modded game outside
# Steam's launch flow.
#
# The installer, or the development build, puts it next to the .app with BepInEx/core,
# libdoorstop.dylib and libprism.dylib. It stands in for BepInEx's own run_bepinex.sh for these
# reasons:
#
# - Steam on macOS does not run launch options through a shell, so a DYLD_INSERT_LIBRARIES=...
#   launch option makes Steam try to spawn a program of that name. A script is the only way to
#   set the variable, and %command% expands to the .app bundle, not to an executable, so the
#   script resolves the executable itself (Info.plist's CFBundleExecutable).
# - The game is universal, and on Apple Silicon it runs as its native arm64 slice: when this
#   script itself is the launch option on a Mac with Rosetta, its shell is translated, and
#   children of a translated process start translated when the binary is universal, so the
#   script asks for arm64 with arch(1) (and --open passes --arch arm64 to open(1)). arch
#   strips every DYLD_* variable from the environment it hands on, except what it is told to
#   pass with -e, which is why the two DYLD variables ride -e.
# - Doorstop is pointed at the mod's own shim, BepInEx/core/SongsOfConquest.Access.MacShim.dll,
#   which hands over to BepInEx's preloader after fixing what breaks it on Apple Silicon:
#   MonoMod 22 rewrites JIT-compiled code after an mprotect to read-write-execute, which macOS
#   refuses on arm64 (EACCES), and the preloader then dies at its first Harmony patch with a
#   NullReferenceException in DetourHelper.GetIdentifiable, in Contents/MacOS/preloader_*.log.
#   The shim's own log is BepInEx/MacShim.log. Without the shim the plain preloader is used,
#   which is right on an Intel Mac.
# - MonoMod needs libMonoPosixHelper.dylib (Mono maps the MonoPosixHelper P/Invoke to that bare
#   name) to change memory protection for its detours. The game bundles the library under
#   Contents/Frameworks and Unity loads it from there itself, but its install name points at a
#   MonoEmbedRuntime/osx folder the bundle does not have, so Mono's own dlopen of the bare name
#   finds nothing. Without it every MonoMod native platform fails, and a latent MonoMod bug
#   (BepInEx's preloader XTermFix resets DetourHelper.Native to null, and the detection that then
#   reruns caches nothing on its no-platform path) leaves the preloader dead at its first Harmony
#   patch, with "IL Compile Error" and a NullReferenceException in DetourHelper.GetIdentifiable
#   in Contents/MacOS/preloader_*.log. Frameworks on DYLD_LIBRARY_PATH makes the detection
#   succeed for good. The game folder joins the same path for libprism.dylib, the Prism
#   speech library: Mono's by-name probe for the "prism" P/Invoke searches it (see
#   speech/mac/NativeLoader.cs for the other half, a dlopen by full path).
#
# Whatever goes wrong, the game starts: without the mod when BepInEx is missing.
set -eu

a="/$0"; a=${a%/*}; a=${a#/}; a=${a:-.}; game_dir=$(cd "$a" || exit 1; pwd -P)

# Steam's %command% hands over the command it would have run; with no argument (a plain
# ./run-modded.sh) the game's own bundle is used.
# --open makes the script hand the launch to LaunchServices (open(1)) instead of exec-ing the
# game binary itself. Steam on Apple Silicon runs natively but spawns a launch-option command
# asking for x86_64 first and arm64 second, so this script as the launch option is run by the
# x86_64 slice of /bin/sh and needs Rosetta, which macOS 27 drops on upgrade and a new Mac
# never has; without it Steam logs "Failed to spawn process". Steam opens an app bundle
# through LaunchServices instead, which ignores that preference, so the launch option points
# at SongsOfConquestModded.app next to this script, whose only content is a script running
# this one with --open. The bundle must not exec the game itself: a process
# LaunchServices started as one bundle and that then becomes another never gets keyboard
# focus. open(1) starts the game's own bundle the way Steam does natively, carrying the
# Doorstop and DYLD variables (open --env passes them through), plus every Steam* variable
# so the Steam API finds its app id and user, and waits for the game to quit so Steam keeps
# showing it as running.
launch=exec
if [ "${1:-}" = "--open" ]; then
    launch=open
    shift
fi
executable="${1:-}"
[ $# -gt 0 ] && shift
if [ -z "$executable" ]; then
    executable="$game_dir/SongsOfConquest.app"
fi
case "$executable" in
    *.app)
        inner="$(defaults read "$executable/Contents/Info" CFBundleExecutable)"
        executable="$executable/Contents/MacOS/$inner"
    ;;
esac
if [ ! -x "$executable" ]; then
    echo "game binary not found: $executable" >&2
    exit 1
fi

if [ ! -f "$game_dir/BepInEx/core/BepInEx.Preloader.dll" ] || [ ! -f "$game_dir/libdoorstop.dylib" ]; then
    echo "BepInEx is not installed next to the .app; starting the game without the mod" >&2
    cd "$game_dir"
    exec "$executable" "$@"
fi

export DOORSTOP_ENABLED=1
target="$game_dir/BepInEx/core/BepInEx.Preloader.dll"
case "$(sysctl -n machdep.cpu.brand_string 2>/dev/null)" in
    Apple*)
        [ -f "$game_dir/BepInEx/core/SongsOfConquest.Access.MacShim.dll" ] && target="$game_dir/BepInEx/core/SongsOfConquest.Access.MacShim.dll"
    ;;
esac
export DOORSTOP_TARGET_ASSEMBLY="$target"
export DOORSTOP_IGNORE_DISABLED_ENV=0
export DOORSTOP_MONO_DLL_SEARCH_PATH_OVERRIDE=""
frameworks_dir="$(cd "$(dirname "$executable")/../Frameworks" 2>/dev/null && pwd -P || true)"
export DYLD_LIBRARY_PATH="${frameworks_dir:+$frameworks_dir:}$game_dir${DYLD_LIBRARY_PATH:+:$DYLD_LIBRARY_PATH}"
# Steam injects its overlay through DYLD_INSERT_LIBRARIES too; keep it behind Doorstop.
insert="$game_dir/libdoorstop.dylib${DYLD_INSERT_LIBRARIES:+:$DYLD_INSERT_LIBRARIES}"

cd "$game_dir"
if [ "$launch" = open ]; then
    app="$(cd "$(dirname "$executable")/../.." && pwd -P)"
    set -- --env DOORSTOP_ENABLED=1 --env "DOORSTOP_TARGET_ASSEMBLY=$target" \
        --env DOORSTOP_IGNORE_DISABLED_ENV=0 --env DOORSTOP_MONO_DLL_SEARCH_PATH_OVERRIDE= \
        --env "DYLD_INSERT_LIBRARIES=$insert" --env "DYLD_LIBRARY_PATH=$DYLD_LIBRARY_PATH"
    for name in $(env | sed -n 's/^\(Steam[A-Za-z0-9_]*\)=.*/\1/p'); do
        set -- "$@" --env "$name=$(printenv "$name")"
    done
    case "$(sysctl -n machdep.cpu.brand_string 2>/dev/null)" in
        Apple*) set -- --arch arm64 "$@" ;;
    esac
    exec open -W "$@" "$app"
fi
case "$(sysctl -n machdep.cpu.brand_string 2>/dev/null)" in
    Apple*)
        exec arch -arm64 -e DYLD_INSERT_LIBRARIES="$insert" -e DYLD_LIBRARY_PATH="$DYLD_LIBRARY_PATH" "$executable" "$@"
    ;;
    *)
        export DYLD_INSERT_LIBRARIES="$insert"
        exec "$executable" "$@"
    ;;
esac
