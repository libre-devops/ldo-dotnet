#!/usr/bin/env bash
# Starts the app on Windows. This shows the window.
# Usage: eng/run.sh <artifacts folder> [arguments for the app]
set -euo pipefail

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
# shellcheck source=eng/windows.sh
source "$here/windows.sh"

out=$1
shift
app=$(windows_copy "$out/bin/LibreDevOps.Ldo.Desktop/debug_win-x64" app)
windows_dotnet "$app/LibreDevOps.Ldo.Desktop.dll" "$@"
