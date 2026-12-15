#!/usr/bin/env bash
# Shared by the scripts that run something on Windows. From WSL the Windows dotnet is used,
# given a Windows path to a file built here; on Windows itself, dotnet is already the one.
# Usage: source eng/windows.sh; windows_dotnet <assembly.dll> [arguments]

windows_dotnet() {
    local assembly=$1
    shift
    if command -v wslpath > /dev/null 2>&1; then
        # A variable set here reaches a Windows program only if WSLENV names it. Without this
        # the Windows dotnet and the test runner would send their usage data to Microsoft.
        export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1
        export WSLENV="${WSLENV:+$WSLENV:}DOTNET_CLI_TELEMETRY_OPTOUT:DOTNET_NOLOGO:TESTINGPLATFORM_TELEMETRY_OPTOUT"
        local dotnet
        dotnet=$(command -v dotnet.exe || true)
        if [ -z "$dotnet" ]; then
            dotnet="/mnt/c/Program Files/dotnet/dotnet.exe"
        fi
        if [ ! -x "$dotnet" ]; then
            echo "No Windows dotnet was found. Install the .NET 10 Desktop Runtime on Windows." >&2
            return 1
        fi
        # Windows cannot start in a Linux folder, so start from the Windows drive.
        (cd /mnt/c && "$dotnet" "$(wslpath -w "$assembly")" "$@")
    else
        dotnet "$assembly" "$@"
    fi
}
