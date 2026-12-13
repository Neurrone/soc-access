<#
.SYNOPSIS
Renames the Unity product of the second install (SecondGameDir in soc-access\GamePaths.props),
so that copy keeps its saves, settings, logs and PlayerPrefs apart from every other copy on this
machine (docs/second-copy.md).

.DESCRIPTION
Patches productName in <SecondGameDir>\SongsOfConquest_Data\globalgamemanagers in place. The new name
must be exactly as long as the current one: the file stores the string with its length in front
and later offsets point past it. The first run keeps the store's file as globalgamemanagers.orig;
restore-product.ps1 undoes the rename.

.EXAMPLE
.\rename-product.ps1 -Name SongsOfConques2
#>
param([Parameter(Mandatory)][string]$Name)
$ErrorActionPreference = 'Stop'

$props = [xml](Get-Content (Join-Path $PSScriptRoot 'soc-access\GamePaths.props'))
$GameDir = ($props.Project.PropertyGroup | Where-Object { $_.SecondGameDir } | Select-Object -First 1).SecondGameDir
if (-not $GameDir) { throw 'Set SecondGameDir in soc-access\GamePaths.props first (docs/second-copy.md).' }

$file = Join-Path $GameDir 'SongsOfConquest_Data\globalgamemanagers'
if (-not (Test-Path $file)) { throw "No globalgamemanagers under $GameDir." }
if ($Name -notmatch '^[A-Za-z0-9 _-]+$') { throw "Use letters, digits, spaces, '_' or '-' in the name." }
if (Get-Process SongsOfConquest -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and $_.Path.StartsWith($GameDir, [StringComparison]::OrdinalIgnoreCase) }) {
    throw "The game in $GameDir is running; close it first."
}

# Latin-1 maps every byte to one char, so string offsets are byte offsets.
$latin = [Text.Encoding]::GetEncoding(28591)
$bytes = [IO.File]::ReadAllBytes($file)
$text = $latin.GetString($bytes)

# Unity serialises companyName then productName: each a 4-byte little-endian length, the text,
# then zero padding to a multiple of 4. The company name anchors the search.
$company = "`n`0`0`0Lavapotion`0`0"
$at = $text.IndexOf($company, [StringComparison]::Ordinal)
if ($at -lt 0) { throw 'Company name Lavapotion not found; nothing changed.' }
if ($text.IndexOf($company, $at + 1, [StringComparison]::Ordinal) -ge 0) { throw 'Company name found twice; nothing changed.' }
$lengthAt = $at + $company.Length
$length = [BitConverter]::ToInt32($bytes, $lengthAt)
$nameAt = $lengthAt + 4
$current = $latin.GetString($bytes, $nameAt, $length)

if ($current -eq $Name) { "Product name is already '$Name'."; return }
if ($Name.Length -ne $length) {
    throw "The new name must be $length characters long, as '$current' is; '$Name' is $($Name.Length)."
}

$backup = "$file.orig"
# Restoring the original name keeps no backup: one taken now would hold the renamed file.
if ($Name -ne 'SongsOfConquest' -and -not (Test-Path $backup)) { Copy-Item $file $backup }

$latin.GetBytes($Name).CopyTo($bytes, $nameAt)
[IO.File]::WriteAllBytes($file, $bytes)
"Product name '$current' is now '$Name' (offset $nameAt). Its data folder: $env:USERPROFILE\AppData\LocalLow\Lavapotion\$Name"
