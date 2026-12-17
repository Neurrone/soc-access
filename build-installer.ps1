<#
Builds releases\SongsOfConquestAccessInstaller.exe: Loadstone with installer\profile.json baked
in, from the checkout beside this repository (..\loadstone), or wherever LOADSTONE_DIR points.
That checkout must be at the commit in installer\loadstone-commit.txt, which the macOS installer
is built from too: running installers compare Loadstone versions to update themselves.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$loadstone = $env:LOADSTONE_DIR
if ([string]::IsNullOrWhiteSpace($loadstone)) {
    $loadstone = Join-Path (Split-Path -Parent $PSScriptRoot) "loadstone"
}
$script = Join-Path $loadstone "scripts\build_windows_app.ps1"
if (-not (Test-Path -LiteralPath $script)) {
    throw "Loadstone checkout not found: $loadstone"
}

$pinned = (Get-Content -LiteralPath (Join-Path $PSScriptRoot "installer\loadstone-commit.txt") -TotalCount 1).Trim()
$head = & git -C $loadstone rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $head -ne $pinned) {
    throw "The Loadstone checkout in $loadstone is at $head; check out $pinned there"
}
$changes = & git -C $loadstone status --porcelain --untracked-files=no
if ($LASTEXITCODE -ne 0 -or $changes) {
    throw "The Loadstone checkout in $loadstone has uncommitted changes"
}

# In a process of its own, because this script's strict mode would apply to Loadstone's too.
& powershell -NoProfile -ExecutionPolicy Bypass -File $script `
    -ProfilePath (Join-Path $PSScriptRoot "installer\profile.json") `
    -Name "SongsOfConquestAccessInstaller" `
    -Out (Join-Path $PSScriptRoot "releases")
if ($LASTEXITCODE -ne 0) {
    throw "Installer build failed with exit code $LASTEXITCODE"
}
