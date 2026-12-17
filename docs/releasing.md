# Releasing

Players install the mod with [Loadstone](https://github.com/bradjrenshaw/loadstone), either through the installers attached to each release, which are Loadstone showing only this mod, or through the Loadstone mod manager. Both do the same thing: they read the packages on the default branch and `loadstone-release.json` from the latest release, and install the zip for the player's platform.

## Files

- `loadstone-packages/songs-of-conquest.json`: how to find the game and its user data.
- `loadstone-packages/songs-of-conquest-access.json`: the install, launch and uninstall steps. Its text is translated into every language the mod has. A file added at the top level of a release zip is installed only if a route names it. Loadstone's `SPEC.md` describes the format.
- `installer/profile.json`: the settings baked into the installers.
- `.github/workflows/build-installers.yml`: builds both installers on GitHub from a pinned Loadstone commit.
- `fetch-installers.ps1`, `build_release.ps1`, `package-loadstone.ps1`, `create-release.ps1`: the steps below.

`BepInEx.cfg` is not installed from the zip: the install sets only `HideManagerGameObject` in it, so a player's changes survive, and BepInEx fills in the rest. A change to `release-template/BepInEx/config/BepInEx.cfg` reaches only manual installations unless the install step sets it too.

## Building the installers

Needed the first time, and when the profile or the pinned Loadstone commit changes. An installer downloads the mod, so a new mod version does not need new ones.

1. Push the change, then run `gh workflow run build-installers.yml` and wait for it to finish.
2. Run `.\fetch-installers.ps1` to download them into `releases\`.

To move to another Loadstone commit, change it in both places in the workflow and check the same commit out in `..\loadstone`.

The macOS installer is signed and notarized only when the repository has these secrets; without them macOS blocks it on first open: `MACOS_CERTIFICATE_P12` (the Developer ID Application certificate and key, base64), `MACOS_CERTIFICATE_PASSWORD`, `MACOS_NOTARY_KEY` (the App Store Connect API key's text), `MACOS_NOTARY_KEY_ID` and `MACOS_NOTARY_ISSUER`.

## Making a release

1. Set the version in `soc-access/soc-access.csproj` and finish its section in `docs_src/src/changelog.md`.
2. Run `.\build_release.ps1`, which builds the Windows and macOS zips.
3. Commit, tag `v<version>`, and push both. The packages on the default branch must match the release.
4. Run `.\create-release.ps1 v<version>`. It writes `loadstone-release.json` through `package-loadstone.ps1`, which needs Rust and the Loadstone checkout at the pinned commit, and creates the GitHub release with the zips, the installers and that file.

The Windows zip must not be named `SongsOfConquestAccess-v<version>.zip`: the installer used up to v1.0.2 looks for that name and would install the new version without Loadstone.
