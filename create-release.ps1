<#
Makes a release of the version in soc-access\soc-access.csproj, start to finish: checks that
everything is ready, runs the tests, builds the Windows and macOS zips and the Windows installer,
writes loadstone-release.json, then pushes main and the tag and publishes the GitHub release.
Nothing is pushed or published unless every build succeeded. Run it again after a failure.

    .\create-release.ps1              the whole release
    .\create-release.ps1 -BuildOnly   everything up to the push, to check the files in releases\

The macOS installer is not built here: put it at releases\SongsOfConquestAccessInstaller.dmg
first (docs\releasing.md).
#>
param(
    [switch]$BuildOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Fail {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Message
    )

    [Console]::Error.WriteLine($Message)
    exit 1
}

function Invoke-Checked {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Description,

        [Parameter(Mandatory = $true)]
        [scriptblock]$Command
    )

    & $Command
    if ($LASTEXITCODE -ne 0) {
        Fail "$Description failed with exit code $LASTEXITCODE."
    }
}

function Get-ChangelogSection {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ChangelogPath,

        [Parameter(Mandatory = $true)]
        [string]$ReleaseTitle
    )

    $lines = Get-Content -LiteralPath $ChangelogPath -Encoding UTF8
    $heading = "## $ReleaseTitle"
    $startIndex = -1

    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i].Trim() -eq $heading) {
            $startIndex = $i
            break
        }
    }

    if ($startIndex -lt 0) {
        Fail "Could not find changelog section '$heading' in $ChangelogPath."
    }

    $endIndex = $lines.Count
    for ($i = $startIndex + 1; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^##\s+') {
            $endIndex = $i
            break
        }
    }

    $sectionLines = @()
    if ($endIndex -gt ($startIndex + 1)) {
        $sectionLines = $lines[($startIndex + 1)..($endIndex - 1)]
    }

    $section = ($sectionLines -join [Environment]::NewLine).Trim()
    if ([string]::IsNullOrWhiteSpace($section)) {
        Fail "Changelog section '$heading' is empty."
    }

    return $section
}

$scriptDir = $PSScriptRoot
$releaseDir = Join-Path $scriptDir "releases"
$changelogPath = Join-Path $scriptDir "docs_src\src\changelog.md"

[xml]$project = Get-Content -LiteralPath (Join-Path $scriptDir "soc-access\soc-access.csproj")
$version = $project.Project.PropertyGroup |
    ForEach-Object { if ($_["Version"]) { $_["Version"].InnerText } } |
    Select-Object -First 1
# Loadstone reads versions as semver, which has three parts.
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    Fail "The version in soc-access.csproj must have three parts, such as 1.1.0; it is '$version'."
}
$tag = "v$version"
$releaseTitle = "V$version"

$zipPath = Join-Path $releaseDir "SongsOfConquestAccess-Windows-$tag.zip"
$macZipPath = Join-Path $releaseDir "SongsOfConquestAccess-macOS-$tag.zip"
$installerPath = Join-Path $releaseDir "SongsOfConquestAccessInstaller.exe"
$macInstallerPath = Join-Path $releaseDir "SongsOfConquestAccessInstaller.dmg"
$loadstoneManifestPath = Join-Path $releaseDir "loadstone-release.json"
$notesFile = Join-Path ([System.IO.Path]::GetTempPath()) "SongsOfConquestAccess-$tag-release-notes.md"

Push-Location $scriptDir
try {
    # Everything that can be wrong is checked before the builds, which take minutes.
    $releaseNotes = Get-ChangelogSection -ChangelogPath $changelogPath -ReleaseTitle $releaseTitle

    if (-not (Test-Path -LiteralPath $macInstallerPath -PathType Leaf)) {
        Fail "macOS installer not found: $macInstallerPath (docs\releasing.md says how it is made)."
    }

    if (-not $BuildOnly) {
        if ($null -eq (Get-Command gh -ErrorAction SilentlyContinue)) {
            Fail "GitHub CLI executable 'gh' was not found on PATH."
        }
        Invoke-Checked "GitHub sign-in check" { & gh auth status }

        $branch = & git branch --show-current
        if ($branch -ne "main") {
            Fail "Releases are made from main; the current branch is '$branch'."
        }
        $changes = & git status --porcelain --untracked-files=no
        if ($changes) {
            Fail "There are uncommitted changes:$([Environment]::NewLine)$($changes -join [Environment]::NewLine)"
        }
        Invoke-Checked "Fetching origin" { & git fetch origin main --tags }
        & git merge-base --is-ancestor origin/main HEAD
        if ($LASTEXITCODE -ne 0) {
            Fail "origin/main has commits this checkout lacks; pull first."
        }

        # A tag on this commit is left from an earlier try; anywhere else the version is taken.
        $head = & git rev-parse HEAD
        $tagged = & git rev-parse --verify --quiet "refs/tags/$tag^{commit}"
        if ($tagged -and $tagged -ne $head) {
            Fail "Tag '$tag' already exists on another commit; set a new version in soc-access.csproj."
        }
    }

    & (Join-Path $scriptDir "build-installer.ps1")
    Invoke-Checked "Tests" {
        & dotnet test (Join-Path $scriptDir "soc-access\tests\SongsOfConquestAccess.Tests.csproj") -v:quiet /p:DeployToGame=false
    }
    & (Join-Path $scriptDir "build_release.ps1")

    # Without a byte-order mark, which Loadstone would keep as part of the notes.
    [System.IO.File]::WriteAllText($notesFile, $releaseNotes)
    & (Join-Path $scriptDir "package-loadstone.ps1") -Version $version -NotesFile $notesFile

    if ($BuildOnly) {
        Write-Host "Built the files for $tag in $releaseDir; nothing was pushed or published."
        return
    }

    if (-not $tagged) {
        Invoke-Checked "Tagging" { & git -c tag.gpgsign=false tag -a $tag -m $releaseTitle }
    }
    # Loadstone reads loadstone-packages from main, so it goes up with the tag.
    Invoke-Checked "Pushing main and $tag" { & git push --atomic origin main "refs/tags/$tag" }
    Invoke-Checked "GitHub release creation" {
        & gh release create $tag $zipPath $macZipPath $installerPath $macInstallerPath $loadstoneManifestPath --verify-tag --title $releaseTitle --notes-file $notesFile
    }
}
finally {
    if (Test-Path -LiteralPath $notesFile) {
        Remove-Item -LiteralPath $notesFile -Force
    }
    Pop-Location
}
