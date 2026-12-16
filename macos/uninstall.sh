#!/bin/sh
# Remove Songs of Conquest Access from this Mac: BepInEx's core, the mod, its sounds,
# translations and logs, the launcher and the native libraries next to the game's .app. The
# settings file BepInEx/config/songs.of.conquest.access.cfg is kept unless --purge is given.
# The Steam launch option must be cleared by hand (the script says how).
# Pass the game folder (the one containing SongsOfConquest.app) if it is not in Steam's usual
# place.
# Options: --purge (also remove the settings file), --yes (no confirmation).
set -eu
# --help prints the comment block above, up to this line.

game_dir="$HOME/Library/Application Support/Steam/steamapps/common/SongsOfConquest"
PURGE=0; YES=0
for arg in "$@"; do
    case "$arg" in
        --purge) PURGE=1 ;;
        --yes) YES=1 ;;
        -h|--help) sed -n '2,/^set -eu$/{/^set -eu$/!p;}' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        -*) echo "unknown option: $arg (try --help)" >&2; exit 2 ;;
        *) game_dir="$arg" ;;
    esac
done

if [ ! -d "$game_dir/SongsOfConquest.app" ]; then
    echo "Songs of Conquest was not found at: $game_dir" >&2
    echo "Pass the game folder (the one containing SongsOfConquest.app) as the argument." >&2
    exit 1
fi

if [ "$YES" != 1 ]; then
    printf 'Remove the accessibility mod from %s? [y/N] ' "$game_dir"
    read -r answer
    case "$answer" in y|Y|yes|YES) ;; *) echo "nothing removed"; exit 0 ;; esac
fi

remove() {
    if [ -e "$1" ] || [ -L "$1" ]; then
        rm -rf "$1"; echo "removed $1"
    fi
}

bepinex="$game_dir/BepInEx"
remove "$bepinex/core"
remove "$bepinex/cache"
remove "$bepinex/plugins/SongsOfConquestAccess"
remove "$bepinex/config/SongsOfConquestAccess"
remove "$bepinex/config/BepInEx.cfg"
remove "$bepinex/LogOutput.log"
remove "$bepinex/MacShim.log"
settings="$bepinex/config/songs.of.conquest.access.cfg"
if [ "$PURGE" = 1 ]; then
    remove "$settings"
elif [ -f "$settings" ]; then
    echo "kept the settings file $settings (use --purge to remove it)"
fi
# The folders BepInEx made, only when nothing else is left in them.
for dir in "$bepinex/plugins" "$bepinex/patchers" "$bepinex/config" "$bepinex"; do
    rmdir "$dir" 2>/dev/null || true
done
# .doorstop_version and the Prism notices came with earlier versions of the mod.
for file in libdoorstop.dylib .doorstop_version libprism.dylib run-modded.sh \
    SongsOfConquestModded.app prism-NOTICE.txt prism-LICENSES; do
    remove "$game_dir/$file"
done

echo
echo "Finally, clear the game's launch options in Steam: right-click Songs of Conquest,"
echo "Properties, General, Launch Options. Otherwise Steam keeps starting the game through"
echo "the removed launcher and the launch fails."
