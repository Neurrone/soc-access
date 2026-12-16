#!/bin/sh
# Build the Apple Silicon shim, fetch the pinned Prism, Doorstop and BepInEx releases, sign the
# three native libraries with a Developer ID, have Apple notarize them, and put everything the
# macOS release zip needs in macos/bin with the third-party license texts. The release is cut
# on Windows (build_release.ps1), which cannot build or sign these, so it packages macos/bin as
# it is. Run this on a Mac after any change under soc-access/macshim/ or a version bump below,
# once that change is committed, then commit macos/bin.
#
#   SOC_SIGN_IDENTITY   a "Developer ID Application: ..." identity in the keychain
#   SOC_NOTARY_PROFILE  a notarytool keychain profile (xcrun notarytool store-credentials)
#
# macos/bin/SOURCE records the git tree of soc-access/macshim the shim was built from, and the
# versions fetched. macos/package.ps1 refuses to package a shim whose tree differs from the
# packaged commit's, so a shim change cannot be released with an old build.
set -eu
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BIN="$ROOT/macos/bin"
WORK="$ROOT/macos/build"
fail() { echo "error: $*" >&2; exit 1; }

# Pinned releases. Prism is the version speech/PrismNative.cs is bound to (0.18, the registry
# builder); Doorstop 4.6.0 is the first that hooks a Unity 6.3 player on macOS; BepInEx is the
# version the Windows release-template carries.
PRISM_VERSION=v0.18.2
PRISM_SHA256=268cd7aa14e201f3281a35a0e39bd8b7f9085b9e044c2aa49e51ee1556f44062
DOORSTOP_VERSION=4.6.0
DOORSTOP_SHA256=8282e8ec37abc81bbf736d12c315fdb78b0418654fb57be9e40858649953ccb7
BEPINEX_VERSION=5.4.23.5
BEPINEX_SHA256=01c2ae782eb016dfd6c345a18dbd2dcafffb3d9d318449d6486689f426b4a323

[ -n "${SOC_SIGN_IDENTITY:-}" ] || fail "set SOC_SIGN_IDENTITY to a Developer ID Application identity"
[ -n "${SOC_NOTARY_PROFILE:-}" ] || fail "set SOC_NOTARY_PROFILE to a notarytool keychain profile"
# SOURCE must name exactly what is built: no uncommitted or untracked change under the shim.
git -C "$ROOT" diff --quiet HEAD -- soc-access/macshim || fail "soc-access/macshim has uncommitted changes; commit them first"
[ -z "$(git -C "$ROOT" ls-files --others --exclude-standard -- soc-access/macshim)" ] || fail "soc-access/macshim has untracked files"
TREE="$(git -C "$ROOT" rev-parse HEAD:soc-access/macshim)"

rm -rf "$WORK"
mkdir -p "$WORK"

# fetch <url> <sha256> <unpack folder>
fetch() {
    zip="$WORK/$(basename "$1")"
    curl -fsSL -o "$zip" "$1"
    echo "$2  $zip" | shasum -a 256 -c - >/dev/null || fail "checksum mismatch for $1"
    unzip -q "$zip" -d "$3"
}
fetch "https://github.com/ethindp/prism/releases/download/$PRISM_VERSION/prism-macos-universal.zip" "$PRISM_SHA256" "$WORK/prism"
fetch "https://github.com/NeighTools/UnityDoorstop/releases/download/v$DOORSTOP_VERSION/doorstop_macos_release_$DOORSTOP_VERSION.zip" "$DOORSTOP_SHA256" "$WORK/doorstop"
fetch "https://github.com/BepInEx/BepInEx/releases/download/v$BEPINEX_VERSION/BepInEx_macos_universal_$BEPINEX_VERSION.zip" "$BEPINEX_SHA256" "$WORK/bepinex"

# The shim against the BepInEx it ships with, not whatever the game folder holds.
dotnet build "$ROOT/soc-access/macshim/SongsOfConquest.Access.MacShim.csproj" -c Release -v:minimal \
    /p:DeployToGame=false "/p:BepInExCoreDir=$WORK/bepinex/BepInEx/core"
SHIM_OUT="$ROOT/soc-access/macshim/bin/mac/Release"

SIGN="$WORK/sign"
mkdir -p "$SIGN"
cp "$SHIM_OUT/libSongsOfConquest.Access.MacShim.dylib" "$SIGN/"
cp "$WORK/prism/dynamic/release/lib/libprism.dylib" "$SIGN/"
cp "$WORK/doorstop/universal/libdoorstop.dylib" "$SIGN/"
set -- "$SIGN/libSongsOfConquest.Access.MacShim.dylib" "$SIGN/libprism.dylib" "$SIGN/libdoorstop.dylib"

# Notarization requires the hardened runtime and a secure timestamp. The game loads the
# libraries whatever their signature; the signature is for a download macOS will run.
codesign --force --options runtime --timestamp -s "$SOC_SIGN_IDENTITY" "$@"
NZIP="$WORK/notarize.zip"
ditto -c -k --keepParent "$SIGN" "$NZIP"
OUT="$(xcrun notarytool submit "$NZIP" --keychain-profile "$SOC_NOTARY_PROFILE" --wait 2>&1)" || { echo "$OUT" >&2; fail "notarytool failed"; }
echo "$OUT"
# notarytool exits 0 for a rejected submission too; only Accepted counts.
echo "$OUT" | grep -q "status: Accepted" || fail "notarization was not accepted; see xcrun notarytool log <id> --keychain-profile $SOC_NOTARY_PROFILE"
# A dylib cannot be stapled; Gatekeeper checks the ticket online.
codesign --verify --strict --verbose=1 "$@"

rm -rf "$BIN"
mkdir -p "$BIN/BepInEx" "$BIN/licenses"
cp "$@" "$BIN/"
cp "$SHIM_OUT/net472/SongsOfConquest.Access.MacShim.dll" "$BIN/"
# BepInEx's macOS core; its run_bepinex.sh and libdoorstop are not used (run-modded.sh launches
# the game, and Doorstop is the newer one above).
cp -R "$WORK/bepinex/BepInEx/core" "$BIN/BepInEx/core"
cp "$WORK/prism/NOTICE" "$BIN/licenses/prism-NOTICE.txt"
cp -R "$WORK/prism/LICENSES" "$BIN/licenses/prism"
cp "$WORK/doorstop/LICENSE" "$BIN/licenses/doorstop-LICENSE.txt"
cat > "$BIN/SOURCE" <<EOF
macshim $TREE
prism $PRISM_VERSION
doorstop $DOORSTOP_VERSION
bepinex $BEPINEX_VERSION
EOF
rm -rf "$WORK"
echo "macos/bin now holds binaries signed by $SOC_SIGN_IDENTITY and notarized, the shim built from soc-access/macshim tree $TREE; commit macos/bin"
