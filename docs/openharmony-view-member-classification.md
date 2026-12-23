# OpenHarmonyView public member classification (D4 proposal)

**Date:** 2026-12-23
**Branch:** `proposal/openharmony-api-board-disposition` (based on `feature/openharmony` `8672b74600`)
**Status:** proposal-only inventory for the MAUI API board; no `OpenHarmonyView` visibility changes
were applied.

This appendix supports D4 in [`openharmony-api-decision-packet.md`](openharmony-api-decision-packet.md)
and the reference implementation note
[`openharmony-api-board-proposal-implementation.md`](openharmony-api-board-proposal-implementation.md).
It classifies the existing public members of `Microsoft.Maui.Platform.OpenHarmonyView` so a future
trim can be decided from usage evidence rather than by deleting members blindly.

## Summary

`OpenHarmonyView` is public in the Core baseline with 339 entry lines: one type declaration plus
**338 member entry lines** covering **200 distinct member names**. The decision packet's count of
322 property/method entries is the 289 non-static property accessor lines plus 33 non-virtual
method/constructor entries; the remaining 16 entry lines are 11 constants, 4 static entries
(`AnimationAngle` get/set, `CalendarHeight` get, `ImageDrawn` field), and the virtual `Draw`
method.

| Category | Meaning | Distinct members | Baseline entry lines |
| --- | --- | ---: | ---: |
| **A — app / custom-handler extension contract** | Members needed to host/derive a custom platform view: constructor, virtual-view/child/layout bridge, and the virtual `Draw` override hook. Keep public while `OpenHarmonyView` and handlers remain public (D1/D4). | 6 | 7 |
| **C — compositor / input / render internals** | Draw, hit-test, geometry, gesture, animation and static-hook members consumed by the slice compositor/input pipeline; primary candidates for a pre-stable trim (internalize without changing app-facing behavior). | 47 | 48 |
| **H — handler-facing mapped state and callbacks** | Platform view state, colors, control flags and callbacks mapped from MAUI virtual views by the slice handlers; keep while the public handler extension surface is retained, or evaluate per control if the board narrows custom-handler customization. | 147 | 283 |
| **Total** | | **200** | **338** |

## Category A — app / custom-handler extension contract (6 members)

- `Children`, `Draw`, `Frame`, `OpenHarmonyView`, `ViewChildren`, `VirtualView`

## Category C — compositor / input / render internals (47 members)

- `ActivateToolbarItem`, `ActivateToolbarOverflow`, `AnimationAngle`, `CalendarHeaderHeight`,
- `CalendarHeight`, `CalendarHit`, `CalendarRowHeight`, `CalendarWeeks`, `CalendarWidth`, `CursorIndexFromX`,
- `DrawCalendar`, `DrawFlyoutPanel`, `DrawPopup`, `DrawShadow`, `DrawToolbarOverflow`, `FlyoutItemAt`,
- `HamburgerSize`, `HitTest`, `ImageDrawn`, `InBackButton`, `InBackRegion`, `InClearButton`, `InFlyoutPanel`,
- `InHamburger`, `InToolbarMore`, `NavBackWidth`, `NeedsAnimation`, `OnTouch`, `PopupIndexAt`,
- `PopupRowHeight`, `RefreshDrag`, `SetSwipeOpen`, `SetToolbarOverflow`, `SliderValueFromX`, `SwipeDrag`,
- `SwipeItemAt`, `SwipeItemRect`, `TabBarHeight`, `TabIndexAt`, `TitleBarHeight`, `ToolbarItemAt`,
- `ToolbarItemRect`, `ToolbarMoreRect`, `ToolbarMoreWidth`, `ToolbarOverflowIndexAt`, `ToolbarOverflowRect`,
- `ToolbarOverflowRowHeight`

## Category H — handler-facing mapped state and callbacks (147 members)

