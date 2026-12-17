<#
Downloads the installers the "Build installers" workflow last built into releases\:
SongsOfConquestAccessInstaller.exe and SongsOfConquestAccessInstaller.dmg. Refuses when the
profile or the workflow has changed since that run.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$releaseDir = Join-Path $PSScriptRoot "releases"
$workflow = "build-installers.yml"

Push-Location $PSScriptRoot
try {
    $json = & gh run list --workflow $workflow --status success --limit 1 --json databaseId,headSha
    if ($LASTEXITCODE -ne 0) {
        throw "Could not list the runs of $workflow"
    }
    $run = $json | ConvertFrom-Json | Select-Object -First 1
    if ($null -eq $run) {
        throw "No successful run of $workflow; start one with: gh workflow run $workflow"
    }

    & git diff --quiet $run.headSha -- installer/profile.json ".github/workflows/$workflow"
    if ($LASTEXITCODE -ne 0) {
        throw "The installers were built from $($run.headSha), and the profile or workflow differs from it (or the commit is not fetched); push and run: gh workflow run $workflow"
    }

    New-Item -ItemType Directory -Force $releaseDir | Out-Null
    foreach ($file in @("SongsOfConquestAccessInstaller.exe", "SongsOfConquestAccessInstaller.dmg")) {
        $path = Join-Path $releaseDir $file
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    & gh run download $run.databaseId --name installer-windows --name installer-macos --dir $releaseDir
    if ($LASTEXITCODE -ne 0) {
        throw "Could not download the installers of run $($run.databaseId)"
    }
    # With more than one artifact, gh puts each in a folder of its own.
    foreach ($folder in @("installer-windows", "installer-macos")) {
        $from = Join-Path $releaseDir $folder
        Move-Item -Path (Join-Path $from "*") -Destination $releaseDir -Force
        Remove-Item -LiteralPath $from
    }
    Write-Host "Installers of run $($run.databaseId) are in $releaseDir"
}
finally {
    Pop-Location
}
