# Instructions for AI coding assistants

This file is for Claude Code and any other assistant working in this repository. `CLAUDE.md`
imports it.

## What this is

`ldo-dotnet`: a desktop app for Windows in C# on .NET 10 with WPF, over the same ground as
the `ldo` command line tool (github.com/libre-devops/ldo-cli): Microsoft Entra ID, Defender
XDR, Azure and PIM. It is a GUI and an interactive dashboard for the engine behind it: a
button runs real .NET code in the same process, which can be followed with .NET's own
debugger and diagnostics. It is not a front end over another tool's output, and it is not
kept in step with the Python or Go tools. An example of what it is for: a hunting page where
a person types KQL, has it checked as they type, and sends it through the API.

It is an experiment at an early stage. What exists: the build and test set-up, the text
catalogue, the errors, the rules for sending a request again, a KQL tokenizer and linter,
and a first window. Never add an action that changes a tenant without being asked.

## Working here

- Run everything through `just`: `just check` before calling anything done (the format
  check, the build with warnings as errors, the tests with the coverage floor, the WPF
  tests), `just ci` for what CI runs on Linux, `just fmt` to format, `just test Core` for
  one project's tests.
- Development is in WSL: every project builds on Linux (`EnableWindowsTargeting`), the WPF
  tests and the app run on Windows through `eng/windows.sh`, which carries the telemetry
  opt-outs across with `WSLENV`. Never call `dotnet.exe` bare.
- Never show a window on the person's desktop, never take focus, never leave a process
  running. `just run` and `just demo` show the window: only the person runs them. Tests and
  screenshots draw off screen.
- .NET 10, C# 14. The SDK is the one `global.json` names.
- Dependencies are Microsoft's own or part of .NET, pinned in `Directory.Packages.props`.
  Do not add one without asking. Not allowed: third-party UI kits, the Graph SDK,
  Azure.ResourceManager, Newtonsoft.Json, mocking libraries, assertion libraries.

## Layout and layering

```text
src/LibreDevOps.Ldo.Core             vendor-neutral: words (the text catalogue), errors, HTTP rules
src/LibreDevOps.Ldo.MicrosoftCloud   the Microsoft layer: sign-in, profiles, and a namespace a feature (Kql, Pim)
src/LibreDevOps.Ldo.Demo             a made-up tenant, for demo mode and the tests
src/LibreDevOps.Ldo.App              view models and commands. No WPF, so they are tested on Linux
src/LibreDevOps.Ldo.Telemetry.Otlp   optional export of traces, the only place OpenTelemetry may be used
src/LibreDevOps.Ldo.Desktop          the WPF app: the only Windows-only code
tests/                               one test project for each, Testing (shared fakes), Architecture.Tests
benchmarks/                          outside the solution
eng/                                 scripts the justfile uses
```

Transitive project references are off: a project names every project it uses. Core
references nothing of ours; MicrosoftCloud references Core; Demo references both; App
references Core and MicrosoftCloud and never Demo; Desktop references all five. A namespace
segment must not be `Microsoft`, `Azure` or `System`: it breaks name lookup.

## Tests

- MSTest on Microsoft.Testing.Platform. Tests mirror `src`, one test file for a source file,
  with test names that are sentences with underscores.
- Nothing touches the network, a real `az`, a real clock or a real tenant. Use
  `TimeProvider` and its fake; made-up names and placeholder GUIDs only.
- Compare an error by its `Code`, never by its sentence.
- Coverage is gated (`coverage_floor` in the justfile). Keep new code covered.
- A project that still holds an `AssemblyMarker.cs` has no real code yet: delete the marker
  when you write its first type, and `AssemblyMarkerTests.cs` when you write its first test
  (a test project with no tests fails the run).

## Writing code

- Write for the next person to read it. A public type or member gets a documentation comment
  saying what it gives; a comment in a body says why, where the code cannot. One type to a
  file, in the folder its namespace names.
- The analysers run at `10.0-all` with warnings as errors, and code style is checked in the
  build. Things already met: a one-statement method must be expression-bodied; no `var`;
  braces always; string comparisons name `StringComparison.Ordinal`; `StringAssert.Contains`
  needs one too; an enum member or property must not be named after a type (`String`) or a
  keyword of another .NET language (`Function`, `Step`, `Error`).
- Every sentence a person sees is a `TextEntry` in a `...Texts` class (`CoreTexts`,
  `CloudTexts`, `AppTexts`), found through `TextCatalogue`. Code and tests compare ids.
- Raise the specific error from `LibreDevOps.Ldo.Core.Errors`, with a hint where there is
  something to do. Engine code never shows anything: the app turns errors into words.
- A read may be sent again; a write is sent again only when the service said it did not
  take it (`RetryRules`). Never weaken that.
- A token is never logged, shown, traced or put in an error. Anything a person types that
  goes into a URL or a query is validated first.
- No time from `DateTime.Now` or `Task.Delay` without a `TimeProvider`: `BannedSymbols.txt`
  holds the list.
- Do not hide findings from an analyser or a scanner by renaming things; fix the code, or
  say in place why the rule does not fit.

## Docs

- `README.md` is a short front page. `CHANGELOG.md` gets an `Unreleased` line for every
  change a person using the app would notice.
- UK English (colour, organisation, licence as a noun). Never use em or en dashes, in any
  file: use commas, colons, brackets or a plain hyphen.

## Commits and releases

- Do not commit, push, tag or release until the person asks. Use their own git identity and
  signing key.
- No AI attribution in commits or pull requests: no `Co-Authored-By` or "Generated with"
  lines.
- Never put anything from a real tenant in a test, a fixture or a picture.

## Pitfalls already met

- A variable set in WSL reaches a Windows program only if `WSLENV` names it.
- `dotnet test` here is the Microsoft.Testing.Platform one: `--project` and `--solution`,
  and `-p:ArtifactsPath=` in place of `--artifacts-path`. On Linux it runs the `.slnf`,
  which leaves out the WPF tests.
- Build output is under `artifacts/`: `bin/<project>/debug/`, and `debug_win-x64` for the
  desktop project.
- CI restores in locked mode: after changing a package version, build once so that every
  `packages.lock.json` is rewritten, and commit them.
- OpenTelemetry stays below 1.21 while the app targets .NET 10 (the comment in
  `Directory.Packages.props` says why).
- `SocketsHttpHandler` sends a request whose content is null a second time by itself when a
  pooled connection closes: every request that is not a GET must carry a content object.
- A `StaticResource` in a view is looked up when the view is made, so the theme has to be in
  the application's resources before any view exists, in tests too.
