# Controls 41 public-type API review

Status: technical review complete; the visibility decisions still need the MAUI API board.
The PublicAPI baselines are the source of truth. **Updated 2026-12-23:** corrected handler
counts (43 handler types total: 42 concrete handlers + `OpenHarmonyViewHandler<TVirtualView>`),
refined the D2 lifecycle member list and workload harness caller evidence, and clarified the
D4 stable-release trim constraint; line counts remain Controls 8,678 / Core 3,689, type counts
42 / 57, and `OpenHarmonyCollectionViewExtensions` proposal count 4. A reversible reference
implementation on `proposal/openharmony-api-board-disposition` (`bb0b341766`) internalizes the
10 D2 members (proposal Controls baseline 8,668 lines; surface 29 -> 19 public members) and adds
the D1/D3 alternative impact analysis + D4 member classification in
[`openharmony-api-board-proposal-implementation.md`](openharmony-api-board-proposal-implementation.md);
`feature/openharmony` and upstream remain untouched, board decisions remain open. XML docs are
complete.

## 1. Count reconciliation

| Scope | Baseline | Types | Lines | Notes |
|---|---|---:|---:|---|
| Controls | `src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt` | **42** | 8,678 | 41 Controls-bound types + `MauiOpenHarmonyExtensions` (entry point, 0 members) |
| Core | `src/Core/src/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt` | **57** | 3,689 | 48 OpenHarmony types + 9 stock MAUI platform-neutral types |
| Proposal | `docs/openharmony-api-proposal.md` | **90** | — | 48 Core + 41 Controls + 1 entry point; every proposal type exists in a baseline |

The documented "41 Controls" is correct for the Controls-bound surface; the baseline's 42nd type
is the `MauiOpenHarmonyExtensions` entry point. The documented "48 Core" excludes nine stock MAUI
types that the Core baseline also contains:

`ElementExtensions`, `IImageSourcePartSetter`, `ImageSourcePartLoader`, `StrokeExtensions`,
`SwipeViewExtensions`, `TimeExtensions`, `ViewExtensions`, `WindowExtensions`, `WrapperView`.

The proposal table has no type that is absent from the baselines, so this is a counting/clarity
issue, not missing API. Recommend spelling the three buckets out in both review docs.

## 2. Findings

### 2.1 Media surface is the only large Controls implementation surface

`OpenHarmonyMediaElementSurface` has 29 members (15 methods including the constructor, 14
properties/events). Ten are handler lifecycle/plumbing rather than app API:

`Attach`, `Detach`, `AttachOverlay`, `DetachOverlay`, `Arrange`, `SetAspect`, `SetSource`,
`OnOverlaySlotPreempted`, `IsOverlaySlotEngaged`, and the
`OpenHarmonyMediaElementSurface(Func<string>? windowIdResolver = null)` constructor.

The handler already exposes `PlayAsync`/`PauseAsync`/`SeekAsync`/`StopAsync` and the event
surface. **Recommendation:** internalize the handler-only lifecycle members and keep the
app-facing playback/event members public; the board should confirm whether direct construction
of the surface is needed (constructor stays public if so). This is the largest safe reduction in
the Controls surface; it needs an API-board decision because a media app may use the surface
directly today.

Proposal branch implementation (2026-12-23): all 10 members (including the constructor) are
internal on `proposal/openharmony-api-board-disposition` (`bb0b341766`); the surface type and 19
playback/event members stay public, explicit `IOpenHarmonyOverlaySlotOwner` implementations keep
the slot pool working, and the Controls baseline moves 8,678 -> 8,668 lines. The paired
`ohos-workload` proposal branch updates only the `maui-platform-verify` source pins.

Caller evidence (2026-12-23): `OpenHarmonyMediaElementHandler` (same assembly) calls
`Attach`/`Detach`/`SetSource`/`SetAspect`/`AttachOverlay`/`DetachOverlay`/
`OnOverlaySlotPreempted`/`IsOverlaySlotEngaged`. The `ohos-workload` `maui-platform-verify`
source harness directly constructs `new OpenHarmonyMediaElementSurface()` and calls
`Attach`/`SetSource`/`Detach` (and playback/events) for A-M1 verification; it compiles slice
sources into its own assembly today, so internal members remain visible there, but it must be
rechecked/updated if it switches to reference assemblies. No other direct callers of the
lifecycle members were found in the slice tests.

### 2.2 Accessibility contract is coherent

`OpenHarmonyAccessibilityNode` (30 members), `OpenHarmonyAccessibilityAction` (13 enum values)
and `OpenHarmonyAccessibility` (0 members) form a read-only (get/init, no public setters)
accessibility contract. Keep public for assistive tooling/diagnostics, but add XML docs for the
enums and node properties.

### 2.3 Handler set follows the MAUI pattern

The baselines contain 43 handler types: 42 concrete `OpenHarmony*Handler` classes (14 in Core,
28 in Controls) plus `OpenHarmonyViewHandler<TVirtualView>`. The concrete handlers expose one
public constructor each (Application/Layout/Media/WebView/Window have additional mapper
members). This matches the MAUI platform-handler pattern and `UseOpenHarmony` registration.
Keep public; internalizing them as a group remains a valid alternative for the API board, but
it would also internalize `OpenHarmonyView` and the mapper extension points. The earlier
"29 handler classes" label was Controls' 28 concrete handlers plus
`OpenHarmonyViewHandler<TVirtualView>`, not the total across both baselines.

