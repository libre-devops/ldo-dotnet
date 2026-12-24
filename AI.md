# Instructions for AI coding assistants

This file is for Claude Code and any other assistant working in this repository. `CLAUDE.md`
imports it.

## What this is

My SOC Shift (`ldo-dotnet`): a desktop app for Windows in C# on .NET 10 with WPF, over the same ground as
the `ldo` command line tool (github.com/libre-devops/ldo-cli): Microsoft Entra ID, Defender
XDR, Azure and PIM. It is a GUI and an interactive dashboard for the engine behind it: a
button runs real .NET code in the same process, which can be followed with .NET's own
debugger and diagnostics. It is not a front end over another tool's output, and it is not
kept in step with the Python or Go tools. An example of what it is for: a hunting page where
a person types KQL, has it checked as they type, and sends it through the API.

What it is for: bringing a team's routine checks into one place, on rails. A threat hunter's
morning (sign in to Azure, activate a PIM role, run hunts in Defender, record the findings in
Jira) is one runbook: a named set of steps, drawn as a diagram, run with one button, each step
opened with a click to show what it sent and what came back. It orchestrates; it does not
copy a vendor's portal. Speed, ease of use and modularity come first: each service is a
module with its own sign-in, and a step that fails (an expired Jira sign-in) must never lose
the rest of a run. Each run and each step is a trace span, so a team can send them to its
own monitoring.

It is an experiment at an early stage. What exists: the build and test set-up, the text
catalogue, the errors, the rules for sending a request again, a KQL tokenizer and linter, the
runbook engine (`Core/Runbooks`), the HTTP client every service goes through (`Core/Http`,
`ApiClient`), the rules every change follows (`Core/Changes`: `Plan`, `ChangeRunner`), the
readers for a service's JSON (`Core/Fields`), sign-in over Azure.Identity (`MicrosoftCloud/SignIn`:
the Azure CLI's own sign-in or a browser, a `TokenCache` a profile's clients share, `ProfileSignIn`),
a `ProfileSession` for each profile with its Graph and Resource Manager clients, its hunt runner
its `PimReader` (`MicrosoftCloud/Pim`, tested on the PIM specification's made-up replies in
`Pim/pim-read-fixture.json`) and its `PimPlanner` and `PimSender`, which plan and send activations
and deactivations on the change rules, the Atlassian layer (`LibreDevOps.Ldo.Atlassian`: profiles,
`JiraClient`, `AtlassianSignIn`; an API token from `Core/Secrets/ISecretStore` goes as HTTP Basic
through `AccessToken.Basic`; on Windows the store is `Desktop/Secrets/WindowsCredentialStore`, and
tests never touch it: they use `MemorySecretStore`, and a composed app reads nothing from the
store until it is started), a Jira page, and three pages over a
made-up tenant (a runbook, hunting, PIM). The pages run on a profile's session. The app opens
the default profile of its settings file (JSON laid out as the CLI's config: `Core/Settings`
reads it as tables, each vendor reads its own, such as `MicrosoftCloud/Profiles/ProfileSettings`,
and `App/Settings/AppSettings` the whole; `App/Settings/AppFolders` finds it), or a welcome page when there is none or
the file cannot be used; `--demo` opens the made-up tenant instead (`Composition.Demo`, on
`Demo/Network/DemoNetwork`), so nothing reaches a real service. `Composition.FromSettings` puts
a real profile together without asking anything of it: only `ComposedApp.Start` does, so tests
may compose a real profile and must never start it. Tests never ask Azure.Identity for a token
(it would run az or open a browser): they use `FakeCredential`. Never add an action that changes a tenant without being asked.
Where the app deliberately does something other than `ldo` and `ldo-go`, say so in
`docs/differences.md`.

## Working here

- Run everything through `just`: `just check` before calling anything done (the format
  check, the build with warnings as errors, the tests with the coverage floor, the WPF
  tests), `just ci` for what CI runs on Linux, `just fmt` to format, `just test Core` for
  one project's tests. `just screens` draws every page off screen and lists the
  pictures: look at them after any change to a view.
- Development is in WSL: every project builds on Linux (`EnableWindowsTargeting`), the WPF
  tests and the app run on Windows through `eng/windows.sh`, which carries the telemetry
  opt-outs across with `WSLENV`. Never call `dotnet.exe` bare.
- Never show a window on the person's desktop, never take focus, never leave a process
  running, unless they have said you may. `just run` and `just demo` show the window: only the
  person runs them. Tests and screenshots draw off screen, apart from the UI tests, which drive
  the real window on CI, and on a person's Windows only through `just ui-test` when they have
  agreed (they take the mouse and keyboard, and stop if another program takes the keyboard).
