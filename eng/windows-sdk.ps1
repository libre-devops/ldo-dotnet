# Finds a tool of the newest Windows SDK installed, such as makeappx.exe or signtool.exe.
function Find-WindowsSdkTool([string] $Name) {
    $bin = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $found = Get-ChildItem -Path $bin -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' -and (Test-Path (Join-Path $_.FullName "x64\$Name")) } |
        Sort-Object { [version]$_.Name } -Descending |
        Select-Object -First 1
    if (-not $found) { throw "$Name was not found: it comes with the Windows SDK." }
    return Join-Path $found.FullName "x64\$Name"
}
