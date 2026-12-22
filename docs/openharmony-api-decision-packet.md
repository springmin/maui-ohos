# OpenHarmony slice — MAUI API board decision packet

**Date:** 2026-12-22
**Status:** ready for MAUI API board review; no visibility changes were applied in this pass.
**Guide:** `docs/openharmony-api-review.md`,
`docs/openharmony-api-review-controls-41.md`, `docs/openharmony-api-proposal.md`.
**Authority:** `src/Core/src/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt` and
`src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt`.

## 1. Decision summary — requested dispositions

| # | Decision | Recommendation | Why / impact if internalized |
| --- | --- | --- | --- |
| D1 | **Handler set + view base**: keep the 29 `OpenHarmony*Handler` classes, `OpenHarmonyView`, `OpenHarmonyViewHandler<TVirtualView>` public (MAUI handler pattern), or internalize them as one group | **Keep public** (current proposal) | Matches every MAUI platform's customizable handler/mapper model and `UseOpenHarmony` registration. Internalizing the group would also internalize `OpenHarmonyView` and mapper extension points; apps/custom handlers would lose the extension surface. If the board chooses internalize-as-one-group, regenerate Core/Controls baselines and update workload harness/app callers. |
| D2 | **Media surface reduction**: `OpenHarmonyMediaElementSurface` currently exposes 29 members (15 methods, 14 properties/events), including handler lifecycle plumbing | **Keep playback/events public; internalize handler-only lifecycle methods** (`Attach`, `Detach`, `AttachOverlay`, `DetachOverlay`, `Arrange`, `SetAspect`, `SetSource`; board may confirm the exact member list against the baseline) | Playback/event API (`PlayAsync`, `PauseAsync`, `StopAsync`, `SeekAsync`, `SetVolumeAsync`, `SetMutedAsync`, states/events/source types) stays app-facing. Lifecycle plumbing is handler-owned and not a useful app contract. This is the largest safe Controls surface reduction. |
| D3 | **Feature APIs** (Core): keep `OpenHarmonyMap`/`OpenHarmonyMapLauncher`/`OpenHarmonyPush`/`OpenHarmonyAccount`/`OpenHarmonyLiveView`/`OpenHarmonyTextToSpeech`/`OpenHarmonySecureStorage`/`OpenHarmonySubWindow` and their result/status/event types public (plus Map/Push/etc. helpers), or internalize them and expose only via MAUI interfaces/extensions | **Keep public** for the initial platform surface | They expose OpenHarmony-only device capabilities with no cross-platform MAUI interface equivalent (Map/Push/Account/LiveView/TTS/SecureStorage/SubWindow). Internalizing would force workload/harness and app callers to use reflection or slice internals; the public types are additive and unshipped. If internalized, update the workload harness/apps and baseline in the same PR. |
| D4 | **`OpenHarmonyView` 322-member surface**: keep the full public member set or trim to members handlers/apps actually need | **Accept baseline for initial platform PR; schedule a follow-up trim** | The view base carries the compositor/handler-extension surface; immediately removing members risks app/harness compatibility and delays upstreaming. Document member categories and revisit after initial PR feedback/usage data. |

## 2. Baseline facts (verified 2026-12-22)

- **Core baseline:** 57 public types / 3,689 lines:
  - 48 OpenHarmony types;
  - 9 stock MAUI platform-neutral types (`ElementExtensions`, `IImageSourcePartSetter`,
    `ImageSourcePartLoader`, `StrokeExtensions`, `SwipeViewExtensions`, `TimeExtensions`,
    `ViewExtensions`, `WindowExtensions`, `WrapperView`).
- **Controls baseline:** 42 public types / 8,678 lines:
  - 41 Controls-bound OpenHarmony types;
  - `MauiOpenHarmonyExtensions` entry point (0 members, counted separately from the 41).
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

The 29 handlers follow the MAUI pattern (public parameterless constructor + static mapper,
registered by `MauiOpenHarmonyExtensions.UseOpenHarmony`). Keeping them public preserves custom
handler/mapper extension, consistent with Windows/Android/iOS/OSX handlers. The only viable
alternate disposition is internalizing the handlers **and** `OpenHarmonyView` +
`OpenHarmonyViewHandler<TVirtualView>` together. The packet recommends public.

