# OpenHarmony slice — MAUI API board decision packet

**Date:** 2026-12-22
**Updated:** 2026-12-23 (corrected handler counts, D2 member list/caller evidence, D3
entry-vs-capability split, and D4 stable-release trim constraint; proposal reference branch
implements the recommended D1–D4 assumption, D2 only as a reversible visibility change)
**Status:** ready for MAUI API board review; `feature/openharmony` has no visibility changes.
The proposal branch `proposal/openharmony-api-board-disposition` (`bb0b341766`) implements D2 and
adds the D1/D3 alternative impact analysis + D4 classification, see
[`openharmony-api-board-proposal-implementation.md`](openharmony-api-board-proposal-implementation.md).
Internal fork/product/workload alignment was completed on 2026-12-24 under the long-term
maintenance ownership split, see
[`openharmony-api-board-internal-alignment.md`](openharmony-api-board-internal-alignment.md).
It is not merged, not shipped, and no upstream implementation PR was opened; the API review
request was opened as [`dotnet/maui#42384`](https://github.com/dotnet/maui/issues/42384) on
2026-12-24 and awaits board/maintainer disposition.
**Guide:** `docs/openharmony-api-review.md`,
`docs/openharmony-api-review-controls-41.md`, `docs/openharmony-api-proposal.md`.
**Authority:** `src/Core/src/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt` and
`src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt`.

## 1. Decision summary — requested dispositions

| # | Decision | Recommendation | Why / impact if internalized |
| --- | --- | --- | --- |
| D1 | **Handler set + view base**: keep all 42 concrete `OpenHarmony*Handler` classes plus `OpenHarmonyView` and `OpenHarmonyViewHandler<TVirtualView>` public (43 handler types total: Core 15 including `OpenHarmonyViewHandler<TVirtualView>`, Controls 28; MAUI handler pattern), or internalize them as one group | **Keep public** (current proposal) | Matches every MAUI platform's customizable handler/mapper model and `UseOpenHarmony` registration. Internalizing the group would also internalize `OpenHarmonyView` and mapper extension points; apps/custom handlers would lose the extension surface. If the board chooses internalize-as-one-group, regenerate Core/Controls baselines and update workload harness/app callers. |
| D2 | **Media surface reduction**: `OpenHarmonyMediaElementSurface` currently exposes 29 members (15 methods incl. constructor, 14 properties/events), including handler lifecycle plumbing | **Keep playback/events public; internalize handler-only lifecycle members** (`Attach`, `Detach`, `AttachOverlay`, `DetachOverlay`, `Arrange`, `SetAspect`, `SetSource`, `OnOverlaySlotPreempted`, `IsOverlaySlotEngaged`, and the `windowIdResolver` constructor; board to confirm the final list) | Playback/event API (`PlayAsync`, `PauseAsync`, `StopAsync`, `SeekAsync`, `SetVolumeAsync`, `SetMutedAsync`, states/events/source types) stays app-facing; the 10 proposed internal members are handler-owned lifecycle plumbing. This is the largest safe Controls surface reduction. The workload `maui-platform-verify` source harness directly constructs the surface and calls `Attach`/`SetSource`/`Detach`; verify/update it with the baseline change. |
| D3 | **Feature APIs** (Core): keep the 3 entry/platform types public and the 23 OpenHarmony capability types (Map 7, Account 3, Push 3, LiveView 3, TTS/SecureStorage/SubWindow/result 7) public, or internalize capability groups and expose only via MAUI interfaces/extensions | **Keep public** for the initial platform surface; entry/platform types are mandatory public; revisit capability grouping only if the board prefers a separate platform extension package | The capability APIs expose OpenHarmony-only device features with no cross-platform MAUI interface equivalent. Contract scan shows `OpenHarmonyMauiAppHost` is resolved by `TestCases.HostApp` and the capability groups are referenced across `ohos-workload` templates/workflows/docs; internalizing now would force reflection/slice internals and workload updates. The public types are additive and unshipped. If internalized, update all callers and regenerate the Core/Controls baselines in the same PR. |
| D4 | **`OpenHarmonyView` 322-member surface**: keep the full public member set or trim to members handlers/apps actually need | **Accept baseline for initial platform PR; record member categories; plan any trim before the first stable API ship (or under an explicit preview/breaking policy)** | The view base carries the compositor/handler-extension surface (152 properties + 33 methods); immediately removing members risks app/harness compatibility and delays upstreaming. Public removal after the first stable release would be a breaking change, so a post-stable trim cannot be assumed as an ordinary follow-up. If the board requires trimming before merge, split it into a separate no-behavior-change PR with usage evidence. |

## 2. Baseline facts (verified 2026-12-22; counts corrected 2026-12-23)

- **Core baseline:** 57 public types / 3,689 lines:
  - 48 OpenHarmony types;
  - 9 stock MAUI platform-neutral types (`ElementExtensions`, `IImageSourcePartSetter`,
    `ImageSourcePartLoader`, `StrokeExtensions`, `SwipeViewExtensions`, `TimeExtensions`,
    `ViewExtensions`, `WindowExtensions`, `WrapperView`).
- **Controls baseline:** 42 public types / 8,678 lines:
  - 41 Controls-bound OpenHarmony types;
  - `MauiOpenHarmonyExtensions` entry point (0 members, counted separately from the 41).
- **Handler type counts:** 43 handler types across the two baselines:
  - Core: 15 types = 14 concrete `OpenHarmony*Handler` classes + `OpenHarmonyViewHandler<TVirtualView>`;
  - Controls: 28 concrete `OpenHarmony*Handler` classes;
  - 42 concrete handlers total. The earlier "29 handler classes" wording was imprecise
    (Controls' 28 concrete handlers + `OpenHarmonyViewHandler<TVirtualView>`).
- **`OpenHarmonyView` baseline:** 322 public member entries = 152 properties
  (137 read-write, 15 read-only; 289 accessor lines) + 33 methods (including the constructor);
  no public events or fields.
- **`OpenHarmonyMediaElementSurface` baseline:** 29 members = 15 methods (including the
  constructor) + 14 property/event entries.
- Proposal `docs/openharmony-api-proposal.md`: 90 types (48 Core + 41 Controls + entry point);
  every proposal type exists in a baseline.
- All entries live in `PublicAPI.Unshipped.txt` (no shipped API compatibility burden until
  approval); `PublicApiAnalyzers` Validate passes for both assemblies.
- Namespace is `Microsoft.Maui.Platform`; nullable annotations are generated; trimming/AOT is
  analyzed (OpenHarmony NativeAOT enabled); handlers are mapper-based.
- XML docs completed for the seven handler gaps and public accessibility node/enum on
  2026-12-22; `OpenHarmonyCollectionViewExtensions` proposal count is 4 (drift resolved).
- Core/Controls split source of truth: `OpenHarmonyCoreSlice.props` (149 slice files: 76 Core,
  73 Controls; 10 Controls-bound helper blocks documented in
  `docs/openharmony-split-boundary.md`).

## 3. Per-decision details

### D1 — Handler set and view base

The handler set is 42 concrete handlers (14 in Core, 28 in Controls) plus
`OpenHarmonyViewHandler<TVirtualView>` (43 handler types total) and `OpenHarmonyView`. They
follow the MAUI pattern (public parameterless constructor + static mapper, registered by
`MauiOpenHarmonyExtensions.UseOpenHarmony`). Keeping them public preserves custom
handler/mapper extension, consistent with Windows/Android/iOS/OSX handlers. The only viable
alternate disposition is internalizing the handlers **and** `OpenHarmonyView` +
`OpenHarmonyViewHandler<TVirtualView>` together. The packet recommends public.

### D2 — Media surface member reduction

`OpenHarmonyMediaElementSurface` has 29 members: 19 app-facing members and 10 proposed
internalization candidates (9 handler lifecycle members + the handler-owned constructor).

Media app-facing surface to keep public:
- Properties/events: `IsSupported`, `State`, `Position`, `Duration`, `VideoWidth`,
  `VideoHeight`, `MediaOpened`, `StateChanged`, `PositionChanged`, `DurationChanged`, `Failed`,
  `SizeChanged`, `Ended`;
- Playback/control methods: `PlayAsync`, `PauseAsync`, `StopAsync`, `SeekAsync`,
  `SetVolumeAsync`, `SetMutedAsync`;
- source/result/status/event/result event-arg types and `IOpenHarmonyMediaElementView`.

Proposed internalization (handler lifecycle plumbing; 10 members incl. constructor):
- lifecycle methods: `Attach`, `Detach`, `AttachOverlay`, `DetachOverlay`, `Arrange`,
  `SetAspect`, `SetSource`, `OnOverlaySlotPreempted`;
- overlay state: `IsOverlaySlotEngaged`;
- constructor: `OpenHarmonyMediaElementSurface(Func<string>? windowIdResolver = null)`
  (handler-owned window resolver; board to confirm whether apps need direct construction).

Proposal reference implementation (2026-12-23, branch only): the 10 members above are internal
on `proposal/openharmony-api-board-disposition` (`bb0b341766`); Controls baseline moves
8,678 -> 8,668 lines (`OpenHarmonyMediaElementSurface` 29 -> 19 public members), the type and
playback/event surface stay public, and explicit `IOpenHarmonyOverlaySlotOwner` implementations
preserve slot-pool behavior. The paired `ohos-workload` proposal branch updates the harness source
pins only. Board should still confirm whether direct surface construction is needed.

Caller evidence (2026-12-23):
- `OpenHarmonyMediaElementHandler` (same assembly) calls
  `Attach`/`Detach`/`SetSource`/`SetAspect`/`AttachOverlay`/`DetachOverlay`/
  `OnOverlaySlotPreempted`/`IsOverlaySlotEngaged`; `OpenHarmonyWebViewHandler` uses
  `ReleaseWindowOverlays`/`OnJsMessage` inside the slice.
- `ohos-workload/test/maui-platform-verify/Program.cs` directly constructs
  `new OpenHarmonyMediaElementSurface()` and calls `Attach`/`SetSource`/`Detach` (plus the
  playback/event surface) for A-M1 verification. That harness currently compiles the slice
  sources into its own assembly, so internal members remain visible there, but it must be
  rechecked/updated if it switches to reference assemblies.
- No other direct callers of the lifecycle methods were found in the slice tests.

If approved, update the Controls baseline and any affected workload/harness inputs in the same
change, then re-run the analyzer gate.

### D3 — Feature APIs (Core)

D3 covers 26 types in two layers:

**Entry/platform types — must stay public:**
- `MauiOpenHarmonyExtensions`, `OpenHarmonyMauiAppHost`,
  `OpenHarmonyPlatformApplication`.

**OpenHarmony device capability groups — proposed keep public for initial PR (23 types):**
- Map: `OpenHarmonyMap`, `OpenHarmonyMapCapability`, `OpenHarmonyMapLauncher`,
  `OpenHarmonyMapMarker`, `OpenHarmonyMapMarkerClickEventArgs`, `OpenHarmonyMapRegion`,
  `OpenHarmonyMapRegionEventArgs` (7);
- Account/identity: `OpenHarmonyAccount`, `OpenHarmonyAccountResult`,
  `OpenHarmonyAccountStatus` (3);
- Push: `OpenHarmonyPush`, `OpenHarmonyPushStatus`, `OpenHarmonyPushToken` (3);
- LiveView: `OpenHarmonyLiveView`, `OpenHarmonyLiveViewStatus`, `OpenHarmonyLiveViewUpdate` (3);
- TTS/SecureStorage/SubWindow: `OpenHarmonyTextToSpeech`, `OpenHarmonySecureStorage`,
  `OpenHarmonySubWindow`, `OpenHarmonySubWindowEventArgs`, `OpenHarmonySubWindowEventKind`,
  `OpenHarmonySubWindowTouchEventArgs`, `OpenHarmonyOpenWindowResult` (7).

Caller/contract evidence (2026-12-23):
- `maui-ohos/src/Controls/tests/TestCases.HostApp/OpenHarmonyAotEntry.cs` resolves
  `OpenHarmonyMauiAppHost` from the app host;
- `ohos-workload` templates, HAP packaging docs, and interaction/host-export/pixel workflows
  reference the Map/Push/Account/LiveView/TTS/SecureStorage/SubWindow capability contracts.

If the board prefers a separate platform extension package, revisit capability grouping after
the initial PR. If the board chooses internalization now, the PR must update all callers in
`ohos-workload` test apps/verification harness and regenerate the `Core`/`Controls`
`PublicAPI.Unshipped.txt` baselines.

### D4 — `OpenHarmonyView` trims

`OpenHarmonyView` exposes 322 public members: 152 properties (137 read-write, 15 read-only) and
33 methods (including the constructor); it has no public events/fields. The surface includes
per-control state (calendar, flyout, toolbar, graphics, text/input, scroll, swipe, shell) and
compositor/handler-extension hooks consumed by the slice handlers and custom handler extension
points.

The packet recommends landing the initial platform PR with the existing surface; record
accepted member categories (app-facing / handler-facing / compositor-internal) rather than
deleting API without usage evidence. Any follow-up trim must happen before the first stable API
ship or under an explicit preview/breaking-change policy; a post-stable public-member removal
would be breaking. If the board requires trimming before merge, split it into a separate
no-behavior-change PR that removes only members unused by handlers, workload harness, and
platform tests.

## 4. API review checklist / evidence

- [x] Count reconciliation documented (Core 57 / Controls 42; 48+9 and 41+1 buckets).
- [x] Handler count corrected (43 handler types: 42 concrete + `OpenHarmonyViewHandler<TVirtualView>`).
- [x] D2 member list and direct workload-harness caller evidence documented.
- [x] D3 entry/platform vs device-capability layers documented.
- [x] D4 stable-release trim constraint documented.
- [x] No mutable public setters in Controls baseline.
- [x] XML docs added for 7 handlers + accessibility node/enum; media/accessibility/host types
      already documented.
- [x] Proposal count drift resolved (`OpenHarmonyCollectionViewExtensions` = 4).
- [x] PublicApiAnalyzers validate gate wired into `eng/openharmony/verify-slice.sh --tfm`.
- [x] Proposal reference branch implements recommended D1–D4 assumption (D2 internalized; D1/D3/
      D4 unchanged), D1/D3 alternative impact analysis, and D4 member classification + pre-stable
      trim plan; `verify-slice.sh --tfm` passed locally.
- [x] Paired workload proposal branch updates `maui-platform-verify` source pins.
- [x] Internal fork/product/workload alignment completed (D1 keep public, D2 all 10 internal,
      D3 public initial + owned capability contract, D4 pre-stable trim ownership), recorded in
      [`openharmony-api-board-internal-alignment.md`](openharmony-api-board-internal-alignment.md).
- [ ] API board disposition for D1–D4.
- [ ] Final visibility edits + baseline regeneration + `verify-slice.sh --tfm` after disposition.
- [ ] Final workload harness/app caller updates if the board changes anything beyond the
      proposal.
- [ ] Upstream PR (only after explicit confirmation; preserve history; no fork-only policy).

## 5. Validation commands after board disposition

```sh
eng/openharmony/verify-slice.sh --tfm
# expected: Core + Controls + PublicApiAnalyzers validation pass
sh eng/openharmony/run-platformimage-tests.sh
# expected: 16/16 (PlatformImage host tests; CI check name: PlatformImage host tests)
```

Related triage of documented UI limits: [`openharmony-ui-limits-triage.md`](openharmony-ui-limits-triage.md).
