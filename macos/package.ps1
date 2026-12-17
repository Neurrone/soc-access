<#
Builds the macOS release zip from the Release build build_release.ps1 just made and the
committed macos/bin.

    .\macos\package.ps1 -Version 1.1.0 -Output releases

Writes <Output>\SongsOfConquestAccess-macOS-v<Version>.zip, holding one folder of the same name
with:

    BepInEx\core                BepInEx's macOS core and the Apple Silicon shim, from macos/bin
    BepInEx\plugins             the mod, its loader and mcs.dll, from release-template
    BepInEx\config              BepInEx.cfg and the mod's sounds, translations and battlefield
                                tables, from release-template
    libdoorstop.dylib,          the signed, notarized native libraries from macos/bin, which
    libprism.dylib              sit next to the game's .app
    run-modded.sh,              the launcher and the app bundle Steam's launch option names
    SongsOfConquestModded.app
    install.sh, uninstall.sh    the installer and uninstaller
    licenses\                   third-party license texts
    README.md                   the "Playing on a Mac" page of the manual

It runs wherever PowerShell and git run, the Windows release machine included: nothing native
is built here. macos/bin is filled on a Mac by macos/sign-binaries.sh, and the zip entries
carry Unix permissions, so the scripts keep their executable bit even when the zip is made on
Windows.
#>
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$Output
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$template = Join-Path $root "release-template"
$executables = @("install.sh", "uninstall.sh", "run-modded.sh", "run-modded")

function Fail([string]$message) {
    throw "error: $message"
}

function Invoke-Git {
    $output = & git -C $root @args
    if ($LASTEXITCODE -ne 0) {
        Fail "git $args failed"
    }
    return $output
}

# The committed files under a folder, as paths relative to the repository root.
function Tracked([string]$prefix) {
    return @(Invoke-Git ls-files -- $prefix | Where-Object { $_ })
}

function Check-Binaries {
    $source = Join-Path $root "macos/bin/SOURCE"
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        Fail "macos/bin/SOURCE is missing; run macos/sign-binaries.sh on a Mac and commit macos/bin"
    }
    $built = (Get-Content -LiteralPath $source | Where-Object { $_ -like "macshim *" } | Select-Object -First 1)
    $shim = (Invoke-Git rev-parse "HEAD:soc-access/macshim").Trim()
    if ($null -eq $built -or $built.Substring("macshim ".Length).Trim() -ne $shim) {
        Fail ("macos/bin was built from $built, but this commit's soc-access/macshim is $shim; " +
            "run macos/sign-binaries.sh on a Mac and commit macos/bin")
    }
}

# A zip written on Windows says "made by MS-DOS", and unzip and the Finder then ignore the
# permission bits. Rewrite the host byte of every central directory entry to Unix (3).
function Set-UnixHost([string]$zipPath) {
    $bytes = [System.IO.File]::ReadAllBytes($zipPath)
    $eocd = -1
    for ($i = $bytes.Length - 22; $i -ge 0; $i--) {
        if ([BitConverter]::ToUInt32($bytes, $i) -eq 0x06054b50) { $eocd = $i; break }
    }
    if ($eocd -lt 0) { Fail "no end of central directory record in $zipPath" }
    $count = [BitConverter]::ToUInt16($bytes, $eocd + 10)
    $offset = [int][BitConverter]::ToUInt32($bytes, $eocd + 16)
    for ($n = 0; $n -lt $count; $n++) {
        if ([BitConverter]::ToUInt32($bytes, $offset) -ne 0x02014b50) {
            Fail "central directory entry $n of $zipPath is malformed"
        }
        $bytes[$offset + 5] = 3
        $nameLength = [BitConverter]::ToUInt16($bytes, $offset + 28)
        $extraLength = [BitConverter]::ToUInt16($bytes, $offset + 30)
        $commentLength = [BitConverter]::ToUInt16($bytes, $offset + 32)
        $offset += 46 + $nameLength + $extraLength + $commentLength
    }
    [System.IO.File]::WriteAllBytes($zipPath, $bytes)
}

Check-Binaries

$name = "SongsOfConquestAccess-macOS-v$Version"
# Archive path -> file on disk.
$entries = [ordered]@{}
function Add-Entry([string]$archivePath, [string]$file) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        Fail "missing: $file"
    }
    $entries[$archivePath] = $file
}

foreach ($path in Tracked "macos/bin") {
    $relative = $path.Substring("macos/bin/".Length)
    if ($relative -eq "SOURCE") { continue }
    # The shim is BepInEx's preloader stand-in, so it lives in BepInEx/core.
    if ($relative -like "*MacShim*") { $relative = "BepInEx/core/$relative" }
    Add-Entry $relative (Join-Path $root $path)
}

# The Release build, as build_release.ps1 left it in release-template; never the pdbs.
$plugins = "BepInEx/plugins/SongsOfConquestAccess"
foreach ($file in @("SongsOfConquest.Access.dll", "SongsOfConquest.Access.Loader.dll", "mcs.dll", "mcs-NOTICE.txt")) {
    Add-Entry "$plugins/$file" (Join-Path $template "$plugins/$file")
}
Add-Entry "BepInEx/config/BepInEx.cfg" (Join-Path $template "BepInEx/config/BepInEx.cfg")
$configDir = Join-Path $template "BepInEx/config/SongsOfConquestAccess"
foreach ($file in Get-ChildItem -LiteralPath $configDir -Recurse -File) {
    $relative = $file.FullName.Substring($configDir.Length + 1).Replace("\", "/")
    Add-Entry "BepInEx/config/SongsOfConquestAccess/$relative" $file.FullName
}

foreach ($path in @("macos/run-modded.sh", "macos/install.sh", "macos/uninstall.sh")) {
    Add-Entry $path.Substring("macos/".Length) (Join-Path $root $path)
}
foreach ($path in Tracked "macos/SongsOfConquestModded.app") {
    Add-Entry $path.Substring("macos/".Length) (Join-Path $root $path)
}
Add-Entry "README.md" (Join-Path $root "docs_src/src/macos.md")

New-Item -ItemType Directory -Force $Output | Out-Null
$zipPath = Join-Path (Resolve-Path -LiteralPath $Output) "$name.zip"
if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}

$stamp = [DateTimeOffset]::new(2020, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($archivePath in ($entries.Keys | Sort-Object)) {
        $file = $entries[$archivePath]
        $data = [System.IO.File]::ReadAllBytes($file)
        $leaf = [System.IO.Path]::GetFileName($archivePath)
        $executable = $executables -contains $leaf
        if ($executable -and ([System.Text.Encoding]::ASCII.GetString($data)).Contains("`r`n")) {
            Fail "$file has CRLF line endings; .gitattributes must keep shell scripts LF"
        }
        $entry = $zip.CreateEntry("$name/$archivePath", [System.IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = $stamp
        $mode = if ($executable) { 0x1ED } else { 0x1A4 }  # 0755, 0644
        # A regular file (0100000) with that mode, in the high 16 bits.
        $entry.ExternalAttributes = [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32](((0x8000 -bor $mode) -shl 16) -band 0xFFFFFFFFL)), 0)
        $stream = $entry.Open()
        try { $stream.Write($data, 0, $data.Length) } finally { $stream.Dispose() }
    }
}
finally {
    $zip.Dispose()
}
Set-UnixHost $zipPath

Write-Host "macOS release zip: $zipPath ($($entries.Count) files)"
