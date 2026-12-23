# OpenHarmony MAUI documented UI limits — triage (2026-12-22)

**Purpose:** turn the "Limits (recorded)" entries in `docs/openharmony-slice-notes.md` and
related docs into an actionable, upstream-quality triage: fix in fork, needs upstream MAUI API,
or accepted platform degradation. No behavior changes in this pass.
**Scope:** MAUI slice / workload platform layer. Runtime/platform limitations (W^X, ptrace,
MediaKit/DRM, a11y services, freeform) are tracked in runtime plan docs.

## Priority definitions

- **P1:** user-visible correctness/compatibility gap with a clear fix in fork.
- **P2:** meaningful UX/API gap requiring fork work or an upstream MAUI API change.
- **P3:** accepted degradation/design limit; revisit only on product demand or upstream change.

## Triaged limits

| ID | Documented limit (source) | Category | Impact / notes | Next action | Priority |
| --- | --- | --- | --- | --- | --- |
| L1 | Diagnostics overlay element selector tap-to-select never fires because `Tapped` raiser is internal to `Microsoft.Maui` (`openharmony-slice-notes.md`) | upstream-MAUI dependency | Only affects diagnostics overlay element picker; touch pass-through itself honors `DisableUITouchEventPassthrough` | File upstream MAUI issue/proposal to raise `Tapped` through an accessible hook or use own overlay; no fork workaround needed | P2 |
| L2 | Keyboard accelerators lack a public per-element surface: needs `VisualElement.KeyboardAccelerators` + ViewMapper + consumable key callback (`openharmony-slice-notes.md`) | upstream-MAUI dependency | Current internal registry works for `MenuFlyoutItem`/registered elements but cannot stop key propagation | Upstream MAUI API proposal (property + mapper + bool key contract); keep internal registry documented meanwhile | P2 |
| L3 | `OpenHarmonyImageHandler` `AspectFit` centers a square only; no intrinsic-size tracking (`openharmony-slice-notes.md`) | fork-fix | Image layout centering wrong for non-square content; `PlatformImage` P1 added EXIF/resize/native paths but handler still needs natural-size tracking | **Fixed in fork** (`OpenHarmonyView` header dimension parsing + intrinsic AspectFit scaling + desired-size constraints; unit tests cover PNG/JPEG/GIF/BMP/WebP and aspect math); remaining: device/`maui-platform-verify` visual check | P2 |
| L4 | Animated image formats are not sampled; still frame drawn (`openharmony-slice-notes.md`) | accepted/fork-fix | Static image rendering works; animated GIF/WebP behavior is still-frame fallback | Decide support priority; if needed add timer/animation decoder path + interaction/pixel test; otherwise keep documented accepted limit | P2/P3 |
| L5 | Canvas text bridge performs no bidi reordering; RTL text keeps logical glyph order and only block start edge moves (`openharmony-slice-notes.md`) | fork-fix (large) | Correctness gap for Arabic/Hebrew complex scripts; layout mirroring itself works | Evaluate bidi algorithm integration in text bridge (ICU/Unicode BiDi) and add RTL string rendering test; until then keep documented | P2 |
| L6 | Horizontal scroll offsets stay physical; slice scroll physics are vertical-only (`openharmony-slice-notes.md`) | fork-fix | Affects horizontal scroll/CollectionView RTL fidelity | Extend scroll physics/offset mapping to horizontal and RTL; add interaction test | P2 |
| L7 | SwipeView reveal geometry stays in gesture space; drag direction picks side (`openharmony-slice-notes.md`) | fork-fix/accepted | RTL reveal side/velocity can feel physical | Align transform with FlowMap direction; add RTL swipe test or document accepted | P2/P3 |
| L8 | Alert overlay keeps fixed accept/cancel layout (`openharmony-slice-notes.md`) | accepted/fork-fix | RTL alert button ordering not mirrored | Low priority; apply FlowMap-aware order if alert API exposes direction | P3 |
| L9 | System font scale is process-wide; paddings/row heights/physical geometry don't scale; diagnostics overlay fixed 18 px (`openharmony-slice-notes.md`) | accepted/design | Matches platform font-size setting; text-only scaling is documented behavior | Keep documented; revisit if platform exposes non-process scale or layout request | P3 |
| L10 | `CarouselView` group templates are platform extensions; headers not collapsible; no page animation (`ScrollTo` jumps) (`openharmony-slice-notes.md`) | upstream-MAUI dependency | Stock MAUI `CarouselView` has no grouping properties; header/footer extension works; animation absent | Upstream MAUI proposal for `CarouselView` grouping/animation or keep platform extension; add page animation only if product demands | P2/P3 |
| L11 | Media transport: one AVPlayer per process; MediaKit bridge `OpenHarmonyMediaPlayer` has no volume/speed/loop ops; overlay `OpenHarmonyMediaElementSurface` maps `Volume`/`Muted` via `SetVolumeAsync`/`SetMutedAsync` and page `setVolume`/`setMuted`; `media.html` accepts initial `loop` but surface has no loop/speed setters (`openharmony-slice-notes.md`) | fork-fix | Multi-player apps unsupported; speed/loop not exposed; volume/mute mapping verified in slice/handler/page pins | Reconciled in notes; add speed/loop and player-id only if toolkit/handler needs them | P2/P3 |
| L12 | Device image lacks MediaKit/DRM/EME/MPEG-4P2; playback blocked at platform boundary, shell self-test still healthy (`openharmony-slice-notes.md`) | accepted platform degradation | ArkWeb/HLS fallback documented; not fixable in MAUI slice | Keep in support matrix; re-test when device/Media Kit available | P3 |
| L13 | Map launcher: `MapLaunchOptions.NavigationMode` ignored (no generic `geo:` carrier); `TryOpenAsync` reports Want dispatch only (`openharmony-slice-notes.md`) | accepted platform limitation | Vendor URIs not generic; same synchronous-query gap as launcher | Keep documented; status-channel note when non-None mode requested was implemented; revisit if platform adds query API | P3 |
| L14 | TableView uneven rows: live `Cell.Height` applies next arrange; `Cell.ForceUpdateSize` not wired; tail scroll extent is estimated (`openharmony-slice-notes.md`) | upstream-MAUI dependency/design | `ForceUpdateSize` gated on `Parent as TableView` upstream, not sectioned cell in this MAUI version; estimate mode is standard virtualization behavior | Keep documented; if upstream exposes sectioned parent hook, wire `ForceUpdateSize`; add test if changed | P3 |
| L15 | Shell flyout: row icons not drawn; `Cell` DataTemplate falls back to text row; panel opens with no animation; `FlyoutHeaderBehavior` unmapped (`openharmony-slice-notes.md`) | fork-fix / accepted | Flyout rows/templates/content/touches work; icons/cell/default animation/header behavior gaps | Prioritize row icons + `FlyoutHeaderBehavior` if product asks; Cell-template fallback and no animation keep documented unless needed | P2/P3 |
| L16 | Platform services: no system read-screen/accessibility action e2e; touch clipboard read needs system_basic ACL (keyboard Ctrl+V works); freeform window semantics limited (`runtime-ohos` reassessment) | accepted platform/device limitation | Not MAUI-fixable without system service/ACL/device image | Keep in platform support matrix; test on stock device/ACL profile when available | P3 |
| L17 | OpenHarmony split-boundary seams (window registry, SliceJsonContext per-wire context, formatted-text measure delegate, accessibility/theme helper coupling) (`openharmony-split-boundary.md`) | fork-fix (architecture, optional) | Not a user-facing limit; keeps 10 slice files in Controls; already documented seam candidates | Defer until after API board/in-tree platform PR; do one seam per small PR with `verify-slice.sh --tfm` + interaction harness | P3 |

## Notes / reconciliation

- The 2026-12-21/22 PlatformImage P1 work supersedes the older statement that `PlatformImage`
  was header-only; the remaining image limits above are handler/decoder behavior limits, not
  missing `PlatformImage` codecs/EXIF/format support.
- `OpenHarmonyMediaElementSurface` now exposes `SetVolumeAsync`/`SetMutedAsync`; verify whether
  the older "no volume mapping" sentence in `openharmony-slice-notes.md` is stale and update
  that note after checking host op coverage.
- Split-boundary seams are tracked in `docs/openharmony-split-boundary.md`; no split file moves
  are made in this triage.
- Validation gates for any fix in this area:
  `ohos-workload/test/maui-platform-verify` (826/829 floor 809) and
  `eng/openharmony/verify-slice.sh --tfm`; pixel/interaction tests where applicable.
