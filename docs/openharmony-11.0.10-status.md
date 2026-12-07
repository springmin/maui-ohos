# OpenHarmony MAUI 11.0.10 status

**Date:** 2026-12-07
**Branch:** `slice/11.0.10` at `cc39b1ada5` (same platform slice as `feature/openharmony`
on the MAUI 11.0.10 upstream tree)
**Scope:** current fork status for the MAUI 11.0.10 line, validation evidence, API review,
release layout and the chosen productization route.

## 1. What this line is

`slice/11.0.10` re-bases the OpenHarmony platform slice onto the MAUI 11.0.10 servicing tree.
`git diff feature/openharmony..slice/11.0.10 -- src/Core/src/Platform/OpenHarmony` is empty: the
platform sources are the same. The branch adds the five OpenHarmony port commits (slice import,
Core wiring, Controls extension, `net11.0-openharmony` target/workload, tests/port notes) on top
of the 11.0.10 baseline.

- Slice directory: `src/Core/src/Platform/OpenHarmony/` — **149 C# files**.
- Core/Controls split: **76 files in `Microsoft.Maui.Core`**, **73 in
  `Microsoft.Maui.Controls`** (the split source of truth is `OpenHarmonyCoreSlice.props`).
- Host tests: `src/Core/tests/OpenHarmony.UnitTests/`.
- Real-TFM gate: `eng/openharmony/verify-slice.sh --tfm`.
- Interaction harness: `ohos-workload/test/maui-platform-verify` (826 checks, total 829,
  floor 809) plus the `headless-render` pixel suite.

## 2. Validation

| Gate | Evidence |
|---|---|
| Real-TFM build | `verify-slice.sh --tfm` builds `Microsoft.Maui.Core` + `Microsoft.Maui.Controls` for `net11.0-openharmony<api>` with warnings-as-errors and `PublicApiAnalyzers` Validate |
| Unit tests | `verify-slice.sh` runs the 25 host-runnable slice tests |
| Interaction | `[suite] checks=826 total=829 floor=809 assert=True`; pixel suite passes |
| Device | 11.0.1 kit: 826 checks, JIT, AOT, clean-machine GA pass (`CLEAN-MACHINE GA PASS`) |

The local 11.0.10 re-run needs an available NuGet feed/cache; the `ohos-workload` CI/kit run is
the authoritative device evidence until the 11.0.10 line gets its own clean-machine run.

## 3. Public API review

The API review artifacts restored on this branch:

- [`openharmony-api-review.md`](openharmony-api-review.md) — baseline and review status.
- [`openharmony-api-proposal.md`](openharmony-api-proposal.md) — 90 proposed types.
- [`openharmony-api-review-controls-41.md`](openharmony-api-review-controls-41.md) — Controls
  surface, count reconciliation and findings.

Current baseline after internalization:

- Core: 3,601 lines / 48 OpenHarmony public types (plus nine stock MAUI platform-neutral types).
- Controls: 8,082 lines / 41 OpenHarmony public types + the `MauiOpenHarmonyExtensions` entry
  point (42 types in the baseline).
- Proposal: 48 Core + 41 Controls + 1 entry point = 90 types.

The remaining gate before an upstream MAUI PR is the MAUI API board review of this public
feature/handler surface. The slice itself is compile- and device-verified.

## 4. Productization route

The selected route is **A: continue fork productization**, not an immediate upstream MAUI PR.

- Keep the slice on the fork and publish the `maui-openharmony` workload
  (`extends: ["maui-blazor", "openharmony"]`) through the OpenHarmony workload feed.
- Add the MAUI API review as a prerequisite for any later upstream submission.
- Add a separate CI leg (`verify-slice.sh --tfm`) once the workload manifest/packs are on a
  public feed; do not wire the external workload into the default platform-neutral MAUI CI.

## 5. Open gaps

1. The 11.0.10 release asset/tag is not cut yet; `docs/openharmony-slice-release.md` records the
   planned `ohos-slice-11.0.10` tag.
2. The `maui-openharmony` workload manifest exists in
   `src/Workload/Microsoft.NET.Sdk.Maui.Manifest/WorkloadManifest.in.json`, but the manifest and
   packs are not yet published to a public feed.
3. The 11.0.10 line needs its own clean-machine/device run (the 11.0.1 kit is the current
   device baseline).
4. The API board review is pending; the proposal documents are ready.
5. The release doc previously pointed at `feature/openharmony`/`ohos-slice-1.0.1`; it now
   records the 11.0.10 branch and planned tag.
