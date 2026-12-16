#!/bin/sh
# macOS twin of decompile.ps1: refresh decompiled/ from the Mac game bundle.
#
#   ./decompile.sh
#
# Like the Windows script, it decompiles the assemblies whose .dll copies already sit in
# decompiled/ (the set the mod references), and only those whose bytes changed since the last
# run; a first run seeds the set from the assemblies soc-access.csproj references. The game's
# managed folder is inside the .app bundle. Needs ilspycmd (dotnet tool install -g ilspycmd).
set -eu

root="$(cd "$(dirname "$0")" && pwd)"
game_dir="$(sed -n 's/.*<GameDir>\(.*\)<\/GameDir>.*/\1/p' "$root/soc-access/GamePaths.props" \
    | sed "s|\$(HOME)|$HOME|" | grep '^/' | head -1 || true)"
[ -n "$game_dir" ] || { echo "no macOS GameDir in soc-access/GamePaths.props" >&2; exit 1; }
managed="$game_dir/SongsOfConquest.app/Contents/Resources/Data/Managed"
[ -d "$managed" ] || { echo "game managed assemblies folder not found: $managed" >&2; exit 1; }
command -v ilspycmd >/dev/null 2>&1 || { echo "ilspycmd was not found on PATH" >&2; exit 1; }

out="$root/decompiled"
mkdir -p "$out"
names="$(ls "$out"/*.dll 2>/dev/null | xargs -n1 basename 2>/dev/null | sed 's/\.dll$//' || true)"
if [ -z "$names" ]; then
    # Seed from the project's references plus the input system the input layer sits on.
    names="$(sed -n 's/.*<HintPath>\$(GameManagedDir)[\\/]\(.*\)\.dll<\/HintPath>.*/\1/p' "$root/soc-access/soc-access.csproj" | sort -u)"
fi

updated=0
for name in $names; do
    src="$managed/$name.dll"
    [ -f "$src" ] || { echo "game assembly not found: $src" >&2; exit 1; }
    if [ -f "$out/$name.dll" ] && cmp -s "$src" "$out/$name.dll"; then
        continue
    fi
    cp "$src" "$out/$name.dll"
    rm -rf "$out/$name"
    echo "Decompiling $name.dll -> $out/$name"
    ilspycmd -p --nested-directories --disable-updatecheck -o "$out/$name" "$out/$name.dll"
    updated=$((updated + 1))
done
echo "Decompiled $updated updated DLL(s)."
