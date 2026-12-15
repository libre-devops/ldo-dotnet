# ldo-dotnet: every task goes through here. `just` alone lists them.

set shell := ["bash", "-euo", "pipefail", "-c"]

export DOTNET_CLI_TELEMETRY_OPTOUT := "1"
export DOTNET_NOLOGO := "1"
export TESTINGPLATFORM_TELEMETRY_OPTOUT := "1"

solution := "LibreDevOps.Ldo.slnx"
linux := "LibreDevOps.Ldo.Linux.slnf"

# Build output goes to artifacts/ here, or to the folder LDO_ARTIFACTS names.
out := env("LDO_ARTIFACTS", justfile_directory() / "artifacts")
props := "-p:ArtifactsPath=" + out

# List the recipes.
default:
    @just --list --unsorted

# Build every project, the Windows ones too (they build on Linux and run on Windows).
build:
    dotnet build {{ solution }} {{ props }}

# Run the tests that run here. `just test Core` runs one project's tests.
test name="":
    if [ -z "{{ name }}" ]; then dotnet test --solution {{ linux }} {{ props }}; else dotnet test --project tests/LibreDevOps.Ldo.{{ name }}.Tests {{ props }}; fi

# Run the WPF tests on Windows. No window is shown.
test-windows:
    dotnet build tests/LibreDevOps.Ldo.Desktop.Tests {{ props }}
    eng/windows-tests.sh "{{ out }}"

# Format the code.
fmt:
    dotnet format {{ solution }}

# Fail if the code is not formatted.
fmt-check:
    dotnet format {{ solution }} --verify-no-changes

# Build the app and start it. Shows the window.
run *args:
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }}
    eng/run.sh "{{ out }}" {{ args }}

# Start the app over the made-up tenant: no sign-in, nothing real.
demo *args:
    just run --demo {{ args }}

# Everything that must pass before a change is called done.
check: fmt-check build test test-windows