- .NET 10, C# 14. The SDK is the one `global.json` names.
- Dependencies are Microsoft's own or part of .NET, pinned in `Directory.Packages.props`.
  Do not add one without asking. Not allowed: third-party UI kits, the Graph SDK,
  Azure.ResourceManager, Newtonsoft.Json, mocking libraries, assertion libraries. The one
  exception, agreed: Axe.Windows (Microsoft's accessibility rules) in the UI tests alone, which
  brings Newtonsoft.Json; an architecture test keeps it out of everything that ships.
- Microsoft's KQL parser, Kusto.Language, is agreed too, built from its Apache 2.0 source in the
  `external/kusto-query-language` submodule (`external/Kusto.Language` builds it, and
  `external/Kusto.Generate` writes the files Microsoft's T4 templates write). Never the
  `Microsoft.Azure.Kusto.Language` NuGet package: it comes under the Azure Data Explorer SDK
  terms, not Apache 2.0. It is off until the person turns it on in Settings, which says whose it
  is and shows its licence. Never change a file inside the submodule, and keep `external/` out of
  formatting and of our own rules (its `Directory.Build.props` stops the root's). `just submodules`
  fetches it in a clone made without `--recurse-submodules`. To move the pin:
  `git -C external/kusto-query-language fetch --depth 1 origin <commit>` and check it out, grep the
  source again for anything that reaches the network, starts a process, reads the environment or
  writes a file (there was none), build, run the tests, and change the commit and date in
  `THIRD-PARTY-NOTICES.md`.

## Layout and layering

```text
src/LibreDevOps.Ldo.Core             vendor-neutral: words (the text catalogue), errors, HTTP rules, runbooks,
                                     settings, secrets
src/LibreDevOps.Ldo.MicrosoftCloud   the Microsoft layer: sign-in, profiles, and a namespace a feature (Kql, Pim)
src/LibreDevOps.Ldo.Atlassian        the Atlassian layer: profiles, API token sign-in, Jira
src/LibreDevOps.Ldo.Demo             a made-up tenant, for demo mode and the tests
src/LibreDevOps.Ldo.App              view models and commands. No WPF, so they are tested on Linux
src/LibreDevOps.Ldo.Telemetry.Otlp   optional export of traces, the only place OpenTelemetry may be used
src/LibreDevOps.Ldo.Desktop          the WPF app: the only Windows-only code
tests/                               one test project for each, Testing (shared fakes), Architecture.Tests
external/                            Microsoft's KQL parser from its source: a submodule, outside the solution
benchmarks/                          outside the solution
eng/                                 scripts the justfile uses
deploy/                              Terraform for a test tenant: the browser sign-in's app registration, PIM and
                                     Conditional Access demo data, and what each page needs. Outside the solution
```

Transitive project references are off: a project names every project it uses. Core
references nothing of ours; MicrosoftCloud and Atlassian each reference Core and never each
other; Demo references Core and both vendor layers; App references Core and both vendor layers
and never Demo; Desktop references all six. Anything that runs the KQL checks (MicrosoftCloud,
Desktop, and their tests) references `external/Kusto.Language` itself, so its DLL is beside
them. A runbook step lives with its vendor
(`MicrosoftCloud/Pim/PimActivateStep`, `Atlassian/Jira/JiraRecordStep`), and a step that
changes something plans, reads first and sends through `Core/Changes/ChangeRunner`. A namespace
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

## Words on screen

Write the app's text as a product's engineering team writes UI copy: short, plain and
conventional. The people using it are SOC analysts and engineers who use Defender, Entra, Azure
and Jira all day. Every label should be a word they already know from those products.

- Labels and headings are short nouns in sentence case: Name, Description, Inputs, Time range,
  Minimum severity, Status. A button is a verb: Save, Run, Add input, Run from this step. A
  button or menu item that opens a dialog or asks to confirm ends in "...".
- Use the services' and the industry's own terms: input, parameter, result, response, request,
  sign in, activate, eligible, incident, alert, severity, status, succeeded, failed, skipped,
  cancelled, warning, enabled, disabled, optional, required, read-only.
- A message says what happened, then what to do: "Couldn't save the runbook: the file is
  read-only." "Step 3: Role is required." Explain how the app works only when it changes what
  the person should do.
- Contractions are fine (can't, couldn't, isn't, doesn't). Prefer "Couldn't ..." to "... could
  not be ...".
- No conversational or personified phrasing: not "looks fine", "needs a look", "put right",
  "carries on", "lets go", "as it should be", "something", "the app did not expect", "what came
  back", "how it went", "the service would not take", "a person". No explanation of the obvious.
- A placeholder is an example value (Security Reader, OPS-123) or "Optional". A tooltip is one
  sentence saying what the control does.
- A page's description, behind its (?), is one or two sentences.
- Names of steps, checks and runbooks are short noun phrases (Incident queue, Stale devices),
  and a step's description is one sentence ending "Read-only." when it changes nothing.
- UK spelling (colour, organisation, licence as a noun), straight quotes, and never an em or en
  dash.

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
- A release is `just release 0.1.0` once the person asks, after the version is set in
  `Directory.Build.props` and `CHANGELOG.md` has its section (`docs/releasing.md`). The tag is
  signed. Never move or reuse a released tag.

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
- Colours come from the palettes (`App/Settings/Palettes.cs`, checked for WCAG AA contrast) and
  are taken by `DynamicResource`, or `SetResourceReference` in code, never `StaticResource`,
  `FindResource` or a `#colour` in XAML: those keep the old theme's when it changes. A test
  checks. A new colour goes in both palettes.
- Text sizes and fonts are named too: `{DynamicResource Size.13}` (13 points at a text size of
  100%), `Line.20`, `Font.Text`, `Font.Display` and `Font.Mono`, which `Themes/Appearance.cs`
  gives as the person chose. A new size goes in `TextViewModel.Sizes`. Widths of 40 or more
  are named as well (`Width.300`, `Column.112`, from `TextViewModel.Widths`), and a width the
  app layer works out (a table's column) is drawn with `m:Grow.Width`, so they grow with the
  text. Anything holding words takes a MinHeight, not a Height (a row: `Height="Auto"` and a
  MinHeight), so larger text grows it rather than being cut off. Tests check the views. A
  scroller that only goes sideways inside a page takes `m:Wheel.PassOn`, or it keeps the wheel.
- Anything that moves goes through `m:Motion` (`Markup/Motion.cs`): `Motion.Opacity` on a
  template's overlay for a look that eases in, `EnterOn`, `Appear` and `Rise` for a page or a
  panel coming in, `Pulse` for a dot while something is under way. Never a `Storyboard` or a
  `BeginAnimation` in a view, and only opacity and a few pixels of a transform, never a size or a
  colour. It is on only while Windows' animation effects are (and never over Remote Desktop), and
  off in every test and picture. `SetCurrentValue` does not stick on a property that is being
  animated: `Motion` sets the element's own value.
- `dotnet format` fills in a missing interface member with one that throws
  NotImplementedException, and the build then passes: a test fails on any left.
- A `TextBlock` made of `Run`s has an empty `Text`: a trigger or converter on `Text` would hide
  it. `Show.WhenSaid` is for a text set by its `Text` alone.
- A resource dictionary takes one entry for a key: a brush and a style cannot share a name
  (`Text.Secondary` the brush, `Text.Soft` the style). It fails when the app starts, not
  when it builds.
- A trigger on an enum names its value with `x:Static`, never a bare word.
- Engine code does not come back to the thread it was called on, and .NET will not run it in
  line on a thread that has a synchronisation context. A WPF test that moves a fake clock
  uses `UiThreadHost.Advance`, which puts the context aside for the move; a view model
  brings the engine's news home by posting to the context it started on.
- `InvalidateVisual` inside `ArrangeOverride` loops for ever: mark a property
  `AffectsRender` in its place.
- A path filter in a CodeQL config does not apply to C#: `codeql.yml` takes the findings in
  generated code (`artifacts/`) out of the results before it uploads them.
- `Path.Combine` is banned (`BannedSymbols.txt`): use `Path.Join`.
- `FakeTimeProvider.Advance` moves to the new time first, then fires what is due: a wait that
  starts inside it counts from the new time. Move the clock in steps (`ApiClientTests.Run`),
  not past several waits in one go.
- A cancelled `Task.Delay` resumes its awaiter a moment later on the thread pool, not inside
  the cancel. A fake that must end on a fake clock's move ends through a
  `TaskCompletionSource` registered on the token (`FakeTransport.Hang`).
- A null `byte[]` converts to an empty `ReadOnlyMemory<byte>`, not to null.
- `src/LibreDevOps.Ldo.MicrosoftCloud/Hunting/defender-tables.json` is a byte copy of
  ldo-cli's `defender-tables.json`, which says where it comes from and how it is made. Change
  the two together, with ldo-go's and the PowerShell module's, and write the pivot goldens in
  `tests/LibreDevOps.Ldo.MicrosoftCloud.Tests/Defender/Pivot/` again with ldo-cli's own code.
