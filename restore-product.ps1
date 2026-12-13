<#
.SYNOPSIS
Undoes rename-product.ps1: gives the second install (SecondGameDir in
soc-access\GamePaths.props) its original product name back (docs/second-copy.md).

.DESCRIPTION
Patches productName back to SongsOfConquest. When the result matches the globalgamemanagers.orig
backup the rename kept, the backup is removed. The renamed copy's own data folder and registry key
are left in place; docs/second-copy.md says where they are.

.EXAMPLE
.\restore-product.ps1
#>
$ErrorActionPreference = 'Stop'

$props = [xml](Get-Content (Join-Path $PSScriptRoot 'soc-access\GamePaths.props'))
$GameDir = ($props.Project.PropertyGroup | Where-Object { $_.SecondGameDir } | Select-Object -First 1).SecondGameDir
if (-not $GameDir) { throw 'Set SecondGameDir in soc-access\GamePaths.props first (docs/second-copy.md).' }

& (Join-Path $PSScriptRoot 'rename-product.ps1') -Name 'SongsOfConquest'

$file = Join-Path $GameDir 'SongsOfConquest_Data\globalgamemanagers'
$backup = "$file.orig"
if (Test-Path $backup) {
    if ((Get-FileHash $file).Hash -eq (Get-FileHash $backup).Hash) {
        Remove-Item $backup
        'The file matches the store original again; removed the backup.'
    } else {
        "The file differs from $backup (a game update since the rename?); kept the backup. Verify the game in its store to be sure."
    }
}
