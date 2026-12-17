# Releasing

Players install the mod with [Loadstone](https://github.com/bradjrenshaw/loadstone), either through the installers attached to each release, which are Loadstone showing only this mod, or through the Loadstone mod manager. Both do the same thing: they read the packages on the default branch and `loadstone-release.json` from the latest release, and install the zip for the player's platform.

## Files

- `loadstone-packages/songs-of-conquest.json`: how to find the game and its user data.
- `loadstone-packages/songs-of-conquest-access.json`: the install, launch and uninstall steps. Its text is translated into every language the mod has. A file added at the top level of a release zip is installed only if a route names it. Loadstone's `SPEC.md` describes the format.
- `installer/profile.json`: the settings baked into the installers.
- `installer/loadstone-commit.txt`: the Loadstone commit both installers are built from.
- `create-release.ps1`: the whole release. It runs `build-installer.ps1` (the Windows installer), `build_release.ps1` (the zips) and `package-loadstone.ps1` (`loadstone-release.json`).

`BepInEx.cfg` is not installed from the zip: the install sets only `HideManagerGameObject` in it, so a player's changes survive, and BepInEx fills in the rest. A change to `release-template/BepInEx/config/BepInEx.cfg` reaches only manual installations unless the install step sets it too.

## Making a release

The machine needs the game, Visual Studio with the C++ workload, CMake, Rust, a signed-in `gh`, and a Loadstone checkout at `..\loadstone` (or at `LOADSTONE_DIR`) on the commit in `installer/loadstone-commit.txt`. The first installer build also builds wxWidgets, which takes several minutes.

1. Set the version, in three parts such as 1.1.0, in `soc-access/soc-access.csproj`, finish its section (`## V1.1.0`) in `docs_src/src/changelog.md`, and commit.
2. Have the macOS installer at `releases\SongsOfConquestAccessInstaller.dmg` (below). The one from the last release does unless the profile or the Loadstone commit changed.
3. Run `.\create-release.ps1`. It checks all of the above, runs the tests, builds everything, pushes `main` and the tag, and publishes the release. With `-BuildOnly` it stops before pushing. After a failure, run it again.

## The macOS installer

It is built, signed and notarized on a Mac, from a Loadstone checkout on the commit in `installer/loadstone-commit.txt`. Without signing and notarization macOS blocks it on first open. From the Loadstone checkout, with the signing variables `scripts/build_macos_app.sh` describes:

```sh
scripts/build_macos_app.sh --profile ../soc-access/installer/profile.json \
    --name "Songs of Conquest Access Installer" \
    --bundle-id io.github.neurrone.soc-access.installer \
    --dmg SongsOfConquestAccessInstaller.dmg
```

The bundle id must never change: an installer refuses to update itself to one with another id. An installer downloads the mod, so a new mod version does not need a new one.

The Windows zip must not be named `SongsOfConquestAccess-v<version>.zip`: the installer used up to v1.0.2 looks for that name and would install the new version without Loadstone.
