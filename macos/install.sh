#!/bin/sh
# Installs Songs of Conquest Access next to the game's .app on macOS. Run it from the unzipped
# release folder, in Terminal:
#
#   ./install.sh
#
# or, if the game is not in Steam's usual place, pass the game folder (the one that CONTAINS
# SongsOfConquest.app):
#
#   ./install.sh "/path/to/SongsOfConquest"
#
# It copies BepInEx's core, the mod, the launcher (a script and the app bundle Steam is pointed
# at) and the Doorstop and Prism libraries next to the .app, clears macOS's quarantine flag (a
# downloaded library is refused without that), and prints the launch option to paste into
# Steam. Running it again over an existing install is fine: it overwrites the mod with this
# version and keeps your settings. ./uninstall.sh removes it again.
set -eu

here=$(cd "$(dirname "$0")" && pwd)
game_dir="${1:-$HOME/Library/Application Support/Steam/steamapps/common/SongsOfConquest}"

if [ ! -d "$game_dir/SongsOfConquest.app" ]; then
    echo "Songs of Conquest was not found at: $game_dir" >&2
    echo "Pass the game folder (the one containing SongsOfConquest.app) as the argument:" >&2
    echo "  ./install.sh \"/path/to/SongsOfConquest\"" >&2
    exit 1
fi

echo "Installing into: $game_dir"
mkdir -p "$game_dir/BepInEx"
# The mod's own files are replaced whole; the player's config folder is merged so the settings
# file survives an update.
rm -rf "$game_dir/BepInEx/core" "$game_dir/BepInEx/plugins/SongsOfConquestAccess"
cp -R "$here/BepInEx/core" "$game_dir/BepInEx/"
mkdir -p "$game_dir/BepInEx/plugins" "$game_dir/BepInEx/config"
cp -R "$here/BepInEx/plugins/SongsOfConquestAccess" "$game_dir/BepInEx/plugins/"
cp -R "$here/BepInEx/config/." "$game_dir/BepInEx/config/"
for file in libdoorstop.dylib libprism.dylib; do
    cp "$here/$file" "$game_dir/"
done
# Left by earlier versions of the mod; the license texts are in this folder's licenses/.
rm -rf "$game_dir/.doorstop_version" "$game_dir/prism-NOTICE.txt" "$game_dir/prism-LICENSES"
install -m 755 "$here/run-modded.sh" "$game_dir/run-modded.sh"
# The app bundle Steam's launch option names: Steam spawns a script launch option as x86_64,
# which needs Rosetta, but opens a bundle through LaunchServices natively (the header of
# run-modded.sh says more).
rm -rf "$game_dir/SongsOfConquestModded.app"
cp -R "$here/SongsOfConquestModded.app" "$game_dir/SongsOfConquestModded.app"
chmod 755 "$game_dir/SongsOfConquestModded.app/Contents/MacOS/run-modded"

# A file that arrived in a browser download carries the quarantine flag, and cp keeps it;
# cleared here so the game may load the libraries. Harmless where nothing is flagged.
xattr -dr com.apple.quarantine "$game_dir" 2>/dev/null || true

echo ""
echo "Installed. One step remains, in Steam:"
echo "right-click Songs of Conquest, Properties, General, Launch Options, and paste this line"
echo "(including the quotes):"
echo ""
echo "\"$game_dir/SongsOfConquestModded.app\" %command%"
echo ""
echo "Then launch from Steam. The mod announces itself once the main menu is up; README.md in"
echo "this folder says how speech and the keys work on a Mac."