### 2.4 No mutable public setters

The Controls baseline has get/init accessors only; no `set ->` entries. Good for API review and
thread-safety.

### 2.5 XML documentation gaps (resolved 2026-12-22)

These public handler files previously had no `///` XML docs: `OpenHarmonyBoxViewHandler.cs`,
`OpenHarmonyContentViewHandler.cs`, `OpenHarmonyFrameHandler.cs`, `OpenHarmonyPageHandler.cs`,
`OpenHarmonyRefreshViewHandler.cs`, `OpenHarmonySearchBarHandler.cs`,
`OpenHarmonyLayoutHandler.cs`. Type and constructor summaries were added on 2026-12-22, and the
public accessibility node/enum now carry XML docs. The media/accessibility/host files already
documented their contracts.

### 2.6 Proposal count drift (resolved 2026-12-22)

`OpenHarmonyCollectionViewExtensions` is listed with 0 members but has four public extension
methods (`SetGroupCollapsed`, `IsGroupCollapsed`, `ToggleGroupCollapsed`,
`SetGroupHeaderTogglesCollapse`). The proposal now lists 4; the extension methods are
app-facing and should stay public.

### 2.7 Enums are API too (docs added 2026-12-22)

`OpenHarmonyAccessibilityAction` (13 values), `OpenHarmonyOpenWindowResult` (4 values) and
`OpenHarmonyMediaAspect` (2 values) are public enums; their values are part of the contract.
`OpenHarmonyOpenWindowResult`/`OpenHarmonyMediaAspect` already had value docs and
`OpenHarmonyAccessibilityAction` members received XML docs on 2026-12-22; stability review with
the API board remains part of the decision packet.

## 3. Recommended disposition

| Group | Types | Recommendation |
|---|---|---|
| Entry point | `MauiOpenHarmonyExtensions` | public (counted separately from the 41) |
| Host/window/layout | `OpenHarmonyMauiAppHost`, `OpenHarmonyWindowHandler`, `OpenHarmonyLayoutHandler`, `OpenHarmonyPlatformApplication` | public |
| Handlers (43 handler types: 42 concrete + `OpenHarmonyViewHandler<TVirtualView>`) | `OpenHarmony*Handler` | public (MAUI pattern) |
| Accessibility | `OpenHarmonyAccessibility`, `OpenHarmonyAccessibilityAction`, `OpenHarmonyAccessibilityNode` | public + docs |
| Media | `OpenHarmonyMediaElementHandler`, event/result types, `IOpenHarmonyMediaElementView` | public |
| Media surface | `OpenHarmonyMediaElementSurface` | keep app-facing playback/events public; internalize handler-only lifecycle members (`Attach`/`Detach`/`AttachOverlay`/`DetachOverlay`/`Arrange`/`SetAspect`/`SetSource`/`OnOverlaySlotPreempted`/`IsOverlaySlotEngaged`; constructor pending board confirm) |
| CollectionView helpers | `OpenHarmonyCollectionViewExtensions` | public |
| Result/enums | `OpenHarmonyOpenWindowResult`, `OpenHarmonyMediaAspect` | public + docs |

## 4. Requested decisions

1. Approve the handler set as public (42 concrete handlers + `OpenHarmonyViewHandler<TVirtualView>`
   + `OpenHarmonyView`, current proposal) or internalize the handler + view base as one group.
2. Approve the media-surface reduction: internalize `Attach`/`Detach`/`AttachOverlay`/
   `DetachOverlay`/`Arrange`/`SetAspect`/`SetSource`/`OnOverlaySlotPreempted`/`IsOverlaySlotEngaged`
   (and confirm whether the `windowIdResolver` constructor stays public) while keeping
   playback/events public.
3. Confirm that the feature APIs (Core: Map/Push/Account/LiveView/TTS/SecureStorage/SubWindow)
   stay public; that is the separate 48-type review.
4. Require XML docs for the public types/enums before the upstream PR (handler/enum/node docs
   added 2026-12-22; keep current as API changes land).

## 5. Reproduction

```sh
# type counts (strip accessor lines; count type declarations)
python3 - <<'PY'
import re
for name,path in {
  'Core': 'src/Core/src/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt',
  'Controls': 'src/Controls/src/Core/PublicAPI/net-openharmony/PublicAPI.Unshipped.txt',
}.items():
    types=set()
    for l in open(path, encoding='utf-8'):
        l=re.sub(r'^(static|virtual|abstract|override|sealed|readonly|const|extern|unsafe|partial)\s+','',l.strip())
        m=re.match(r'^Microsoft\.Maui\.Platform\.([A-Za-z0-9_]+)',l)
        if m: types.add(m.group(1))
    print(name, len(types))
PY
```

The analyzer gate remains `eng/openharmony/verify-slice.sh --tfm` (PublicApiAnalyzers Validate).
