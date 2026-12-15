#!/usr/bin/env bash
# Starts the app on Windows. This shows the window.
# Usage: eng/run.sh <artifacts folder> [arguments for the app]
set -euo pipefail

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
# shellcheck source=eng/windows.sh
source "$here/windows.sh"

out=$1
shift
windows_dotnet "$out/bin/LibreDevOps.Ldo.Desktop/debug_win-x64/LibreDevOps.Ldo.Desktop.dll" "$@"