### D2 — Media surface member reduction

Media app-facing surface to keep public:
- Properties/events: `IsSupported`, `State`, `Position`, `Duration`, `VideoWidth`,
  `VideoHeight`, `MediaOpened`, `StateChanged`, `PositionChanged`, `DurationChanged`, `Failed`,
  `SizeChanged`, `Ended`;
- Playback/control methods: `PlayAsync`, `PauseAsync`, `StopAsync`, `SeekAsync`,
  `SetVolumeAsync`, `SetMutedAsync`;
- source/result/status/event/result event-arg types and `IOpenHarmonyMediaElementView`.

Proposed internalization (handler lifecycle plumbing):
`Attach`, `Detach`, `AttachOverlay`, `DetachOverlay`, `Arrange`, `SetAspect`, `SetSource`.
If approved, update the baseline and the workload `maui-platform-verify` pins/tests that call
those methods directly (if any) in the same change, then re-run the analyzer gate.

### D3 — Feature APIs (Core)

Keep public for initial surface:
- Map: `OpenHarmonyMap`, `OpenHarmonyMapCapability`, `OpenHarmonyMapLauncher`,
  `OpenHarmonyMapMarker`, `OpenHarmonyMapMarkerClickEventArgs`, `OpenHarmonyMapRegion`,
  `OpenHarmonyMapRegionEventArgs`;
- Account/identity: `OpenHarmonyAccount`, `OpenHarmonyAccountResult`,
  `OpenHarmonyAccountStatus`;
- Push: `OpenHarmonyPush`, `OpenHarmonyPushStatus`, `OpenHarmonyPushToken`;
- LiveView: `OpenHarmonyLiveView`, `OpenHarmonyLiveViewStatus`, `OpenHarmonyLiveViewUpdate`;
- TTS/SecureStorage/SubWindow: `OpenHarmonyTextToSpeech`, `OpenHarmonySecureStorage`,
  `OpenHarmonySubWindow`, `OpenHarmonySubWindowEventArgs`, `OpenHarmonySubWindowEventKind`,
  `OpenHarmonySubWindowTouchEventArgs`, `OpenHarmonyOpenWindowResult`;
- entry/platform: `OpenHarmonyPlatformApplication`, `OpenHarmonyMauiAppHost`,
  `MauiOpenHarmonyExtensions`.

If the board chooses internalization for any group, the PR must update all callers in
`ohos-workload` test apps/verification harness and regenerate `Core`/`Controls`
`PublicAPI.Unshipped.txt`.

### D4 — `OpenHarmonyView` trims

`OpenHarmonyView` exposes the platform view/compositor hooks and properties consumed by the
slice handlers and custom handler extension points. The packet recommends landing the initial
platform PR with the existing surface and doing a follow-up trim after board/consumer feedback;
record accepted member categories rather than deleting API without usage evidence. If the board
requires trimming before merge, split into a separate no-behavior-change PR that removes only
members unused by handlers, workload harness, and platform tests.

## 4. API review checklist / evidence

- [x] Count reconciliation documented (Core 57 / Controls 42; 48+9 and 41+1 buckets).
- [x] No mutable public setters in Controls baseline.
- [x] XML docs added for 7 handlers + accessibility node/enum; media/accessibility/host types
      already documented.
- [x] Proposal count drift resolved (`OpenHarmonyCollectionViewExtensions` = 4).
- [x] PublicApiAnalyzers validate gate wired into `eng/openharmony/verify-slice.sh --tfm`.
- [ ] API board disposition for D1–D4.
- [ ] Visibility edits + baseline regeneration + `verify-slice.sh --tfm` (after disposition).
- [ ] Workload harness/app caller updates if anything is internalized.
- [ ] Upstream PR (only after explicit confirmation; preserve history; no fork-only policy).

## 5. Validation commands after board disposition

```sh
eng/openharmony/verify-slice.sh --tfm
# expected: Core + Controls + PublicApiAnalyzers validation pass
sh eng/openharmony/run-platformimage-tests.sh
# expected: 16/16 (PlatformImage host tests; CI check name: PlatformImage host tests)
```

Related triage of documented UI limits: [`openharmony-ui-limits-triage.md`](openharmony-ui-limits-triage.md).
