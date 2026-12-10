# Development

Building, running and packing the plugin. To support a new player, start with
[Adding a player](adding-a-player.md). [AGENTS.md](../AGENTS.md) is the full rule set the plugin is
written against (public API, platforms, untrusted input, SDK rules, comment style, verification steps).
Read it before making a non-trivial change, human or AI.

## Build and test

Requirements: the .NET SDK 10.0, and a running Macro Deck desktop app only if you want to
[debug interactively](#run-and-debug-against-macro-deck).

```bash
make build        # dotnet build
make test         # dotnet test, in Release as the release workflow runs it
make run          # run against the installed Macro Deck (make watch for hot reload)
make stub         # run against a stub host, no Macro Deck needed
make demo         # run with made-up tracks from demo/, for screenshots
make screenshots  # while make demo runs: save the deck's Music Player tiles as PNGs (STORE=1 pads to 16:9)
make pack         # build and inspect this platform's .macroDeckPlugin
make conformance  # run the conformance suite, report in conformance.md
make release      # tag and publish manifest.json's version (VERSION=x.y.z bumps it first)
```

`make` lists everything. On Windows it needs GNU make and Git Bash's `sh` on `PATH`. Build and tests
need no Macro Deck installation.

`make run` and `make watch` launch the plugin through `macrodeck-plugin run` (pairing once, the
credential kept in `src/SystemMedia/.macrodeck-dev-state/`). `make cli` keeps the CLI at the SDK's
version. `make pack` builds and inspects the artifact for this machine's platform (`win-x64` on
Windows, `linux-x64` on Linux, `osx-arm64` on a Mac; the release workflow builds all three).
`make release` tests and packs, then tags the version in `manifest.json` and pushes; the tag starts the
release workflow. `make release VERSION=x.y.z` does the same for another version, bumping and
committing `manifest.json` first. Either refuses a version that is not newer than the latest release
tag. A tag that is not on `main` becomes a GitHub pre-release.

### Platforms

A build targets the OS it runs on (`net10.0-windows…` on Windows, `net10.0` elsewhere).
`-p:SystemMediaWindows=false` builds the non-Windows variant on Windows, which also runs the Linux tests:

```bash
dotnet test SystemMedia.slnx -p:SystemMediaWindows=false
```

Running on a Mac needs `media-control` installed (`brew install media-control`).

Some tests run against the machine's real media sessions and only assert what holds whether or not
something plays. To see real apps, use `make run` while a browser or Spotify plays.

### Demo mode and store screenshots

`make demo` runs against Macro Deck with made-up sessions instead of the real ones. Demo mode only
compiles in Debug builds and is switched on by `SYSTEM_MEDIA_DEMO`. [demo/README.md](../demo/README.md)
explains the covers, icons and `make screenshots`.

## Project layout

```
src/SystemMedia/
  Program.cs                builder chain
  PluginIntegration.cs      instances, variables, events, issues, the optional settings page
  SettingsConfigFlow.cs     the settings page (exact YouTube info)
  Core/                     platform-neutral: player, snapshot, state mapping, leftover filter, settings
  Events/                   event definitions, change detection, the once-a-second watcher
  Variables/                deck variables for the current session, each known app and the sound devices
  Platform/                 IMediaPlatform and one backend per OS (Windows/, Linux/, MacOS/)
  Players/                  players the system does not see (SMPlayer, mpv)
  Demo/                     made-up sessions for make demo (Debug builds only)
  Localization/Strings.resx default-culture strings
tests/SystemMedia.Tests/    shared tests, plus Windows/ and Linux/ for each platform's build
docs/                       the user guide, this page and adding a player
demo/                       covers and icons for demo mode
scripts/screenshots.py      captures the deck's widgets from the web client (make screenshots)
tools/StoreCanvas.cs        pads the store screenshots onto a 16:9 canvas (STORE=1)
```