- `BackTapped`, `Background`, `BorderStroke`, `BorderStrokeThickness`, `CalendarMaximum`, `CalendarMinimum`,
- `CalendarMonth`, `CalendarNextMonth`, `CalendarPreviousMonth`, `CalendarSelectDay`, `CalendarSelectedDay`,
- `CalendarYear`, `CanGoBack`, `CheckBoxColor`, `ChromeRefresh`, `ClearButtonVisibility`,
- `ClearButtonVisible`, `ClearText`, `CornerRadius`, `CursorPosition`, `Dimmed`, `DotsColor`, `DotsSize`,
- `FlyoutDismiss`, `FlyoutItems`, `FlyoutOpen`, `FlyoutPresented`, `FlyoutRequested`, `FlyoutSelect`,
- `FlyoutWidth`, `FontSize`, `GraphicsCancelInteraction`, `GraphicsDragInteraction`, `GraphicsEndInteraction`,
- `GraphicsHoverEnd`, `GraphicsHoverMove`, `GraphicsHoverStart`, `GraphicsStartInteraction`,
- `HasToolbarOverflow`, `HorizontalTextAlignment`, `ImageAspect`, `ImageBytes`, `IndicatorColor`,
- `IndicatorCount`, `IndicatorPosition`, `IsActivityIndicator`, `IsBorder`, `IsCalendar`, `IsCheckBox`,
- `IsChecked`, `IsFlyoutPage`, `IsFocused`, `IsGraphicsView`, `IsIndicatorView`, `IsNavigationPage`, `IsOn`,
- `IsPassword`, `IsPicker`, `IsProgressBar`, `IsRadioButton`, `IsReadOnly`, `IsRefreshView`, `IsRefreshing`,
- `IsRunning`, `IsScrollView`, `IsShape`, `IsSlider`, `IsStepper`, `IsSwipeOpen`, `IsSwipeView`, `IsSwitch`,
- `IsTabbedPage`, `IsTextEntry`, `IsWebView`, `Keyboard`, `MaxLength`, `NavBarColor`, `NavBarHeight`,
- `NavBarTextColor`, `NavTitle`, `OpenFlyout`, `Placeholder`, `PlaceholderColor`, `PopupClosed`, `PopupItems`,
- `PopupSelect`, `PopupSelectedIndex`, `PopupTitle`, `PopupVisible`, `Pressed`, `Progress`, `ProgressColor`,
- `RadioChecked`, `RadioColor`, `RefreshChanged`, `RefreshColor`, `ReturnType`, `ScrollContentHeight`,
- `ScrollContentWidth`, `ScrollOffsetChanged`, `ScrollOffsetX`, `ScrollOffsetY`, `SelectedDotsColor`,
- `SelectedTab`, `SelectionLength`, `Shape`, `ShapeFill`, `ShapeStroke`, `ShapeStrokeThickness`, `ShowsBack`,
- `ShowsHamburger`, `ShowsTitleBar`, `ShowsToolbar`, `SliderDrag`, `SliderFraction`, `SliderMaximum`,
- `SliderMaximumTrackColor`, `SliderMinimum`, `SliderMinimumTrackColor`, `SliderThumbColor`, `SliderValue`,
- `StepperInterval`, `StepperMaximum`, `StepperMinimum`, `StepperStep`, `StepperValue`, `StrokeColor`,
- `StrokeThickness`, `Swipe`, `SwipeItemWidth`, `SwipeItems`, `SwipeOpenChanged`, `SwipeOpenToRight`,
- `SwitchThumbColor`, `SwitchTrackColor`, `TabIcons`, `TabSelected`, `TabTitles`, `TabTitlesVisible`, `Tap`,
- `Text`, `TextAnchor`, `TextColor`, `TitleText`, `ToolbarBarHeight`, `ToolbarItemWidth`,
- `ToolbarOverflowOpen`

## Pre-stable trim plan (proposal)

1. **Keep the baseline for the initial platform PR.** D4 recommends accepting the current
   unshipped surface and not deleting API without usage evidence. No `OpenHarmonyView` member is
   changed on the proposal branch; all entries remain in `PublicAPI.Unshipped.txt`.
2. **Build a usage matrix before any trim.** Collect references across the slice handlers,
   compositor/input pipeline, Core/Controls tests, `ohos-workload` harnesses/apps/templates, and
   docs. A member is a trim candidate only when it has no external app/extension consumer.
3. **Trim category C first.** The 47 compositor/input/render members (48 baseline lines) are slice-internal plumbing by role; internalizing them is the lowest-risk reduction and can be validated with no behavior change. Category H members are evaluated per control with handler/custom-handler evidence; category A members stay public as long as D1 keeps `OpenHarmonyView`/handlers public.
4. **Land any trim before the first stable API ship.** Public removal after `mark-shipped` /
   first stable API ship would be a breaking change; until then everything is unshipped. If the
   board wants a post-preview reduction, it must follow an explicit preview/breaking-change
   policy rather than an ordinary servicing follow-up.
5. **Per-trim gates.** Each trim is a separate no-behavior-change change: update the Core
   baseline, run `eng/openharmony/verify-slice.sh --tfm` (includes `PublicApiAnalyzers`
   Validate), and run interaction / pixel / selftest before asking the board to accept it.
