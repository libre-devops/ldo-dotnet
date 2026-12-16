# Lays the published app out as an MSIX package and packs it with the Windows SDK's MakeAppx,
# which checks the manifest as it packs. The package is not signed: the Store signs what it is
# given, and a package for anywhere else is signed apart from this script.
# Usage: eng/msix.ps1 -App <the app published with its runtime> -Out <the .msix to write>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $App,
    [Parameter(Mandatory)] [string] $Out
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'windows-sdk.ps1')

$props = Get-Content -Raw (Join-Path $root 'Directory.Build.props')
if ($props -notmatch '<Version>(\d+)\.(\d+)\.(\d+)') { throw 'Directory.Build.props says no <Version>.' }
# The Store wants the fourth part 0, and a suffix such as -beta.1 has no place in a package's version.
$version = "$($Matches[1]).$($Matches[2]).$($Matches[3]).0"

$layout = Join-Path ([IO.Path]::GetTempPath()) "ldo-msix-$([guid]::NewGuid())"
New-Item -ItemType Directory $layout | Out-Null
try {
    # The app as published, without its debugging symbols.
    Copy-Item -Recurse -Path (Join-Path $App '*') -Destination $layout -Exclude '*.pdb'
    Copy-Item -Recurse -Path (Join-Path $root 'packaging/msix/Assets') -Destination (Join-Path $layout 'Assets')
    $template = Get-Content -Raw (Join-Path $root 'packaging/msix/AppxManifest.xml')
    $manifest = [regex]::Replace($template, '(<Identity\b[^>]*?\bVersion=")0\.0\.0\.0(")', "`${1}$version`${2}")
    if ($manifest -eq $template) { throw 'The manifest has no Identity Version="0.0.0.0" to fill in.' }
    [IO.File]::WriteAllText((Join-Path $layout 'AppxManifest.xml'), $manifest, [Text.UTF8Encoding]::new($false))

    & (Find-WindowsSdkTool 'makeappx.exe') pack /d $layout /p $Out /o
    if ($LASTEXITCODE -ne 0) { throw "MakeAppx could not pack the app (exit code $LASTEXITCODE)." }
    Write-Host "Packed ldo-dotnet $version into $Out"
}
finally {
    Remove-Item -Recurse -Force $layout
}
