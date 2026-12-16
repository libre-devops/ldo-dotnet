# Proves the demo starts and keeps running, on a throwaway machine such as a CI runner: never on a
# person's own, as it shows the app's window. The demo reads the made-up tenant as it opens, so a
# crash drawing the first page, or in a first read, stops it here, as it would for a person.
# Usage: eng/demo-try.ps1 -App <the published app's folder> [-Seconds <how long to watch>]
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $App,
    [int] $Seconds = 60
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $env:CI) { throw 'This starts the app and shows its window: it runs on a CI runner only.' }
$executable = Join-Path $App 'LibreDevOps.Ldo.Desktop.exe'
if (-not (Test-Path $executable)) { throw "There is no app at $executable." }

# Its own home, so nothing of the runner's is read and nothing is left behind.
$env:LDO_DOTNET_HOME = Join-Path ([IO.Path]::GetTempPath()) "ldo-demo-$([guid]::NewGuid())"
$errors = Join-Path ([IO.Path]::GetTempPath()) "ldo-demo-$([guid]::NewGuid()).txt"
$demo = $null
try {
    $demo = Start-Process $executable -ArgumentList '--demo' -PassThru -RedirectStandardError $errors
    $watched = [Diagnostics.Stopwatch]::StartNew()
    while ($watched.Elapsed.TotalSeconds -lt $Seconds) {
        Start-Sleep -Seconds 1
        if ($demo.HasExited) {
            Get-Content -Raw -ErrorAction SilentlyContinue $errors | Write-Host
            throw "The demo stopped after $([int] $watched.Elapsed.TotalSeconds) seconds, with exit code $($demo.ExitCode)."
        }
    }
    # Still running, but having said it failed, or with no window to show for it, is a failure too.
    $said = Get-Content -Raw -ErrorAction SilentlyContinue $errors
    if ($said -match 'Unhandled exception') {
        Write-Host $said
        throw 'The demo is still running, but has said it failed.'
    }
    $demo.Refresh()
    if ($demo.MainWindowHandle -eq [IntPtr]::Zero) { throw "The demo ran for $Seconds seconds without showing its window." }
    Write-Host "The demo kept running for $Seconds seconds, with its window up."
}
finally {
    if ($demo -and -not $demo.HasExited) { Stop-Process -Id $demo.Id -Force }
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $env:LDO_DOTNET_HOME, $errors
}
