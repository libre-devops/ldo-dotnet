# Proves an MSIX package installs and the app starts from it, on a throwaway machine such as a CI
# runner: never on a person's own. The package is signed with a certificate made for this run,
# trusted on this machine for the run, and both are removed at the end, with the app.
# Usage: eng/msix-try.ps1 -Package <the unsigned .msix>
[CmdletBinding()]
param([Parameter(Mandatory)] [string] $Package)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $env:CI) { throw 'This installs a package and trusts a certificate: it runs on a CI runner only.' }
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'windows-sdk.ps1')

[xml] $manifest = Get-Content -Raw (Join-Path $root 'packaging/msix/AppxManifest.xml')
$identity = $manifest.Package.Identity
$executable = [IO.Path]::GetFileNameWithoutExtension($manifest.Package.Applications.Application.Executable)

# A code signing certificate whose subject is the manifest's publisher, as a package's must be.
$certificate = New-SelfSignedCertificate -Type Custom -Subject $identity.Publisher -KeyUsage DigitalSignature `
    -FriendlyName 'ldo-dotnet CI package check' -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
$public = Join-Path ([IO.Path]::GetTempPath()) "ldo-msix-$([guid]::NewGuid()).cer"
$signed = Join-Path ([IO.Path]::GetTempPath()) "ldo-msix-$([guid]::NewGuid()).msix"
$trusted = $null
$installed = $null
$app = $null
try {
    Copy-Item $Package $signed
    & (Find-WindowsSdkTool 'signtool.exe') sign /fd SHA256 /sha1 $certificate.Thumbprint $signed
    if ($LASTEXITCODE -ne 0) { throw "SignTool could not sign the package (exit code $LASTEXITCODE)." }
    Export-Certificate -Cert $certificate -FilePath $public | Out-Null
    $trusted = Import-Certificate -FilePath $public -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople'

    Add-AppxPackage -Path $signed
    $installed = Get-AppxPackage -Name $identity.Name
    if (-not $installed) { throw "The package installed, but Windows does not list $($identity.Name)." }
    Write-Host "Installed $($installed.PackageFullName)"

    # Started as the Start menu starts it, so it runs with the package's identity.
    Start-Process "shell:AppsFolder\$($installed.PackageFamilyName)!App"
    $deadline = (Get-Date).AddSeconds(30)
    while (-not ($app = Get-Process -Name $executable -ErrorAction SilentlyContinue) -and (Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 1
    }
    if (-not $app) { throw 'The app did not start from the package.' }
    # Still running a while later: it got past its first page without failing.
    Start-Sleep -Seconds 10
    if ($app | ForEach-Object { $_.Refresh(); $_.HasExited } | Where-Object { $_ }) { throw 'The app started from the package, then stopped.' }
    Write-Host "The app is running from the package (process $($app.Id -join ', '))."
}
finally {
    if ($app) { $app | Stop-Process -Force -ErrorAction SilentlyContinue }
    if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName }
    if ($trusted) { Remove-Item -Path "Cert:\LocalMachine\TrustedPeople\$($trusted.Thumbprint)" }
    Remove-Item -Path "Cert:\CurrentUser\My\$($certificate.Thumbprint)"
    Remove-Item -Path $public, $signed -ErrorAction SilentlyContinue
}
