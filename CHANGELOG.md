# Changelog

## Unreleased

- The repository skeleton: fifteen projects that build with warnings as errors, a first
  window, and the recipes to build, test and run it.
- The engine's first parts: a catalogue for every sentence a person sees, the errors, and
  the rules for when a request may be sent again (a read up to four times, a change only
  when the service said it did not take it).
- A KQL tokenizer and a linter that checks a query's shape before it is sent: strings and
  brackets that never close, and pipes with nothing after them.
- CI on GitHub Actions (a secret scan, the checks on Linux, every test on Windows, a build
  of the app), CodeQL, Dependabot, and a coverage floor of 85%.