[AGENTS.md](../AGENTS.md#orientation) has the layout in more detail.

## Run and debug against Macro Deck

The project has exactly one interactive launch profile, **Macro Deck - Real Host**. It launches the
plugin project directly, so Rider and Visual Studio attach the debugger to plugin code without a
wrapper or child-process attach. The profile connects in self-registering mode to the installed Macro
Deck desktop app at `http://127.0.0.1:8193`.

First run:

1. Start Macro Deck.
2. Open **Developer Tools > Plugin tokens**, create a token and copy it. It is shown only once.
3. Store the token in the source project's **.NET User Secrets** (see below). The project is already
   initialized; do not run `dotnet user-secrets init`.
4. Select **Macro Deck - Real Host** and start it with **Debug**.
5. Once enrollment succeeds, remove the token from User Secrets.

The profile persists the exchanged plugin credential under `src/SystemMedia/.macrodeck-dev-state/`,
which is ignored by Git and excluded from the packed artifact. Later launches reuse that credential.

<details>
<summary>Setting the token in Rider or Visual Studio</summary>

In Rider, right-click `SystemMedia` in the Solution Explorer and select
**Tools > .NET User Secrets**. In Visual Studio, right-click the same source project and select
**Manage User Secrets**. Do not select the `.Tests` project.

The IDE opens a `secrets.json` file stored in your user profile, outside this repository. Replace its
contents with:

```json
{
  "MacroDeck:Plugin:EnrollmentToken": "<paste the one-time token here>"
}
```

Save the file, then start **Macro Deck - Real Host**. After enrollment, reopen `secrets.json` and
remove the `MacroDeck:Plugin:EnrollmentToken` entry.

</details>

<details>
<summary>Setting the token from a terminal</summary>

On macOS or Linux, from the repository root, this reads the token without echoing it and keeps the
value out of shell history and process arguments:

```bash
project="src/SystemMedia/SystemMedia.csproj"
printf "Enrollment token: "
read -rs md_enrollment_token
printf '\n'
printf '{"MacroDeck:Plugin:EnrollmentToken":"%s"}\n' "$md_enrollment_token" |
  dotnet user-secrets set --project "$project"
unset md_enrollment_token
```

After the first successful launch, remove the one-time token:

```bash
dotnet user-secrets remove "MacroDeck:Plugin:EnrollmentToken" --project "$project"
```

With PowerShell 7, use the equivalent masked-input form:

```powershell
$project = "src/SystemMedia/SystemMedia.csproj"
$token = Read-Host "Enrollment token" -MaskInput
@{ "MacroDeck:Plugin:EnrollmentToken" = $token } |
  ConvertTo-Json -Compress |
  dotnet user-secrets set --project $project
Remove-Variable token
```

Then remove it after enrollment:

```powershell
dotnet user-secrets remove "MacroDeck:Plugin:EnrollmentToken" --project $project
```

</details>

User Secrets are local-only but not encrypted. Never put the enrollment token in
`launchSettings.json`, a shared IDE configuration, a literal command argument or a commit. If you
intentionally clear the local state, create a fresh token and repeat the User Secrets step.
Self-registration only works against a host on the same machine. See the official
[Rider User Secrets guide](https://www.jetbrains.com/help/rider/Manage_NET_user_secrets.html) and
[.NET Secret Manager guide](https://learn.microsoft.com/aspnet/core/security/app-secrets?view=aspnetcore-10.0)
for more background.

## The developer CLI

`macrodeck-plugin` validates, inspects, packs and conformance-tests the plugin. Interactive starts use
the launch profile above.

```bash
make cli
```

installs or updates the tool to the version in `Directory.Packages.props`, the same as
`dotnet tool update --global MacroDeck.Plugin.Cli --version <SDK version>`. Never install with
`--prerelease`: it picks the newest preview, which can be far ahead of the SDK this plugin builds
against. The tool needs the **ASP.NET Core shared framework**, not just the .NET runtime, because its
stub host is a real Kestrel server.

| Command                    | What it does                                                                                                                                             |
| -------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `build`                    | Publishes every runtime identifier the manifest declares using `macrodeck-build.json`, then packs the result.                                            |
| `validate`                 | Checks a manifest, version directory or artifact against the real manifest reader, the JSON Schema, the permission vocabulary and declared file digests. |
| `inspect`                  | Reports what installing an artifact would find: entrypoints, permissions, dependencies, conflicts, compatibility, signature shape, size.                 |
| `pack`                     | Builds a `.macroDeckPlugin` artifact, validating the manifest first and recomputing `files[]` digests.                                                   |
| `run`                      | Launches the plugin against a real host or a disposable stub one, streaming its output.                                                                  |
| `test`                     | Runs the conformance suite and writes a text, JSON or Markdown report.                                                                                   |
| `sign`, `verify`, `keygen` | Creator signing for a packed artifact.                                                                                                                   |

**Running without a host.** `--stub-host` starts a disposable in-process host, so no Macro Deck
installation is needed. The plugin registers, negotiates the protocol and initializes, and its log
output is streamed until you interrupt it. `--artifact <file>` does the same for a packed artifact,
which proves that an entrypoint path in the manifest matches what `build` actually wrote. Drop
`--stub-host` to attach to the running desktop app instead. For debugging with breakpoints, use the
launch profile above.

```bash
macrodeck-plugin run --project src/SystemMedia --stub-host
```

**Packing a release.** `build` is the whole path: it reads `macrodeck-build.json`, publishes the
platform given with `--rid` into its `runtimes/<rid>/` slot and packs the artifact. A build targets the
OS it runs on, so each platform's package is built on that platform (`make pack` picks it).

```bash
macrodeck-plugin build --source src/SystemMedia --rid win-x64 --output ./artifacts
macrodeck-plugin inspect --artifact ./artifacts/<id>-<version>.macroDeckPlugin
```

Packing validates before it writes, so a bad manifest never becomes an artifact. It discards whatever
`files[]` the source manifest declared, recomputes every digest from disk and fills in `languages`
from `Localization/`. It cannot sign anything: sign *after* packing, against the packed manifest, or
the digest will not match. A plain `dotnet build -c Release` does not produce a packable layout, so
use `validate` against a built artifact or a version directory rather than against
`bin/Release/net10.0`.

**Conformance.** The suite drives a real session against the plugin: capability contracts, invocation
and cancellation semantics, reconnect and resume behaviour, the reserved `/_macrodeck/*` endpoints and
logging limits. Checks are Required or Recommended, each with a stable id (`MDC0401`, ...) you can
select with `--check` or `--category`, and a check can report `SKIP` with a reason when the plugin
gives it nothing to observe.

```bash
make conformance
```

`make conformance` runs it in demo mode: the suite runs actions and writes variables, which would
otherwise pause, skip, seek or switch whatever is playing on the machine.

Exit codes make it usable as a CI gate: `0` conformant, `1` the plugin is wrong, `2` usage error, `3`
input unreadable, `4` cancelled. `1` and `3` are deliberately distinct, since a missing file is an
environment problem, not a verdict about the plugin.

## Testing

`dotnet test` runs the unit tests. The test project references `MacroDeck.Plugin.Testing`, which
provides a loopback test host, fakes and assertions for testing a plugin without a running Macro Deck.
`PluginTestHarness.Create` builds the plugin from the same `Action<PluginHostBuilder>` `Program.cs`
uses, with a `ManualTimeProvider` for the clock and a `FakeIntegrationContext` you can seed and assert
against:

```csharp
await using var harness = PluginTestHarness.Create(builder => builder.RegisterIntegration<PluginIntegration>());
await harness.InitializeIntegrationsAsync();
```

Drive capabilities through the typed clients it exposes (`harness.Actions`, `harness.Variables`, ...)
rather than calling an executor directly, so parameter binding is under test too. The conformance
suite covers the protocol contract; these tests are for the plugin's own behaviour.

## Building against a local SDK build

Every package version is exact, in `Directory.Packages.props`. To move to the newest releases, run
`make update` (`dotnet package update`), which rewrites the versions there (Macro Deck packages and
everything else). Review the diff before committing: it bumps every outdated package, not only the SDK.

While an SDK change is still unreleased, pack it from a Macro Deck 3 checkout into this repository's
`local-feed/` and point the Macro Deck packages at that version:

```bash
dotnet pack MacroDeck.slnx -c Release -p:Version=3.1.1-local.1 -o <path-to-this-repo>/local-feed
dotnet package update MacroDeck.Sdk@3.1.1-local.1 MacroDeck.Localization@3.1.1-local.1 \
  MacroDeck.Plugin.Analyzers@3.1.1-local.1 MacroDeck.Plugin.Hosting@3.1.1-local.1 \
  MacroDeck.Plugin.Serilog@3.1.1-local.1 MacroDeck.Plugin.Testing@3.1.1-local.1
```

`NuGet.config` already lists `local-feed/` as a package source. Revert `Directory.Packages.props` before
committing: a local version must never be committed. Pick a version that cannot collide with a real
release, `<version>-local.N`, so a hand-built package never lands in the global NuGet cache under the
name of a published one.

## Localization

Every user-facing string is a key in `Localization/Strings.resx`, reached through the generated
`Strings` class, never a literal. Add a `<data>` entry, build, and use the generated `Strings.*`
member. Check `MacroDeckStrings` first for a string the host already has. See the upstream
[localization guide](https://docs.macro-deck.app/sdk/localization/).

`.resx` was chosen because [JetBrains Rider's Localization
Manager](https://www.jetbrains.com/help/rider/Localizing_Applications.html) reads it, with every key
as a row and every culture as a column, but nothing requires Rider. These are plain `.resx` files, and
any translator can work from a CSV export.

## Further reading

- [Adding a player](adding-a-player.md): the `Player` base class and a complete example
- [Plugin development docs](https://docs.macro-deck.app/)
- [Sample plugins](https://github.com/Macro-Deck-App/Macro-Deck-Sample-Plugins): a worked example per capability
- [Plugin hosting](https://docs.macro-deck.app/reference/plugin-hosting/): the builder API, registration modes, the artifact format and every `MACRO_DECK_PLUGIN_*` variable
- [SDK packages](https://docs.macro-deck.app/reference/sdk-packages/) and the [feature guides](https://docs.macro-deck.app/features/): the contracts the plugin builds against
- [CLI](https://docs.macro-deck.app/cli/): every CLI command and option
- [Testing](https://docs.macro-deck.app/features/testing/): the test harness, the fakes and the manual clock
- [Conformance](https://docs.macro-deck.app/reference/conformance/): the conformance suite and its check ids
- [Analyzers](https://docs.macro-deck.app/reference/analyzers/): the compile-time diagnostics
