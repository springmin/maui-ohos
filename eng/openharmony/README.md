# OpenHarmony platform slice: build and test gate

This directory is the reproducible entry point for the `net*-openharmony` platform band. The
OpenHarmony workload is an external platform workload, so the default MAUI build and CI jobs stay
workload-free; a dedicated leg installs the workload and runs this gate.

## Modes

```sh
eng/openharmony/verify-slice.sh            # net11.0 vehicle + host unit tests (25 tests)
eng/openharmony/verify-slice.sh --tfm      # Microsoft.Maui.Core + Microsoft.Maui.Controls
                                            # for net11.0-openharmony20.0
eng/openharmony/verify-slice.sh --slice-tfm # only the standalone slice vehicle on the real TFM
eng/openharmony/verify-slice.sh --all      # --tfm + the net11.0 tests
```

`--tfm` is the primary gate: it builds `Microsoft.Maui.dll` and `Microsoft.Maui.Controls.dll` with
`TreatWarningsAsErrors=true`, using the workload framework reference and the OpenHarmony platform
symbols. The OpenHarmony slice is split by dependency:

- `Microsoft.Maui.Core` compiles the dependency-clean slice: the view/handler base
  (`OpenHarmonyView`, `OpenHarmonyViewHandler`), the Core-interface handlers
  (ActivityIndicator/CheckBox/IndicatorView/ProgressBar/Switch/Border/GraphicsView/Shape/
  Slider/Stepper/DatePicker/TimePicker/Picker/ScrollView), the service layer
  (paths/preferences/file system/keystore/notifications/account/map/push/secure storage/
  sensors/battery display/subwindow/system font scale/bluetooth/printing/communication/
  geocoding/media player/web authenticator/launcher-browser-share/...), and the compositor
  helpers (motion/scroll physics/scrollbars/focus ring/flow map/status/paint renderer/
  shape view).
- `Microsoft.Maui.Controls` compiles the Controls-bound handlers/host/shell/window/accessibility
  and the renderer. `OpenHarmonyCoreSlice.props` is the single source of truth for the split.
- The remaining slice files are Controls-bound by design: they use Controls concrete types or
  Controls-only helpers (`OpenHarmonyHandlerConnector`, `OpenHarmonyWindowRenderer`, ...). Keeping
  them in Controls avoids re-introducing a Core-to-Controls reference.
  [`docs/openharmony-split-boundary.md`](../../docs/openharmony-split-boundary.md) lists every
  remaining file with the Controls type/helper that keeps it there, plus the documented seam
  candidates for future work.
- The Core baseline now carries the moved public slice API (48 OpenHarmony public types); the
  remaining 41 OpenHarmony public types stay in Controls pending the API review.

The Release build also runs `PublicApiAnalyzers` in validate mode against the Core and Controls
`net-openharmony` baselines.

`--tfm` resolves `Microsoft.OpenHarmony.Hosting` and `Microsoft.OpenHarmony.Maui.Graphics` from
the workload Ref pack's `FrameworkList.xml`; no explicit assembly path is needed. The
`--slice-tfm` and default test modes still use the standalone net11.0 vehicle, which takes the
assemblies explicitly (the script discovers them from the workload layout):

