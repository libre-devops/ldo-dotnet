# ldo-dotnet: every task goes through here. `just` alone lists them.

set shell := ["bash", "-euo", "pipefail", "-c"]

export DOTNET_CLI_TELEMETRY_OPTOUT := "1"
export DOTNET_NOLOGO := "1"
export TESTINGPLATFORM_TELEMETRY_OPTOUT := "1"

solution := "LibreDevOps.Ldo.slnx"
linux := "LibreDevOps.Ldo.Linux.slnf"

# Build output goes to artifacts/ here, or to the folder LDO_ARTIFACTS names.
out := env("LDO_ARTIFACTS", justfile_directory() / "artifacts")

# The least share of lines the tests must cover. Never lower it to get a change in.
coverage_floor := "85"
props := "-p:ArtifactsPath=" + out

# List the recipes.
default:
    @just --list --unsorted

# Build every project, the Windows ones too (they build on Linux and run on Windows).
build:
    dotnet build {{ solution }} {{ props }}

# Run the tests that run here. `just test Core` runs one project's tests.
# The desktop project is built first: the architecture tests read its assembly, and no
# test project that runs here references it.
test name="":
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }} -v quiet
    if [ -z "{{ name }}" ]; then dotnet test --solution {{ linux }} {{ props }}; else dotnet test --project tests/LibreDevOps.Ldo.{{ name }}.Tests {{ props }}; fi

# Run the WPF tests on Windows. No window is shown.
test-windows:
    dotnet build tests/LibreDevOps.Ldo.Desktop.Tests {{ props }}
    eng/windows-tests.sh "{{ out }}"

# Format the code.
# The views' code that WPF generates from XAML is read too, and only a build writes it: so build first.
fmt: build
    dotnet format {{ solution }}

# Fail if the code is not formatted.
fmt-check: build
    dotnet format {{ solution }} --verify-no-changes

# Build the app and start it. Shows the window.
run *args:
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }}
    eng/run.sh "{{ out }}" {{ args }}

# Start the app over the made-up tenant: no sign-in, nothing real.
demo *args:
    just run --demo {{ args }}

# Draw every page over the made-up tenant, off screen on Windows, and list the pictures.
screens: test-windows
    @ls -1 "{{ out }}"/bin/LibreDevOps.Ldo.Desktop.Tests/debug/screens/*.png

# Run the tests that run here with coverage, and fail below the floor.
coverage:
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }} -v quiet
    find "{{ out }}/bin" -name '*.cobertura.xml' -delete 2> /dev/null || true
    dotnet test --solution {{ linux }} {{ props }} --coverage --coverage-output-format cobertura --coverage-settings "{{ justfile_directory() }}/eng/coverage.settings.xml"
    dotnet run eng/CoverageGate.cs -- {{ coverage_floor }} $(find "{{ out }}/bin" -name '*.cobertura.xml')

# Build the app as it would be handed to someone: for Windows, needing the .NET 10 Desktop Runtime.
publish:
    dotnet publish src/LibreDevOps.Ldo.Desktop -c Release {{ props }}

# Everything that must pass before a change is called done, on a machine with Windows beside it.
check: build fmt-check coverage test-windows

# What CI runs on Linux: the same, without the tests that need Windows (CI runs those on Windows).
ci: build fmt-check coverage
