# Proves the demo starts and can be clicked about, on a throwaway machine such as a CI runner:
# never on a person's own, as it shows the app's window and types into it. The demo reads the
# made-up tenant as it opens, then Windows' own UI Automation clicks it as a person would: every
# line of the rail, a runbook's right-click menu, a folder named by typing, a note, and the palette. It
# fails at the first step the app stops after, says it failed, or cannot be found.
# Usage: eng/demo-try.ps1 -App <the published app's folder> [-Seconds <how long to watch after>]
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $App,
    [int] $Seconds = 20
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $env:CI) { throw 'This starts the app, shows its window and types into it: it runs on a CI runner only.' }
$executable = Join-Path $App 'LibreDevOps.Ldo.Desktop.exe'
if (-not (Test-Path $executable)) { throw "There is no app at $executable." }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
$A = [Windows.Automation.AutomationElement]
$C = [Windows.Automation.ControlType]
$S = [Windows.Automation.TreeScope]

function Assert-Running([string] $step) {
    if ($demo.HasExited) {
        Get-Content -Raw -ErrorAction SilentlyContinue $errors | Write-Host
        throw "The demo stopped, with exit code $($demo.ExitCode), at: $step"
    }
    $said = Get-Content -Raw -ErrorAction SilentlyContinue $errors
    if ($said -match 'Unhandled exception') {
        Write-Host $said
        throw "The demo said it failed, at: $step"
    }
}

function Get-AppWindows {
    $A::RootElement.FindAll($S::Children, [Windows.Automation.PropertyCondition]::new($A::ProcessIdProperty, $demo.Id))
}

function New-Condition([Windows.Automation.AutomationProperty] $property, $value) {
    [Windows.Automation.PropertyCondition]::new($property, $value)
}

# Looks in every window of the app, as a menu is a window of its own, until the element is there.
function Find-Element([Windows.Automation.Condition] $condition, [string] $what, [string] $step) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        Assert-Running $step
        foreach ($window in Get-AppWindows) {
            $found = $window.FindFirst($S::Descendants, $condition)
            if ($found) { return $found }
        }
        Start-Sleep -Milliseconds 250
    } while ($watch.Elapsed.TotalSeconds -lt 15)
    throw "There is no $what, at: $step"
}

function Find-Row([string] $id, [string] $name, [string] $step) {
    $condition = [Windows.Automation.AndCondition]::new((New-Condition $A::AutomationIdProperty $id), (New-Condition $A::NameProperty $name))
    Find-Element $condition "rail line '$name'" $step
}

function Invoke-Element([Windows.Automation.AutomationElement] $element, [string] $step) {
    $element.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 500
    Assert-Running $step
}

function Invoke-MenuItem([string] $id, [string] $row, [string] $item, [string] $step) {
    $line = Find-Row $id $row $step
    $line.SetFocus()
    [Windows.Forms.SendKeys]::SendWait('+{F10}')
    $condition = [Windows.Automation.AndCondition]::new((New-Condition $A::ControlTypeProperty $C::MenuItem), (New-Condition $A::NameProperty $item))
    Invoke-Element (Find-Element $condition "menu item '$item'" $step) $step
}

function Get-RowNames([Windows.Automation.AutomationElement] $rail, [string] $id) {
    @($rail.FindAll($S::Descendants, (New-Condition $A::AutomationIdProperty $id)) | ForEach-Object { $_.Current.Name } | Select-Object -Unique)
}

# What has the keyboard, the folders, and every folder name box, so a failure says which it was.
function Show-Focus([string] $step) {
    $focused = $A::FocusedElement
    $groups = (Get-RowNames $rail 'RailGroup') -join ', '
    $boxes = @($rail.FindAll($S::Descendants, (New-Condition $A::AutomationIdProperty 'RailFolderName')) | ForEach-Object {
            $value = $_.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
            "'$value' (keyboard $($_.Current.HasKeyboardFocus), off screen $($_.Current.IsOffscreen))"
        }) -join '; '
    Write-Host "At ${step}: the keyboard is with $($focused.Current.ControlType.ProgrammaticName) '$($focused.Current.Name)' ($($focused.Current.AutomationId)) of process $($focused.Current.ProcessId); the demo is $($demo.Id). Folders: $groups. Name boxes: $boxes"
}

