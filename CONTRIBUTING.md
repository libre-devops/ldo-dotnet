# Contributing to My SOC Shift (ldo-dotnet)

Contributions are welcome, whether that is reporting an issue, proposing a fix, or improving
the documentation. My SOC Shift (`ldo-dotnet`) is an experiment: a desktop app in C# over the same ground as
the [ldo](https://github.com/libre-devops/ldo-cli) command line tool, where a click runs real
.NET code that can be followed with .NET's own debugger and diagnostics.

## Workflow

Working with an AI coding assistant? Its instructions are in [AI.md](AI.md), which
`CLAUDE.md` imports. They are the conventions for people too.

1. Fork the repository and branch from `main`.
2. Install the .NET SDK that `global.json` names and [just](https://github.com/casey/just), and
   clone with `--recurse-submodules` (or run `just submodules` in the clone).
   The app runs on Windows. It builds on Linux too, and is developed in WSL with the tests
   that need Windows run on the Windows side.
3. Make your change, with tests.
4. Run `just check`: the format check, the build of every project with warnings as errors,
   the tests with coverage at or above the floor in the justfile, and the WPF tests.
5. Open a pull request using the template. CI runs `just ci` on Linux and every test on
   Windows; all of it must pass to merge.

Security issues are the exception: report those privately, as described in
[SECURITY.md](SECURITY.md).

## Code standards

1. Keep the layering, which the project files show and `tests/LibreDevOps.Ldo.Architecture.Tests`
   enforces:
   - `LibreDevOps.Ldo.Core` is vendor-neutral and depends on nothing else of ours.
   - `LibreDevOps.Ldo.MicrosoftCloud` is the only project that may see Microsoft's identity
     and Azure libraries. A feature (PIM, KQL) is a namespace in it.
   - `LibreDevOps.Ldo.App` holds the view models and has no WPF in it, so every one of them
     is tested on Linux. It never references the demo project.
   - `LibreDevOps.Ldo.Desktop` is the WPF app, and the only Windows-only code.
2. Engine code raises the errors in `LibreDevOps.Ldo.Core.Errors`, each with a sentence and,
   where there is something to do, a hint. Every sentence a person sees comes from the text
   catalogue (`TextEntry` fields in a `...Texts` class), never from a string in the code.
3. An action that changes a tenant shows a plan first and sends nothing until it is
   confirmed. A request that would do a thing twice if it were sent twice is never sent
   again after a failure that leaves it in doubt. A new action that writes needs discussion
   in an issue first.
4. Never log, show or trace an access token.
5. Dependencies are Microsoft's own or part of .NET. Anything else needs a good reason, and
   its own assembly. Axe.Windows, Microsoft's accessibility rules, is in the UI tests alone: it
   brings Newtonsoft.Json, which nothing that ships may use, and a test checks it does not.
   Microsoft's KQL parser is built from its Apache 2.0 source in the `external/kusto-query-language`
   submodule, never taken from its NuGet package: see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
6. Everything must be testable, and tests must not touch the network, a real `az`, a real
   clock or a real tenant. Tests that draw the window draw it off screen: no test shows one.
   Every test starts on the UI thread, which the real app is not on until WPF runs, and none may
   open a menu, so the UI tests (`tests/LibreDevOps.Ldo.Desktop.UiTests`) start the published
   demo on CI's Windows runner, one for each test, and drive it with the real mouse and keyboard
   through Windows' own UI Automation. They show the window and take the mouse, so they skip
   themselves anywhere but CI unless asked: `just ui-test` runs them on your own Windows (from
   WSL too), and stops rather than type into another program you click into. A test fails if the
   app stops, says it failed, or something to click cannot be found, and keeps pictures of the
   app's window, and of nothing else on the screen. A new part of the window people
   click gets an `AutomationProperties.AutomationId`, and a UI test.
7. A public type or member gets a documentation comment saying what it gives. One type to a
   file. The analysers run at their strictest and a warning fails the build: fix the code
   rather than switching a rule off, and say why in place where a rule really does not fit.
8. Use UK English and plain ASCII in code, comments and docs: no smart quotes, em or en
   dashes, or ellipsis glyphs.
9. Never include real tokens, tenant ids, subscription ids or host names in code, tests or
   issues. Use made-up names and placeholder GUIDs.
10. Keep coverage up, and never lower the floor to get a change in.

Add a line to `CHANGELOG.md` for every change a person using the app would notice, in the
same pull request.

## Licence

By contributing, you agree that your contributions are licensed under the
[MIT Licence](LICENSE) that covers the project.
