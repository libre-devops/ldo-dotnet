#!/usr/bin/env bash
# Runs the WPF tests on Windows. No window is shown: the tests draw off screen.
# Usage: eng/windows-tests.sh <artifacts folder> [arguments for the test runner]
set -euo pipefail

here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
# shellcheck source=eng/windows.sh
source "$here/windows.sh"

out=$1
shift
windows_dotnet "$out/bin/LibreDevOps.Ldo.Desktop.Tests/debug/LibreDevOps.Ldo.Desktop.Tests.dll" "$@"
