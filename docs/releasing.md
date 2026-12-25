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

## The MSIX package

CI packs the app as an MSIX for the Microsoft Store on every push (the **Package (MSIX)** job),
and keeps the package for 14 days as `ldo-dotnet-msix`.

- `packaging/msix/AppxManifest.xml` is the manifest. The app is **My SOC Shift** in the Store
  (Store ID `9MWN4SMS4LLQ`), and the manifest's identity name, publisher and publisher display
  name are the ones Partner Center's **Product identity** page gives it. A change to the
  developer account's publisher display name must be made in the manifest too, or Partner Center
  refuses the package.
- The app is published with its own .NET runtime, since the Store has no .NET 10 Desktop Runtime
  to lean on, and `eng/msix.ps1` lays it out with the logos, fills in the version from
  `Directory.Build.props` (`0.1.0` packs as `0.1.0.0`), and packs it with the Windows SDK's
  MakeAppx, which checks the manifest.
- `eng/msix-try.ps1` then proves the package installs and the app starts from it, on the runner
  only: it signs a copy with a certificate made for the run, trusts that on the runner, installs
  it, starts the app as the Start menu would, and removes the app and the certificate again. It
  refuses to run anywhere but CI.
- Before it packs, the same job runs the UI tests over the published app: each starts the demo
  and drives it with the mouse and the keyboard through UI Automation, over every line of the
  rail, its menus, folders made, named and dragged into, a note, the builder's steps clicked and
  dragged, and the palette. A test fails if the app stops, says it failed, or something to click
  cannot be found, and the pictures of the screen they take are kept with the run. They too run
  on CI only, as they show the window and take the mouse.
- The package kept is unsigned: the Store signs what it is given, so no certificate is needed for
  the Store. A package handed out anywhere else needs signing first.
- The logos in `packaging/msix/Assets` are the header's prompt and cursor, drawn off screen by
  the Windows tests: `just logos` draws them again and copies them in.

A packaged app's new files under `%APPDATA%` go to a private copy of the folder that only the app
sees, while files that were already there are changed in place. So that nothing is split between
the two, the app from the package keeps its files in the package's own folder itself (see
[Where the files are](profiles.md#where-the-files-are)), and `eng/msix-try.ps1` proves it does
with AppData's own `ldo-dotnet` folder already there, as it is for someone who ran the zip first.

## Sending it to the Microsoft Store

A release tag's run sends the package to the Store itself, in its **store** job, after the
GitHub release is made: it signs in to Partner Center as the app registration in
[deploy/store-publisher](../deploy/store-publisher/README.md), and makes a new submission from the
last published one with the new package in it. A pre-release is not sent.

- The job waits for approval in the repository's `microsoft-store` environment, which holds the
  Partner Center secrets and lets only a release tag's run ask for them.
- The Store's tool updates only an app already live in the Store, so the first package (1.0.1)
  was submitted by hand in Partner Center, with the listing, age rating, privacy policy
  ([PRIVACY.md](../PRIVACY.md)) and the reason for `runFullTrust`.
- The listing's logos are in [packaging/store](../packaging/store), drawn from the app's icon by
  `eng/icon.sh`: the app tile icon at 300, 150 and 71 pixels, the square box art and the poster
  art. They are uploaded by hand in Partner Center, and stay until changed there.
- If the job fails at "Creating new Submission", run it again (**Re-run failed jobs**, then
  approve it once more) before anything else. Partner Center can make the submission yet answer
  too late, and the next run deletes the half-made one and starts again. The job runs the
  Store's tool with `--verbose`, so the log shows Partner Center's own error, with the upload
  address's signature hidden.
- Certification takes its own time after the job ends: Partner Center shows how a submission gets
  on, and the Store has the new version once it passes. The app's page is
  <https://apps.microsoft.com/detail/9MWN4SMS4LLQ>.

## What a release holds

- `my-soc-shift-1.0.0-win-x64.zip`: the app for Windows x64, which needs the .NET 10 Desktop
  Runtime. It isn't code-signed (only the Store's copy is, by Microsoft), so Windows may warn the
  first time it runs.
- `SHA256SUMS`: the zip's checksum.

Check a download's provenance with
`gh attestation verify my-soc-shift-1.0.0-win-x64.zip --repo libre-devops/my-soc-shift`.
