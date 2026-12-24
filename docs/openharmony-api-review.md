# OpenHarmony slice — public API review

Status: baseline moved to the slice's real assembly and validated; the remaining item is the
upstream API review of the public feature/handler surface.

**Updated 2026-12-23:** decision packet corrected (43 handler types total: 42 concrete handlers
+ `OpenHarmonyViewHandler<TVirtualView>`, D2 lifecycle/constructor member list and workload
harness caller evidence, D3 entry/platform vs device-capability split, and D4 stable-release
trim constraint). A reversible reference implementation was prepared on
`proposal/openharmony-api-board-disposition` (`bb0b341766`): D2 internalizes the 10 media
lifecycle/constructor members (Controls baseline 8,678 -> 8,668 lines, surface 29 -> 19 public
members; Core unchanged 3,689/57; types unchanged), D1/D3/D4 stay at the recommended keep-public
assumption, and the branch adds D1/D3 alternative impact analysis plus the D4
`OpenHarmonyView` member classification and pre-stable trim plan. `verify-slice.sh --tfm` passed
locally; branch-only, unshipped, not merged and no upstream action. Mainline `feature/openharmony`
counts remain Controls 8,678 lines / 42 types and Core 3,689 lines / 57 types; type counts remain
41 Controls-bound + `MauiOpenHarmonyExtensions`, and 48 OpenHarmony Core + 9 stock types. XML
docs for the 7 handler gaps and accessibility node/enum were added on 2026-12-22; API board
visibility decisions and upstream PR preparation remain pending. The ready-to-submit decision
packet is [`openharmony-api-decision-packet.md`](openharmony-api-decision-packet.md), with the
proposal evidence in
[`openharmony-api-board-proposal-implementation.md`](openharmony-api-board-proposal-implementation.md)
and internal long-term ownership alignment in
[`openharmony-api-board-internal-alignment.md`](openharmony-api-board-internal-alignment.md);
documented UI limits are triaged in
[`openharmony-ui-limits-triage.md`](openharmony-ui-limits-triage.md); see also
`runtime-ohos/docs/plans/2026-12-22-ohos-longterm-platform-schedule.md` (L10).

## Current baseline

> **Count clarification (2026-11-12).** The Controls baseline has **42** public types: the 41
> Controls-bound types plus the `MauiOpenHarmonyExtensions` entry point (0 members). The Core
> baseline has **57** types: 48 OpenHarmony types plus nine stock MAUI platform-neutral types
> (`ElementExtensions`, `IImageSourcePartSetter`, `ImageSourcePartLoader`, `StrokeExtensions`,
> `SwipeViewExtensions`, `TimeExtensions`, `ViewExtensions`, `WindowExtensions`, `WrapperView`).
> The 48 + 41 proposal split is therefore correct once the entry point and the stock types are
> accounted for. Details: [`openharmony-api-review-controls-41.md`](openharmony-api-review-controls-41.md).

- `src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt`
  - 8,678 lines total (the full `Microsoft.Maui.Controls` OpenHarmony API; updated 2026-12-22).
  - 41 OpenHarmony public types remain here: the Controls-bound handlers, host, shell/window,
    accessibility and renderer surface.
- `src/Core/src/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt`
  - 3,689 lines: Core's platform-neutral API plus the dependency-clean OpenHarmony slice (updated 2026-12-22).
  - 48 OpenHarmony public types: `OpenHarmonyView`/`OpenHarmonyViewHandler`, the
    ActivityIndicator/CheckBox/IndicatorView/ProgressBar/Switch/Border/GraphicsView/Shape/
    Slider/Stepper/DatePicker/TimePicker/Picker/ScrollView handlers, and the service/feature
    APIs (Account/Map/Push/LiveView/TextToSpeech/...).
- `src/Core/src/Platform/OpenHarmony/OpenHarmonyCoreSlice.props` is the single source of truth
  for the Core/Controls split. `OpenHarmonyFileSystem` moved to Core once the host compiler was
  run with the correct OpenSSL configuration.
- The remaining 41 public types stay in `Microsoft.Maui.Controls` pending the API review.

Before this phase, the slice baseline was 1,734 lines / 156 types under Core, where the slice no
longer compiles. The baseline now follows the assembly that actually contains the types.

## Internalized in this phase

Phase 2/3 implementation types were changed to `internal`:

- Essentials implementations: app info, battery/display, sensors, connectivity, contacts,
  clipboard, file system, pickers, permissions, launchers, browser/share, notifications,
  preferences, geocoding/haptics/flashlight, calendar/email/SMS/phone, printing, diagnostics,
  dispatcher, screenshot, ticker, alert/menu/window/shell helpers.
- Compositor/windowing internals: window surface/renderer/input router/decoration, overlay and
  animation helpers, handler connector, JSON context, font manager, text/styled view helpers.

This reduced the slice surface from 1,734 lines / 156 types to 782 lines / 90 types (66 types
internalized). The `PublicApiAnalyzers` validation (Release, `PublicApiType=Validate`) passes for
both Core and Controls.

## Kept public

- `MauiOpenHarmonyExtensions.UseOpenHarmony` and `OpenHarmonyMauiAppHost` (platform entry points).
- `OpenHarmonyView`, `OpenHarmonyViewHandler<TVirtualView>` and the `OpenHarmony*Handler` classes
  (MAUI handler extension/customization pattern).
- Accessibility API (`OpenHarmonyAccessibility`, action/node types).
- Feature APIs an app may call directly: Map/Push/Account/LiveView/TextToSpeech/SecureStorage,
  media surface/handler and their event/result types, `OpenHarmonyCollectionViewExtensions`.
- These feature APIs were kept public because the workload harness and apps may legitimately use
  them; internalizing them would require updating those callers and an API decision.

## Remaining before an upstream PR

The concrete proposal is in [`openharmony-api-proposal.md`](openharmony-api-proposal.md)
(89 split types: 48 Core + 41 Controls, grouped with member counts and disposition).

1. Submit the public feature/handler surface (48 Core types + 41 Controls types) to the MAUI API
   review, with signatures, platform semantics and compatibility notes.
2. After that review, internalize any feature types the API board classifies as implementation
   detail, and regenerate the baseline.
3. Keep the two baselines (`Core` and `Controls`) in sync with their assemblies; the
   `PublicApiAnalyzers` gate runs in the `--tfm` validation.

The API baseline and analyzer gate are now part of the real-TFM build; no compile-time API drift
can land without updating the baseline.
