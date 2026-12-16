#!/usr/bin/env bash
# Runs the UI tests on this machine's Windows, as CI does: each starts the demo and drives it with
# the real mouse and keyboard, so they take both for a few minutes. Click into another program and
# the test under way stops rather than type into it. Pictures of the app's window go to <out>/ui.
# Usage: eng/ui-tests.sh <artifacts folder> [arguments for the test runner]
set -euo pipefail

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
# shellcheck source=eng/windows.sh
source "$here/windows.sh"

out=$1
shift
tests="$(windows_copy "$out/bin/LibreDevOps.Ldo.Desktop.UiTests/debug_win-x64" ui-tests)/LibreDevOps.Ldo.Desktop.UiTests.exe"
export LDO_UI_RUN=1
export LDO_UI_APP
LDO_UI_APP="$(windows_copy "$out/bin/LibreDevOps.Ldo.Desktop/debug_win-x64" ui-app)/LibreDevOps.Ldo.Desktop.exe"
export LDO_UI_SHOTS="$out/ui"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1
if command -v wslpath > /dev/null 2>&1; then
    # A variable reaches a Windows program only if WSLENV names it; /p turns a path into Windows'.
    export WSLENV="${WSLENV:+$WSLENV:}LDO_UI_RUN:LDO_UI_APP/p:LDO_UI_SHOTS/p:DOTNET_CLI_TELEMETRY_OPTOUT:DOTNET_NOLOGO:TESTINGPLATFORM_TELEMETRY_OPTOUT"
    # Windows cannot start in a Linux folder, so start from the Windows drive.
    (cd /mnt/c && "$tests" "$@")
else
    "$tests" "$@"
fi