> On this OpenHarmony host, run the gate with
> `OPENSSL_CONF=$HOME/.harmonybrew/etc/openssl@3/openssl.cnf` and
> `DOTNET_SYSTEM_CRYPTOGRAPHY_OPENSSL_NO_LOCKING=1`. The rc3 runtime and `/usr/lib` both carry
> the OpenSSL 3.0.12 `libssl.so.3`/`libcrypto.so.3` ABI, while `openssl@4` only provides `.so.4`.
> Do not use `OPENSSL_CONF=/dev/null`: it makes `csc` fail with CS1504 ("Error occurred during a
> cryptographic operation") while reading source files. The sandbox also blocks `createdump`
> (`/proc/<pid>/mem` permission denied), so a dump requires a non-sandboxed host.

```sh
OpenHarmonyHostingAssembly=/path/to/Microsoft.OpenHarmony.Hosting.dll \
OpenHarmonyGraphicsAssembly=/path/to/Microsoft.OpenHarmony.Maui.Graphics.dll \
  eng/openharmony/verify-slice.sh --tfm
```

`--tfm` fails closed when the workload Ref pack does not contain the bridge/graphics assemblies. `VERIFY_MSBUILD_ARGS` passes extra
MSBuild/restore switches (the local host needs
`-p:MicrosoftCodeAnalysisNetAnalyzersVersion=9.0.0 -p:NuGetAudit=false` for an offline restore).

## CI

The intended CI leg is:

```text
dotnet workload install openharmony --source <OpenHarmony feed>
eng/openharmony/verify-slice.sh --tfm
```

The checked-in job definition is `.github/workflows/openharmony-slice.yml` (manual
`workflow_dispatch`): it downloads an OpenHarmony-hosted .NET SDK from `sdk_url`, optionally
installs the workload from `workload_feed`, and runs `eng/openharmony/verify-slice.sh --tfm`.

Until the workload manifest and packs are published to a public feed, the leg is run from the
OpenHarmony workload repository, which supplies the two assemblies. Do not wire `--tfm` into the
default MAUI CI job: a missing workload must not fail the platform-neutral build.

## Lightweight PlatformImage host tests

`eng/openharmony/run-platformimage-tests.sh` builds and runs
`src/Graphics/tests/PlatformImage.Tests` without SkiaSharp native assets or platform TFMs
(16 tests covering validation, resampling/decode-size helpers, EXIF extraction/injection and all
eight orientation mappings). `.github/workflows/openharmony-platformimage.yml` runs this gate
automatically on push and pull requests (no path filter, so the check always reports and can be
marked required in branch protection/rulesets). Because public `setup-dotnet` does not offer a
.NET 12 SDK yet, automatic runs install the
public .NET 11 SDK and pass `PLATFORMIMAGE_TEST_TFM=net11.0` (the script maps that to the repo's
`_MauiDotNetVersionMajor`/`Minor` host TFM override). The same 16 tests pass locally on both
.NET 11.0.101/`net11.0` and .NET 12.0.100/`net12.0`; a manual `workflow_dispatch` run can still
supply an optional `.NET 12 SDK tarball URL` (`sdk_url`) to run the exact `net12.0` target.
Local runs:

```sh
# Default repo target (requires .NET 12 SDK)
DOTNET=<dotnet12> sh eng/openharmony/run-platformimage-tests.sh
# Public SDK fallback (e.g. .NET 11 SDK)
DOTNET=<dotnet11> PLATFORMIMAGE_TEST_TFM=net11.0 sh eng/openharmony/run-platformimage-tests.sh
```

To make it a required PR check, add `PlatformImage host tests` to the branch protection/ruleset
required checks in GitHub repository settings.

**Status 2026-12-22:** `feature/openharmony` is currently unprotected (GitHub API reports no
branch protection and no rulesets); the `openharmony-platformimage.yml` workflow runs on every
push/PR with check name `PlatformImage host tests` and Run `50934402137` was green. Making the
check required is a repository-policy decision: if PR-based flow is adopted, add a ruleset
requiring status check context `PlatformImage host tests` on the target branch(es) (avoid
blocking direct maintenance pushes unless PR flow is intended). Example non-destructive ruleset
creation (review before applying; requires admin): `gh api repos/springmin/maui-ohos/rulesets
--method POST --input ruleset.json` with a ruleset containing a `required_status_checks` rule
whose `required_status_checks[].context` is `PlatformImage host tests`.

## Test-host note

The default mode prefers the xunit console runner when it is present in the NuGet cache, then
falls back to the normal VSTest host. The OpenHarmony development host's VSTest resolves
`DOTNET_ROOT` through a home-directory symlink and cannot launch testhost, while the console
runner passes `25/25`; CI uses a normal .NET host and can use either path. `--tfm` does not run
the tests, so the Core/Controls gate is unaffected.

## Boundaries

- Core/Controls split: Core owns the dependency-clean internal platform services; Controls owns
  the public handler/host surface and the file-system bridge until the compiler blocker is
  resolved.
- This gate covers the platform slice and the Core/Controls assemblies. Device and HAP packaging
  tests stay in the OpenHarmony workload repository (`test/maui-platform-verify`,
  `test/hello-maui-*`).
- The `maui-openharmony` workload extension is declared in
  `src/Workload/Microsoft.NET.Sdk.Maui.Manifest/WorkloadManifest.in.json`; it becomes installable
  when the `openharmony` workload is on a registered feed.
