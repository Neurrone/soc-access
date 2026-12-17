<#
Writes releases\loadstone-release.json, the file Loadstone reads from each GitHub release: the
install steps of loadstone-packages\songs-of-conquest-access.json, with the SHA-256 of the two
release zips and the two installers. create-release.ps1 runs it.

    .\package-loadstone.ps1 -Version 1.1.0 -NotesFile notes.md

It builds Loadstone's command-line tool from the checkout beside this repository (..\loadstone),
or wherever LOADSTONE_DIR points. That checkout must be at the commit the installers were built
from, the loadstone-ref of .github\workflows\build-installers.yml.
#>
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$NotesFile
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$releaseDir = Join-Path $PSScriptRoot "releases"
$loadstone = $env:LOADSTONE_DIR
if ([string]::IsNullOrWhiteSpace($loadstone)) {
    $loadstone = Join-Path (Split-Path -Parent $PSScriptRoot) "loadstone"
}
$cargoToml = Join-Path $loadstone "Cargo.toml"
if (-not (Test-Path -LiteralPath $cargoToml)) {
    throw "Loadstone checkout not found: $loadstone"
}

$workflow = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot ".github\workflows\build-installers.yml")
if ($workflow -notmatch '(?m)^\s*loadstone-ref:\s*([0-9a-f]{40})\s*$') {
    throw "No loadstone-ref commit in build-installers.yml"
}
$pinned = $Matches[1]
if ($workflow -notmatch "build-installer\.yml@$pinned\s") {
    throw "build-installers.yml names two different Loadstone commits"
}
$head = & git -C $loadstone rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $head -ne $pinned) {
    throw "The Loadstone checkout is at $head, but the installers are built from $pinned; check that commit out in $loadstone"
}

# Loadstone reads which platform a zip is for only from the manifest's "packaging" block, and the
# zip names hold the version, so the block is added to a copy of the manifest here.
$packages = Join-Path $PSScriptRoot "loadstone-packages"
$packaging = @{
    artifacts = @(
        @{ file = (Join-Path $releaseDir "SongsOfConquestAccess-Windows-v$Version.zip"); when = @{ platform = "windows" } },
        @{ file = (Join-Path $releaseDir "SongsOfConquestAccess-macOS-v$Version.zip"); when = @{ platform = "macos" } }
    )
} | ConvertTo-Json -Depth 5
$manifest = [System.IO.File]::ReadAllText((Join-Path $packages "songs-of-conquest-access.json")).TrimEnd()
$manifest = $manifest.Substring(0, $manifest.Length - 1).TrimEnd() + ",`n  `"packaging`": $packaging`n}`n"
$work = Join-Path ([System.IO.Path]::GetTempPath()) ("soc-access-loadstone-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $work | Out-Null

try {
    $manifestPath = Join-Path $work "songs-of-conquest-access.json"
    [System.IO.File]::WriteAllText($manifestPath, $manifest)

    $arguments = @(
        "run", "--quiet", "--release", "--locked", "--manifest-path", $cargoToml, "-p", "loadstone-cli", "--",
        "package",
        "--manifest", $manifestPath,
        "--scope", $packages,
        "--version", $Version,
        "--installer", (Join-Path $releaseDir "SongsOfConquestAccessInstaller.exe"),
        "--installer", (Join-Path $releaseDir "SongsOfConquestAccessInstaller.dmg"),
        "--out", (Join-Path $releaseDir "loadstone-release.json")
    )
    if ($NotesFile) {
        $arguments += @("--notes-file", $NotesFile)
    }
    & cargo @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "loadstone package failed with exit code $LASTEXITCODE"
    }
}
finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
