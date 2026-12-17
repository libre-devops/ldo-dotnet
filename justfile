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

# Microsoft's KQL parser is one: it is fetched at the commit this repository pins, without its
# history. A clone made with --recurse-submodules has it already; run this again after a pull
# that moves the pin. `just --list` shows the line below.
# Fetch the source the build needs from other repositories: once after cloning.
submodules:
    git submodule sync --recursive
    git submodule update --init --recursive --depth 1

# Check every project's packages.lock.json still matches its packages, as CI's restore does.
# After changing a package, `dotnet restore --force-evaluate` writes them again.
locked:
    dotnet restore {{ solution }} --locked-mode --force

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

# Drive the demo with the real mouse and keyboard on this machine's Windows, as CI does. It takes
# both for a few minutes, and stops rather than type into another program clicked into.
# `just ui-test --filter "FullyQualifiedName~Rail"` runs some.
ui-test *args:
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }}
    dotnet build tests/LibreDevOps.Ldo.Desktop.UiTests {{ props }}
    eng/ui-tests.sh "{{ out }}" {{ args }}

# Format the code.
# The views' code that WPF generates from XAML is read too, and only a build writes it: so build first.
# external/ is other people's code, built as its authors wrote it, and so is what its generators write: never formatted here.
fmt: build
    dotnet format {{ solution }} --exclude external artifacts/obj/Kusto.Language

# Fail if the code is not formatted.
fmt-check: build
    dotnet format {{ solution }} --verify-no-changes --exclude external artifacts/obj/Kusto.Language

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

# Plain lines, not a script: WSL's temporary folder may not let a script run.

# Draw the pages again and copy the README's pictures into docs/images.
pictures: test-windows
    mkdir -p docs/images
    for name in runs-recorded builder incidents triage-plan cases alerts indicators devices device-checks analyzer timeline pivot hunt detections pim approvals-decision; do cp "{{ out }}/bin/LibreDevOps.Ldo.Desktop.Tests/debug/screens/$name.png" "docs/images/$name.png"; done
    ls -1 docs/images

# Draw the MSIX package's logos again and copy them into packaging/msix/Assets.
logos: test-windows
    for name in Square44x44Logo StoreLogo Square150x150Logo Wide310x150Logo; do cp "{{ out }}/bin/LibreDevOps.Ldo.Desktop.Tests/debug/screens/msix-$name.png" "packaging/msix/Assets/$name.png"; done
    ls -1 packaging/msix/Assets

# Run the tests that run here with coverage, and fail below the floor.
coverage:
    dotnet build src/LibreDevOps.Ldo.Desktop {{ props }} -v quiet
    find "{{ out }}/bin" -name '*.cobertura.xml' -delete 2> /dev/null || true
    dotnet test --solution {{ linux }} {{ props }} --coverage --coverage-output-format cobertura --coverage-settings "{{ justfile_directory() }}/eng/coverage.settings.xml"
    dotnet run eng/CoverageGate.cs -- {{ coverage_floor }} $(find "{{ out }}/bin" -name '*.cobertura.xml')

# Build the app as it would be handed to someone: for Windows, needing the .NET 10 Desktop Runtime.
publish:
    dotnet publish src/LibreDevOps.Ldo.Desktop -c Release {{ props }}

# Tag a release on main, signed, once every check passes; the release workflow then builds and
# publishes it. The version must be the one in Directory.Build.props, with its CHANGELOG.md section.
release version:
    #!/usr/bin/env bash
    set -euo pipefail
    fail() { echo "error: $1" >&2; exit 1; }
    [[ "{{ version }}" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.]+)?$ ]] || fail "'{{ version }}' is not a version such as 0.1.0 or 0.2.0-beta.1"
    [ -z "$(git status --porcelain)" ] || fail "the working tree has uncommitted changes"
    [ "$(git rev-parse --abbrev-ref HEAD)" = main ] || fail "releases are tagged on main"
    git fetch --quiet origin main
    [ "$(git rev-parse HEAD)" = "$(git rev-parse origin/main)" ] || fail "main is not the same as origin/main"
    grep -q "<Version>{{ version }}</Version>" Directory.Build.props || fail "Directory.Build.props does not say <Version>{{ version }}</Version>"
    grep -qx "## {{ version }}" CHANGELOG.md || fail "CHANGELOG.md has no '## {{ version }}' section"
    if git rev-parse --quiet --verify "refs/tags/v{{ version }}" > /dev/null; then fail "v{{ version }} exists: a released tag is never moved or used again"; fi
    just check
    git tag --sign "v{{ version }}" --message "{{ version }}"
    git push origin "v{{ version }}"
    echo "pushed v{{ version }}: the release workflow checks it again, then publishes it"

# Everything that must pass before a change is called done, on a machine with Windows beside it.
check: build fmt-check coverage test-windows

# What CI runs on Linux: the same, without the tests that need Windows (CI runs those on Windows).
ci: locked build fmt-check coverage
