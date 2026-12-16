# Releasing

A release is a signed tag on `main`. The release workflow then runs every check again, takes
the app that its checks built, zips it with `SHA256SUMS`, attests its build provenance and
publishes a GitHub release whose notes are the version's section of `CHANGELOG.md`.

1. Set the version in `Directory.Build.props` (`<Version>0.1.0</Version>`). A version with a
   suffix, such as `0.2.0-beta.1`, is published as a pre-release.
2. Rename `## Unreleased` in `CHANGELOG.md` to `## 0.1.0`, and commit both on `main`.
3. Run `just release 0.1.0`. It refuses a dirty tree, a branch other than `main`, a `main` not
   pushed, a version the two files do not both say, and a tag that exists; then runs
   `just check`, tags `v0.1.0` signed, and pushes the tag.

A released tag is never moved or used again: a fix is a new version.

A build made from the tag is marked a release, so its status bar shows the version; every other
build shows `dev` and the commit it was made from. The release workflow refuses a build that is
not marked.

## What a release holds

- `ldo-dotnet-0.1.0-win-x64.zip`: the app for Windows x64, which needs the .NET 10 Desktop
  Runtime. It is not code-signed yet, so Windows may warn the first time it runs.
- `SHA256SUMS`: the zip's checksum.

Check a download's provenance with
`gh attestation verify ldo-dotnet-0.1.0-win-x64.zip --repo libre-devops/ldo-dotnet`.