# Waits for the element with an automation id to have the keyboard, as a person would type into it.
function Wait-Keyboard([string] $id, [string] $step) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        Assert-Running $step
        $focused = $A::FocusedElement
        if ($focused -and $focused.Current.ProcessId -eq $demo.Id -and $focused.Current.AutomationId -eq $id) { return $focused }
        Start-Sleep -Milliseconds 250
    } while ($watch.Elapsed.TotalSeconds -lt 10)
    Show-Focus $step
    throw "The $id box never took the keyboard, at: $step"
}

# Its own home, so nothing of the runner's is read and nothing is left behind.
$env:LDO_DOTNET_HOME = Join-Path ([IO.Path]::GetTempPath()) "ldo-demo-$([guid]::NewGuid())"
$errors = Join-Path ([IO.Path]::GetTempPath()) "ldo-demo-$([guid]::NewGuid()).txt"
$demo = $null
try {
    $demo = Start-Process $executable -ArgumentList '--demo' -PassThru -RedirectStandardError $errors
    $rail = Find-Element (New-Condition $A::AutomationIdProperty 'Rail') 'rail' 'opening'

    # Every page, then every group closed and opened again, so the lines inside stay in sight.
    $pages = Get-RowNames $rail 'RailPage'
    foreach ($page in $pages) { Invoke-Element (Find-Row 'RailPage' $page "showing $page") "showing $page" }
    foreach ($group in Get-RowNames $rail 'RailGroup') {
        Invoke-Element (Find-Row 'RailGroup' $group "closing $group") "closing $group"
        Invoke-Element (Find-Row 'RailGroup' $group "opening $group") "opening $group"
    }

    Invoke-MenuItem 'RailPage' 'Friday handover' 'Pin to the top' 'pinning a runbook from its menu'
    Invoke-MenuItem 'RailPage' 'Friday handover' 'Unpin' 'unpinning it, which its menu now offers'

    Invoke-MenuItem 'RailPage' 'Windows 11 daily checks' 'Move to a new folder' 'moving a runbook to a new folder'
    $null = Wait-Keyboard 'RailFolderName' 'the new folder name box taking the keyboard'
    [Windows.Forms.SendKeys]::SendWait('Smoke{ENTER}')
    try { $null = Find-Row 'RailGroup' 'Smoke' 'the folder named by typing' }
    catch { Show-Focus 'the folder named by typing'; throw }

    # A note: naming a folder as another is refused with one, which is read out to a screen reader.
    $step = 'a note, from naming a folder as another'
    Invoke-MenuItem 'RailGroup' 'Smoke' 'Rename' $step
    $null = Wait-Keyboard 'RailFolderName' $step
    [Windows.Forms.SendKeys]::SendWait('Weekly{ENTER}')
    $null = Find-Element (New-Condition $A::NameProperty 'There is a folder called Weekly already.') 'note' $step

    $step = 'opening and closing the palette'
    (Find-Row 'RailPage' 'Incidents' $step).SetFocus()
    [Windows.Forms.SendKeys]::SendWait('^k')
    Start-Sleep -Milliseconds 500
    [Windows.Forms.SendKeys]::SendWait('{ESC}')

    # Then left alone a while, as the demo's reads and notes' timers come back.
    Start-Sleep -Seconds $Seconds
    Assert-Running 'left alone'
    Write-Host "The demo opened, showed $($pages.Count) pages from the rail, pinned and unpinned a runbook, made and named a folder, showed a note, opened the palette, and kept running."
}
finally {
    if ($demo -and -not $demo.HasExited) { Stop-Process -Id $demo.Id -Force }
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $env:LDO_DOTNET_HOME, $errors
}
