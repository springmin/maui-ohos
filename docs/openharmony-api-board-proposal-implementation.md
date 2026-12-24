# OpenHarmony API board — proposal reference implementation and impact analysis

**Date:** 2026-12-23  
**Status:** proposal / reference implementation only; not a board disposition and not merged to
`feature/openharmony`. No upstream PR, comment, branch, tag, or shipped-API change.
**Proposal branch:** `springmin/maui-ohos`
`proposal/openharmony-api-board-disposition` (`bb0b341766`, based on
`feature/openharmony` `8672b74600`)  
**Paired workload branch:** `springmin/ohos-workload`
`proposal/openharmony-api-board-disposition` (`64a441f1f7`, based on
`feature/openharmony-12` `1826c55658`)  
**Upstream review request:** [`dotnet/maui#42384`](https://github.com/dotnet/maui/issues/42384)
(opened 2026-12-24; awaiting API board/maintainer disposition).
**Related:** [`openharmony-api-decision-packet.md`](openharmony-api-decision-packet.md),
[`openharmony-api-review.md`](openharmony-api-review.md),
[`openharmony-api-proposal.md`](openharmony-api-proposal.md),
[`openharmony-view-member-classification.md`](openharmony-view-member-classification.md),
[`openharmony-api-board-internal-alignment.md`](openharmony-api-board-internal-alignment.md).

## 1. Purpose and assumption

The decision packet leaves D1–D4 to the MAUI API board / maintainers and the OpenHarmony
product/platform owner. Rather than asking for an abstract ruling first, this proposal branch
implements the packet's **recommended** dispositions as a concrete, reversible reference
implementation so the board can review a compiling, baseline-validated, removable version and
react to specific choices.

This branch does **not** claim the board already agreed. Every change is unshipped
(`PublicAPI.Unshipped.txt` only), no `PublicAPI.Shipped.txt` entry or `mark-shipped` state was
touched, and the branch is not merged into `feature/openharmony`. The assumed dispositions are:

| Decision | Recommended assumption | State on the proposal branch |
| --- | --- | --- |
| D1 — handler set + view base | Keep public (43 handler types incl. `OpenHarmonyViewHandler<TVirtualView>` + `OpenHarmonyView`) | **Unchanged**; current public surface retained |
| D2 — media surface reduction | Keep playback/events public; internalize handler-only lifecycle plumbing (10 members) | **Implemented** on the proposal branch (`bb0b341766`) |
| D3 — feature APIs | Keep 3 entry/platform types + 23 OpenHarmony capability types public for the initial PR | **Unchanged**; separate-package option documented below |
| D4 — `OpenHarmonyView` 322-member surface | Accept baseline initially; classify members and plan any trim before the first stable API ship | **Unchanged**; classification + pre-stable trim plan added |

## 2. D2 implementation details

Internalized in `src/Core/src/Platform/OpenHarmony/OpenHarmonyMediaElement.cs` (Controls assembly)
and removed from `src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt`:

- constructor `OpenHarmonyMediaElementSurface(Func<string>? windowIdResolver = null)`;
- `Attach()`, `Detach()`, `AttachOverlay()`, `DetachOverlay()`, `Arrange(Rect frame)`,
  `SetSource(OpenHarmonyMediaSource source)`, `SetAspect(OpenHarmonyMediaAspect aspect)`;
- `OnOverlaySlotPreempted(int slot)` and `IsOverlaySlotEngaged`.

`OnOverlaySlotPreempted`/`IsOverlaySlotEngaged` remain explicit `IOpenHarmonyOverlaySlotOwner`
implementations (the interface still works for the slot pool); the same-assembly
`OpenHarmonyMediaElementHandler` continues calling the internal members. The surface type and
its 19 app-facing playback/event members stay public; `OpenHarmonyMediaElementHandler.Surface`
remains public:

- methods: `PlayAsync`, `PauseAsync`, `StopAsync`, `SeekAsync`, `SetVolumeAsync`, `SetMutedAsync`;
- properties/events: `IsSupported`, `State`, `Position`, `Duration`, `VideoWidth`, `VideoHeight`,
  `MediaOpened`, `StateChanged`, `PositionChanged`, `DurationChanged`, `Failed`, `SizeChanged`,
  `Ended`.

Baseline delta on the proposal branch:

| Assembly baseline | Before | After | Delta |
| --- | ---: | ---: | ---: |
| Core `PublicAPI.Unshipped.txt` | 3,689 lines / 57 public types | 3,689 lines / 57 public types | 0 |
| Controls `PublicAPI.Unshipped.txt` | 8,678 lines / 42 public types | 8,668 lines / 42 public types | -10 lines |
| `OpenHarmonyMediaElementSurface` public members | 29 | 19 | -10 |

Paired workload harness update (`ohos-workload` proposal branch `64a441f1f7`):
`test/maui-platform-verify/Program.cs` source pins now assert the internal lifecycle members and
explicit interface implementations (the harness compiles the slice sources into its own
assembly, so its behavioral media checks continue to run unchanged). Recheck before any board
decision whether any app/toolkit consumer needs direct `new OpenHarmonyMediaElementSurface(...)`;
the decision packet already flagged the constructor as board-to-confirm. If direct construction
is required, keeping only the constructor public is a one-line baseline/source adjustment.

## 3. Validation evidence

Local real-TFM gate on the proposal branch (warnings-as-errors, Release, `PublicApiAnalyzers`
Validate):

```sh
sh eng/openharmony/verify-slice.sh --tfm
# -> build net11.0-openharmony20.0 Microsoft.Maui.Core
# -> build net11.0-openharmony20.0 Microsoft.Maui.Controls
# -> verify-slice: OK
```

The standalone slice compile vehicle also built for `net11.0-openharmony20.0` with
warnings-as-errors (`sh eng/openharmony/verify-slice.sh --slice-tfm` -> `verify-slice: OK`).

Local environment note: the host's default .NET 11 SDK compiler rejects the repository's
Roslyn 5.13 `Controls.BindingSourceGen` analyzer with CS9057 (the same reason the existing
runtime CI `maui-core-build` job uses `RunAnalyzers=false`); the gate above was run with the
repository-required .NET 12 preview Roslyn host and the net11 OpenHarmony 1.0.7 workload packs,
so the real Release build and PublicAPI validation ran unchanged.

Cross-repo CI on the proposal pairs (`ohos-workload` branch `64a441f1f7` compiling
`maui-ohos` `bb0b341766`):

| Workflow | Run | Result |
| --- | ---: | --- |
| `interaction-regression` | `51455612382` | **success** |
| `pixel-regression` | `51455618150` | **success** |
| `ohos-workload-selftest` | `51455623751` | **success** |

No upstream PR/comment/branch/tag was created; no frozen 11.0.2/release branch or upstream
repository was modified.

## 4. Alternative disposition impact analysis

### D1 alternative — internalize the handler set + view base as one group

- **Scope:** 44 public types would become internal: 43 handler types (15 Core including
  `OpenHarmonyViewHandler<TVirtualView>`, 28 Controls concrete handlers) + `OpenHarmonyView`.
- **Baseline impact:** roughly 683 entry lines removed (Core handlers 89 + OpenHarmonyView 339;
  Controls handlers 255). Type count would drop from Core 57 to 41 and Controls 42 to 14;
  `OpenHarmonyMediaElementHandler.Surface` and all handler mapper/member entries disappear with
  their types. `MauiOpenHarmonyExtensions.UseOpenHarmony`/registration stays public.
- **Caller impact:** `MauiOpenHarmonyExtensions.SliceHandlers` is same-assembly and keeps
  working. The real loss is the documented platform-extension surface: apps/custom handlers
  cannot derive `OpenHarmonyViewHandler<T>`/`OpenHarmonyView` or customize handler mappers.
  `ohos-workload/test/maui-compat-app/CompatDrawingViewHandler.cs` is an existing custom
  `OpenHarmonyViewHandler`/`OpenHarmonyView.Draw` consumer, and
  `ohos-workload/test/hello-maui-app/MediaElementProbe.cs` references
  `OpenHarmonyMediaElementHandler`; both harnesses compile slice sources today, but a released
  app referencing the packaged assemblies would need a replacement extension API or
  InternalsVisibleTo (not suitable for apps).
- **Other assembly impact:** `src/Core/maps/src/Handlers/Map/MapHandler.OpenHarmony.cs` has
  `MapHandler : ViewHandler<IMap, OpenHarmonyView>` in the separate `Microsoft.Maui.Maps`
  assembly. Internalizing `OpenHarmonyView` would require an InternalsVisibleTo or a changed
  MapHandler base contract plus Maps baseline review.
- **Board message:** D1 is high-cost and contradicts MAUI's public handler customization model;
  the proposal's keep-public recommendation remains the lowest-risk path.

### D3 alternative — internalize capability types or split into a separate extension package

- **Scope:** 26 public types total = 3 entry/platform types (`MauiOpenHarmonyExtensions`,
  `OpenHarmonyMauiAppHost`, `OpenHarmonyPlatformApplication`, 18 Controls lines) + 23 capability
  types (250 baseline lines: 22 in Core = 245 lines, plus `OpenHarmonyOpenWindowResult` = 5
  Controls lines). By group: Map 7 types/60 lines, Account 3/28, Push 3/27, LiveView 3/49,
  TTS 1/7, SecureStorage 1/9, SubWindow/result 5/70.
- **If internalized without a replacement package:** capability types disappear from public API
  (250 lines); Map has a cross-platform `IMap` path, but Account/Push/LiveView/TTS/SecureStorage/
  SubWindow have no cross-platform MAUI interface equivalent. Apps could no longer call them
  directly; `ohos-workload` tests/docs/workflows reference them across Map (4 files), Account/
  Push/LiveView/TTS (2 each), SecureStorage (3), SubWindow (8), including
  `test/maui-platform-verify/Program.cs`, `test/hello-maui-app/{App,SecureStorageProbe,MediaElementProbe}.cs`,
  `test/hello-maui-hybrid/App.cs`, `test/reference-lob/Pages.cs`,
  `.github/workflows/{interaction-regression,pixel-regression,host-export-contract}.yml`, and
  `docs/openharmony-hap-packaging.md`. `MauiOpenHarmonyExtensions` also wires the capability
  implementations into DI/Essentials from the same assembly, so those call sites would move or
  need internal forwarders.
- **If split into a separate platform extension package:** entry/platform types stay public in
  `Microsoft.Maui.*`; create a new package/assembly and baseline for the 23 capability types,
  remove the 250 lines from Core/Controls (the `OpenHarmonyOpenWindowResult` enum lives in
  `OpenHarmonyApplicationHandler.cs` and is also used by
  `OpenHarmonyApplicationHandler.LastOpenWindowResult`, so that cross-assembly dependency must
  be resolved first), add package references to workload test apps/templates, update docs and
  feeds/versions, and keep apps opted in. This is a larger packaging/release change than the
  initial platform PR and does not reduce code; it mainly limits the public API surface in
  `Microsoft.Maui.*`. It is better decided before any stable API ship.
- **Board message:** D3 is the main product/API-policy choice; keeping the capability types
  public for the initial additive, unshipped PR preserves the documented device capabilities.
  The proposal branch leaves them unchanged and has the impact inventory ready if the board
  prefers a later extension-package split.

### D4 alternative — trim `OpenHarmonyView` before merge

[`openharmony-view-member-classification.md`](openharmony-view-member-classification.md)
classifies all **338** member entry lines (200 distinct names) into:

- **A — app/custom-handler extension contract:** 6 members / 7 lines (`VirtualView`, `Children`,
  `ViewChildren`, `Frame`, constructor, virtual `Draw`);
- **C — compositor/input/render internals:** 47 members / 48 lines (draw/hit-test/geometry/
  animation/constant/static hook members);
- **H — handler-facing mapped state/callbacks:** 147 members / 283 lines.

If the board requires a trim before merge, category C is the lowest-risk first batch (internalize
slice-internal draw/hit-test/geometry helpers without changing app-facing behavior), followed by
usage-evidence review of H per control. Category A is needed while handlers/view remain public.
Any trim must land as a no-behavior-change PR before the first stable API ship; removing public
members after `mark-shipped` would be breaking. Every trim must regenerate the Core baseline and
pass `eng/openharmony/verify-slice.sh --tfm` plus interaction/pixel/selftest.

## 5. Communication order and next steps

1. **Internal product/platform alignment first:** confirm D3's capability API commitment (keep
   public vs later extension package) and D4's pre-stable trim promise; confirm D2's constructor
   internalization is acceptable to the intended toolkit adapter or request the constructor stay
   public.
2. **Take the evidence to the MAUI API board / Core and Controls maintainers:** share the
   decision packet, this proposal branch's compile/baseline/CI results, the D1/D3/D4 alternative
   impact tables, and the classification appendix. Ask for an explicit per-decision disposition
   rather than treating the reference branch as already accepted.
3. **Finalize after disposition:** apply only the accepted choices to `feature/openharmony`,
   regenerate the affected PublicAPI baseline(s), re-run `verify-slice.sh --tfm` and
   interaction/pixel/selftest, then prepare an upstream PR. No upstream comment/PR/tag or
   `mark-shipped` action is taken until the user explicitly confirms; frozen 11.0.2/release
   branches and existing upstream history remain untouched.
