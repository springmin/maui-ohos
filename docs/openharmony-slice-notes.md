# OpenHarmony platform slice: implementation notes

Long-form rationale for the OpenHarmony platform slice sources
(`src/Core/src/Platform/OpenHarmony/**`). Each source file keeps a short header and points
here; the moved notes are grouped by surface below and are otherwise unchanged.

## Platform application object (`OpenHarmonyMauiApplication`)

Platform application object for the OpenHarmony slice (MAUI's IPlatformApplication).

Named like Tizen's MauiApplication: the existing OpenHarmonyPlatformApplication type in
OpenHarmonyApplicationHandler.cs is the IApplication handler's platform element (a different
role), so this entry point must not reuse that name.

MAUI's platform entry point publishes the application's root service provider and the current
IApplication through the static IPlatformApplication.Current, so class libraries can reach
platform services without a platform reference (Tizen sets it from MauiApplication's
constructor, Windows/iOS from their platform application classes). The slice's host
(OpenHarmonyMauiAppHost) owns window creation and never had that companion object; this type is
it, wired without touching the host:

  * UseOpenHarmony registers OpenHarmonyMauiApplication plus an IMauiInitializeService shim.
    MauiAppBuilder.Build() runs every IMauiInitializeService (the documented contract, verified
    against Microsoft.Maui.Core 11.0.0-rc.2.26505.5), so the singleton is created and
    IPlatformApplication.Current is set before an app calls OpenHarmonyMauiAppHost.Run.
  * Services is the provider MauiAppBuilder.Build() handed the initializer. In rc.1 Build runs
    initializers inside a service scope (verified: ServiceProviderEngineScope), so this is that
    scope, not MauiApp.Services' root ServiceProvider; every singleton is shared with the root
    (IApplication, the app host and this object are the same instances through both, verified
    off-device), which is what "services resolve from the MauiApp builder" requires.
  * Application resolves the IApplication singleton that UseMauiApp<TApp> registered and that
    OpenHarmonyMauiAppHost.Run consumes. It is resolved lazily: during Build the app object may
    not exist yet, and MAUI's own platforms also leave the application unset until startup.

Zero-reference interfaces, status documented once (no silent gaps):

  * ITitleBar / Microsoft.Maui.Controls.Window.TitleBar (rc.1: ITitleBar is IContentView +
    IPadding + ICrossPlatformLayout with Title/Subtitle/PassthroughElements; Window.TitleBar is
    a bindable property). Wired: OpenHarmonyWindowHandler maps TitleBar onto the compositor-owned
    OpenHarmonyTitleBarRow. The row takes the top of the surface (the TitleBar's HeightRequest,
    else the 56px chrome height), measures/arranges and draws the TitleBar's template subtree
    inside it (Title/Subtitle/Leading/Content/Trailing all draw through the normal walk), and
    arranges the window content below; touches route into the template's views, and
    TitleBar.IsVisible = false gives the surface back to the content. The window's back
    affordance occupies the leading slot: while the window's page tree can consume a back press
    (modal stack, NavigationPage stack, presented flyout, Shell stack - the slice's mirror of
    Controls' internal Window.CanConsumeBackNavigation), the row draws the shell chrome's
    chevron there and a tap invokes IWindow.BackButtonClicked (a custom OnBackButtonPressed
    override still wins). The row also carries the window's system decorations when the shell
    runs with app-managed decorations (N6): the trailing caption buttons (close, maximize/
    restore toggle, minimize; mirrored to the leading edge in RTL) dispatch through the
    `ohos_host_window_decor` bridge and a press on the title band that no template child
    consumed starts the shell's `startMoving`; the shell hands the decor over only for a
    SessionManager-capable non-fullscreen window (it registers the decor sink and hides its own
    title bar on the app's request), so a fullscreen phone window keeps its system decorations
    and the row draws no caption buttons.

  * IKeyboardAccelerator (the per-element collection). rc.1 exposes the interface
    (Modifiers/Key) and the Microsoft.Maui.Controls.KeyboardAccelerator object, but the only
    collection is MenuFlyoutItem.KeyboardAccelerators - there is no VisualElement-level
    collection or mapper. The slice's OpenHarmonyKeyboardAcceleratorManager keeps its internal
    registry fed by the hardware-key listener (PE2's OpenHarmonyKeyListener). A real
    per-element surface needs MAUI to add VisualElement.KeyboardAccelerators (or an attached
    property) plus a ViewMapper entry so the platform can observe the collection, and a
    consuming key contract (bool OnKeyDown) so a match can stop the key from propagating; the
    host callback is void, so the slice only records and invokes.

  * IAdorner (rc.1: IAdorner is IWindowOverlayElement + Density + VisualView; Controls'
    VisualDiagnosticsOverlay.AddAdorner builds one to frame a view). Wired: the window handler
    initializes Window.VisualDiagnosticsOverlay when it attaches to a window
    (OpenHarmonyWindowHandler.MapContent, the Tizen hook), the overlay host draws it next to
    IWindow.Overlays, and a frame-tick signature check requests a redraw when an adorner was
    added or removed (Controls' Invalidate is a no-op on the platform-less build, so the host
    cannot be asked directly; one frame of latency). The diagnostics overlay now honors the
    IWindowOverlay passthrough contract (N5): while an active overlay sets
    DisableUITouchEventPassthrough - which Controls' overlay does when EnableElementSelector turns
    its element picker on - the app host consumes the touch stream (press/release pair plus the
    moves between them) before the page tree routes, so picking an element cannot also activate a
    control underneath; clearing the flag restores pass-through. Remaining gap: the element
    selector's tap-to-select still never fires for the package overlay because its Tapped raiser
    is internal to Microsoft.Maui, and only the slice's OpenHarmonyWindowOverlay can raise Tapped.

## Bluetooth GATT (`OpenHarmonyBluetoothGatt`)

Bluetooth GATT client for OpenHarmony - a platform extension, NOT a MAUI core interface.

MAUI has no BLE/GATT API (there is no IBle/IBluetooth interface to implement), so this type
is an OpenHarmony-specific extra compiled into the platform slice. Apps that want BLE link it
explicitly; nothing in MAUI references it.

It rides the established host/ArkTS request-response bridge (the same shape as
OpenHarmonyBluetooth/OpenHarmonyPrinting):

  managed call -> P/Invoke ohos_host_bluetooth_gatt_request(requestId, op, payload) ->
    ArkTS shell sink (host.registerBluetoothGattSink) requests ohos.permission.ACCESS_BLUETOOTH
    when needed, lazily imports @kit.ConnectivityKit and runs the kotlin-free GATT calls on
    ble.createGattClientDevice(address) (connect/disconnect, getServices, read/write
    characteristic and descriptor, setCharacteristicChangeNotification, setBLEMtuSize) ->
    host.notifyBluetoothGattResult(requestId, code, payload) ->
    managed OnResultNative completes the awaiting Task.

Unsolicited device events (characteristic value changed, connection state changed, MTU
changed) are pushed by the same shell sink through host.notifyBluetoothGattEvent(payload) and
arrive on the events below: ValueChanged, ConnectionStateChanged, MtuChanged. The push is a
separate export (ohos_host_bluetooth_gatt_register_event), so an older host library that only
serves the request/response half still works - the events then never fire.

Result codes: 0 = the request completed (an empty success payload is a valid answer),
-1 = the platform path is unavailable (no host library, no shell sink, the Connectivity Kit is
missing or the ACCESS_BLUETOOTH permission was denied), -2 = a transient kit failure (the
adapter is off, the device is not connected, the SDK rejected the argument). -1 flips
IsSupported false and keeps it there; -2 only fails that one call. A failed request may carry
a diagnostic message that is logged, never thrown.

Permissions: ohos.permission.ACCESS_BLUETOOTH (user_grant; requested at call time by the
shell). Without the manifest declaration the shell answers -1 instead of guessing.

Wire format. Requests carry tab-separated fields (the managed side rejects any field that
contains a tab/LF/CR, so no escaping is needed in that direction). op and fields:
  0 connect                address
  1 disconnect             address
  2 services               address
  3 read characteristic    address, serviceUuid, characteristicUuid
  4 write characteristic   address, serviceUuid, characteristicUuid, writeType (1 with
                           response / 2 without), valueBase64
  5 notifications          address, serviceUuid, characteristicUuid, enable (0/1)
  6 read descriptor        address, serviceUuid, characteristicUuid, descriptorUuid
  7 write descriptor       address, serviceUuid, characteristicUuid, descriptorUuid, valueBase64
  8 request MTU            address, mtu
  9 release                address
Success payloads: op 2 answers one "serviceUuid\tsPrimary\tcharacteristicUuid\tproperties"
record per characteristic (4 escaped fields per line, the same OpenHarmonyKitRecords shape
the other extras use; a service without characteristics carries empty uuid/properties), op
3/6 answer the raw value as base64, op 8 the negotiated MTU in decimal (empty when the
platform did not report one), and the remaining ops answer empty.

Event payloads (host.notifyBluetoothGattEvent), tab-separated:
  value  address, serviceUuid, characteristicUuid, valueBase64
  state  address, state (ProfileConnectionState), reason (decimal, empty when absent)
  mtu    address, mtu (decimal)
Malformed event payloads are ignored; a value event whose base64 does not decode is ignored.

## Keyboard accelerators (`OpenHarmonyKeyboardAcceleratorManager`)

Keyboard accelerators for the OpenHarmony slice's hardware-key surface.

MAUI rc.1 surface (verified against Microsoft.Maui.Controls 11.0.0-rc.2.26505.5):
  * Microsoft.Maui.Controls.KeyboardAccelerator (BindableObject: Key string, Modifiers
    KeyboardAcceleratorModifiers; IKeyboardAccelerator) and the public flag enum
    Microsoft.Maui.KeyboardAcceleratorModifiers (None/Shift/Ctrl/Alt/Cmd/Windows);
  * the only collection on the public surface is MenuFlyoutItem.KeyboardAccelerators
    (IList<KeyboardAccelerator>) - there is no VisualElement/Element.KeyboardAccelerators in
    rc.1. On this slice MenuFlyoutItem has no platform view/handler at all, so there is no
    public per-element accelerator surface to consume automatically.
The manager therefore keeps the documented internal registry:
  * Register(element, accelerator|key, modifiers, invoked?) records an accelerator for a
    BindableObject (a Button/ImageButton/MenuFlyoutItem or any element with a Command) plus an
    optional callback; RegisterElementAccelerators reads the one rc.1 collection
    (MenuFlyoutItem.KeyboardAccelerators) when a caller hands the item in.
  * matching runs from PE2's OpenHarmonyKeyListener.KeyEvent surface (the raw ArkUI
    (keyCode, KeyType) callback), so the host needs no change: the manager subscribes on the
    first registration and unsubscribes with the last one (inert when unused).
  * on a match the element is invoked with the same semantics as a click: IButton.Clicked()
    (runs Command and raises Clicked), MenuFlyoutItem's IMenuItemController.Activate()
    (reflection: the rc.1 interface is internal), a registered callback, or a generic public
    Command property, in that order.

Host key codes: ArkUI forwards the numeric @ohos.multimodalInput.keyCode value and KeyType
(0 down / 1 up). The modifier letters are NOT part of the callback signature
(void (*)(int keyCode, int eventType) in the native host), so Ctrl/Shift/Alt/Meta are tracked
from the modifier keys' own down/up events (2045-2048 alt/shift, 2072-2073 ctrl,
2076-2077 meta). Matching requires the tracked modifier bits to match exactly
((event & Ctrl|Shift|Alt|Cmd|Windows) == (accelerator.Modifiers & ...)); the host Meta key
maps to Cmd|Windows so either flag matches, and Cmd never matches anything else.

Modifier semantics mapping (documented):
  ArkUI CTRL_LEFT/RIGHT (2072/2073) -> KeyboardAcceleratorModifiers.Ctrl
  ArkUI ALT_LEFT/RIGHT  (2045/2046) -> KeyboardAcceleratorModifiers.Alt
  ArkUI SHIFT_LEFT/RIGHT(2047/2048) -> KeyboardAcceleratorModifiers.Shift
  ArkUI META_LEFT/RIGHT (2076/2077) -> KeyboardAcceleratorModifiers.Cmd | Windows

Key names (documented subset; the listener comment is the source of the numeric values):
letters A-Z 2017-2042, digits 0-9 2000-2009 (also D0..D9/Number0..9), F1-F12 2090-2101,
arrows 2012-2015 (Up/ArrowUp, ...), Enter/Return 2054, Escape/Esc 2070, Tab 2049,
Space/Spacebar 2050, Backspace/Back 2055, Delete/Del/ForwardDelete 2071, Home 2081, End 2082,
PageUp 2068, PageDown 2069, Insert 2083, CapsLock 2074, NumLock 2102, Menu 2067,
OemComma/Comma 2043, OemPeriod/Period 2044, OemPlus/Equals/Plus 2058, OemMinus/Minus 2057,
OemQuestion/Slash 2064, Numpad0-9 2103-2112, NumpadEnter 2119. A Key that is all digits
matches the raw ArkUI code (an escape hatch for keys outside the subset). Names are matched
case-insensitively.

What a public rc.1 surface would need (documented once):
  1. VisualElement.KeyboardAccelerators (IList<KeyboardAccelerator>) or an attached property,
     with a property-changed push into the handler mapper (like ToolTipProperties.Text does);
  2. a ViewMapper entry (e.g. MapKeyboardAccelerators) so the platform can observe the
     collection per element without a slice-side registry;
  3. consumed-by-handler semantics on the key contract (an IKeyListener whose OnKeyDown
     returns bool / a VisualElement.KeyDown routed event) so a matched accelerator can stop
     ArkUI from also processing the key; the current host callback is void, so consumption
     cannot be reported back and the slice only records/invokes.

## Image decoding and drawing (`OpenHarmonyImageHandler`, `OpenHarmonyView`)

The slice has no native image widget: every image-like control maps onto
`OpenHarmonyView.ImageBytes` (encoded File/Stream/Uri bytes; a `FontImageSource` instead goes
through the compositor's text path, documented in the handler). The view draws the bytes
through the host canvas, and since P2b-IMG the decode is sized to the destination instead of
decoding the source at full resolution:

* **Generation.** Replacing `ImageBytes` (new source, reload, edited file) starts a new
  generation and resets the progressive state; the host cache is content-keyed, so a
  generation bump re-decodes once and repeated frames hit the cache.
* **Progressive pass.** A destination whose long edge is at least `ImagePreviewMinEdgePx`
  (128) first decodes a coarse preview at `destination / ImagePreviewDivisor` (8) through
  `OpenHarmonyCanvas.DrawImageBytesSized`, then calls `OpenHarmonyBridge.RequestRedraw`; the
  next frame decodes at the display size and replaces the preview. A smaller destination
  decodes once at its own size (no preview frame).
* **Failure.** A decode failure (preview or single pass) draws a neutral placeholder and is
  not retried for that generation (no per-frame decode loop); a failed display-size decode
  after a successful preview keeps the preview visible. Drawing never throws.
* **Older host.** `DrawImageBytesSized` returns null when the host library has no
  `ohos_host_draw_image_bytes_sized` (or no native host in tests); the view then uses the
  pre-P2b full-resolution `DrawImageBytes`, so behavior degrades to before the feature.
* **Test seams.** `ImageDrawRequested` / `ImagePlaceholderDrawn` receive the requesting view
  (other images in the tree keep drawing while one view's contract is pinned) and
  `ImageDrawOverride` replaces the host blit. The interaction suite pins preview -> final,
  the small single-pass path, the placeholder-once rule and the host contract.

Host side (`ohos_host_draw_image_bytes_sized`, `openharmony_host.c`): the decoder is asked
for the requested size through `OH_DecodingOptions_SetDesiredSize` (API 12+, resolved softly
so an image library without it keeps the full-resolution decode), each edge is clamped to
`OHOS_IMAGE_DECODE_MAX_EDGE` (4096), and the pixelmap cache key carries content hash, length
and the requested decode size, so a window resize misses once and the previous entry ages
out of the same LRU/byte budget. A local bench of a 3.27 MB JPEG (3400x2550, target
1032x200) measured 86.3 ms full decode vs 63.4 ms downsample and a retained bitmap of
34.7 MB vs 0.8 MB; the 4.77 MB 4000x3000 case was 117.3 ms vs 88.2 ms (48.0 MB vs 3.5 MB
retained). See the packaging doc's P2b-IMG section for the on-device commands.

Limits: `AspectFit` scales with the intrinsic image aspect when the header dimensions are
known (PNG/JPEG/GIF/BMP/WebP; unknown headers keep the historical square centering), the
placeholder is the documented undecodable fallback, and animated formats are not sampled - a
still frame is drawn.

## Flow direction / RTL (`OpenHarmonyFlowDirection`, `OpenHarmonyView.CanvasFrame`)

Upstream MAUI leaves RTL layout mirroring to the platform: dotnet/maui#9558 removed the
cross-platform arrangement mirroring, so Android and iOS flip the platform placement of every
child whose parent layout is right-to-left, resolve Start/End text alignment against the view's
own direction and put trailing affordances at the physical leading edge. The slice reproduces
that contract on the managed canvas:

* **Flow map.** Every compositor walk (drawing, hit-testing, hover/pointer/pinch/drop
  resolution) carries an `OpenHarmonyFlowMap`, the affine map `x' = Scale * x + Offset` from a
  view's logical MAUI x coordinate to canvas space. A view whose effective direction is
  RightToLeft is a mirror boundary: its children's logical offsets are reflected within its
  physical frame (the native platforms' arrange flip). MatchParent inherits the parent's
  resolved direction; a walk root whose logical parents are outside the walk resolves from the
  nearest explicit ancestor and stays left-to-right without one. An LTR tree maps to itself, so
  the existing output is unchanged.
* **`Frame` stays logical.** Arrange-time readers (the page/tab/flyout/shell handlers that
  compute child frames, the list materializer, the item-list viewport math) keep reading the
  MAUI frame, which is what `IView.Frame` carries on the native platforms. Drawing, clipping,
  transforms, hit-testing, the focus ring, the accessibility bounds and the scrollbar geometry
  use `OpenHarmonyView.CanvasFrame`, the walk-mapped rectangle. The walk hands the map and the
  resolved direction to each platform view once per visit (`SetFlowContext`), so no per-frame
  parent walk is needed.
* **Direction-aware surfaces.** Text alignment (Start/End swap; Center/Justify unchanged), the
  entry's trailing clear button, the navigation/shell back slot and chevron, the toolbar items
  (trailing actions), the shell flyout hamburger/panel/menu rows, the flyout page panel, the
  picker dropdown (opens from the field's start edge), the calendar header arrows and the
  day/weekday columns, tabs, sliders, progress fills, switches, steppers and radio buttons all
  resolve their start/end edge from the view's own direction in both drawing and hit-testing. A
  `FlowDirection` change requests a repaint through the shared view-mapper hook
  (`OpenHarmonyLayoutRedraw`).
* **Limits (recorded).** The canvas text bridge does no bidi reordering, so RTL text keeps its
  logical glyph order and only the block's start edge moves. Horizontal scroll offsets stay
  physical (the slice's scroll physics are vertical-only). SwipeView reveal geometry stays in
  gesture space (the drag direction picks the side). The alert overlay keeps its fixed
  accept/cancel layout.

## Tabbed page content in the compositor walk (`OpenHarmonyWindowRenderer.ChildEnumerator`)

A device verification round (report conclusion 2 / finding 5.3-3: a TabbedPage demo drew its
bottom tab bar but a black body) traced the root cause to the compositor's allocation-free
`ChildEnumerator`: it yielded layout children, the content-view's presented content, the
`NavigationPage`'s current page and the flyout detail/panel, but had no case for
`TabbedPage.CurrentPage`, so the selected page's subtree never reached the frame (only the tab
bar did, because the platform view paints it itself). rc.1's `TabbedPage` is not an
`IContentView`, so the presented-content phase cannot cover it.

The enumerator now yields `TabbedPage.CurrentPage` exactly like `NavigationPage.CurrentPage` -
same `!ReferenceEquals(..., _presentedContent)` guard, chained right after the navigation-page
phase and before the flyout phases - so drawing, hit-testing, animation probing and the ordered
(ZIndex) walk all see the selected page.

Pinned by two interaction checks in `ohos-workload/test/maui-platform-verify` (452 -> 454,
floor 432 -> 434): `tabbed draw current` renders a two-page TabbedPage through a
text-recording canvas and requires the selected page's label in the frame with the unselected
page's label absent (the pre-fix slice drew neither, which is also the negative control: the
check fails with the case removed), and `tabbed draw after switch` taps the second tab and
requires the frame to follow `CurrentPage`. The pixel suite is unchanged and green.

The accessibility walk has its own children builder (`OpenHarmonyAccessibility.PushChildren`) with
the same omission, so the shadow tree of a TabbedPage did not include the selected page either.
It now pushes `TabbedPage.CurrentPage` with the same presented-content reference guard, mirroring
the compositor walk: the accessibility tree contains exactly the selected page's subtree and
follows a `CurrentPage` switch.

Pinned by two more interaction checks in `ohos-workload/test/maui-platform-verify` (468 -> 470,
floor 448 -> 450): `tabbed a11y current` publishes the shadow tree for the two-page TabbedPage and
requires the selected page's label node in it with the unselected page's label absent (the
pre-fix slice publishes neither, so the check fails with the branch removed), and `tabbed a11y
after switch` taps the second tab and requires the tree to follow `CurrentPage`.

## System font scale (`OpenHarmonyFontManager.SystemFontScale`)

OpenHarmony reports the user's font size setting as a scale factor; the native platforms apply
it at the text layer (Android sp-sized `TextView`s, iOS `UIFontMetrics`). This slice draws all
text itself, so the scale is applied in managed code at the one boundary every text path shares
(T21):

* **Publishing the value.** `OpenHarmonyFontManager.SetSystemFontScale(float)` stores the
  scale; `SystemFontScale` reads it. A non-finite or non-positive value resets the scale to 1,
  everything else clamps to 0.5..3. MAUI font values stay logical (a `Label.FontSize` of 20 is
  still 20; `GetFont` returns the requested font unchanged), and the pipeline multiplies by the
  scale when it measures or draws - the same split Android makes between sp text and the
  logical value the app set. The host is expected to re-arrange and redraw after publishing a
  changed value (the configuration-change path); the value alone cannot relayout the tree.
* **One scaled boundary.** Every logical size reaches the canvas through
  `OpenHarmonyFontManager.ScaleFontSize`: `OpenHarmonyLabelHandler.MeasureText` scales the
  native measurement and its arithmetic fallback, the plain and `FormattedText` run drawing in
  `OpenHarmonyTextView` scales `canvas.FontSize` (and the synthetic bold offset and decoration
  metrics), the entry/editor/searchbar text, placeholder, IME composition and per-character
  caret metrics scale in `OpenHarmonyView`, and the slice's self-drawn chrome (picker value and
  dropdown rows, calendar header/weekday/day labels, tab captions, title bar, navigation bar
  toolbar, stepper, swipe panel, flyout rows, alerts, tooltips) scales its fixed sizes through
  the same helper. At the default scale of 1 the multiplier is identity, so the existing output
  is unchanged.
* **Caches follow the scale.** Text measurements are cached per (text, logical size, typeface
  generation) in `OpenHarmonyLabelHandler`; the key now also carries the font-scale generation,
  and the view-level line-break, formatted-layout, natural-line-height and per-character caches
  carry the same generation (or key on the scaled size), so a scale change can never serve
  metrics computed for the previous size.
* **Limits (recorded).** The scale is a single process-wide value (the platform's own font size
  setting is process-wide). Character spacing, paddings, row heights and other pixel geometry stay
  physical; only text metrics scale. The diagnostics overlay (a debug tool that draws type names)
  keeps its fixed 18 px labels.
* **Source wiring (T21 leftovers).** The ArkTS shell reads `Configuration.fontSizeScale` when the
  ability is created and on every `onConfigurationUpdated`, and forwards it with
  `host.notifyFontScale(scale)`; the native host normalizes invalid values to 1, remembers the last
  value and replays it to a listener that registers later (`ohos_host_font_scale_set`).
  `OpenHarmonySystemFontScale` registers that listener from a `[ModuleInitializer]` (guarded: no
  host library is a no-op), publishes through the public setter and raises `Changed` only when the
  effective value moved; the app host re-arranges at the last surface size and marks the surface
  dirty, so the change re-measures every handler (through the generation-keyed caches) and repaints,
  exactly like a platform configuration change.

Pinned by three interaction checks in `ohos-workload/test/maui-platform-verify` (528 -> 531, floor
508 -> 511): `t21 font scale shell pins` requires both abilities of the three preview packs to
import `Configuration`, read `fontSizeScale` at create and in `onConfigurationUpdated` and forward
it through `host.notifyFontScale` (byte-identical across the packs); `t21 font scale source
contract` pins the managed listener entry point (`ohos_host_font_scale_set`), the NAPI notify with
its late-listener replay in the host and the export list entry; `t21 font scale apply` drives the
managed path off-device (a reported change publishes to the font manager and re-arranges exactly
once, the same setting again is a no-op, and an invalid value resets to 1 and re-arranges).

## CarouselView group slides (`OpenHarmonyCarouselView`, `OpenHarmonyCarouselViewHandler`)

`CarouselView` derives from `ItemsView`, not from `GroupableItemsView`, so this MAUI version has
no grouping API on it (no `IsGrouped`, no `GroupHeaderTemplate`/`GroupFooterTemplate`). A
grouped `ItemsSource` - every element is a non-string collection, the shape the `CollectionView`
groups use - was therefore flattened to its item slides with a one-time status note and the
group headers/footers were unexpressible (T12).

* **The platform templates.** `OpenHarmonyCarouselView` adds two attached bindable properties in
  `Microsoft.Maui.Platform`: `GroupHeaderTemplate` and `GroupFooterTemplate` (`Get`/`Set` pair,
  null clears). They are the carousel's half of the `CollectionView` group API: set on a
  `CarouselView` (code-behind or XAML with the platform namespace), they claim the slide stream.
  Setting or clearing one re-materialises a connected carousel through
  `OpenHarmonyCarouselViewHandler.RebuildFromGroupTemplates` (rebuild + `CurrentItem` sync +
  redraw) and materialises on connect when set before the handler exists.
* **The slide stream.** The old `MaterializeItems` (flattened items) becomes `MaterializeSlides`,
  returning `CarouselSlide` records (`Data` + `Kind`: `Item`, `GroupHeader`, `GroupFooter`).
  Without templates a grouped source keeps the legacy flatten and the `carousel.grouped` note.
  With a header and/or footer template set, every group emits a header slide and/or footer slide
  around its items in source order; the slide carries the group object as `Data`. The
  non-grouped cache is unchanged (source reference + `ICollection.Count`); grouped sources are
  never cached (their slide count is not the outer count). `Position`/`CurrentItem`/`ScrollTo`
  and the page-indicator dots count the same stream, so `Position` indexes slides - with group
  templates that index includes the header/footer slides - and `CurrentItem` mirrors the slide
  at `Position` (for a header/footer slide, the group).
* **Realising a group slide.** An item slide goes through `ItemTemplate` (fallback: label with
  the item's text). A header/footer slide goes through its group template: the materialised view
  itself is the slide, bound to the group object, so template bindings resolve against the group
  (a `Label` template included). A template that materialises content which is not a `View` is
  reported once through the status channel and the group falls through the item template (or the
  text fallback), keeping the slide visible.
* **Limits (recorded).** The templates are platform extensions: stock MAUI has no property to
  set, so an app that never opts in keeps the legacy flatten (by design - the carousel has no
  template it could draw a header/footer with). Headers are not collapsible like the
  `CollectionView`'s group headers, and the carousel still has no page animation (`ScrollTo`
  jumps, reported once when animated).

## Shell current page in the compositor and accessibility walks

The W6A re-scan of the rendering surface found the same class of gap for `Shell` that FIX-TABBED
found for `TabbedPage`: with a Shell as the render root, the headless probe sampled the renderer's
base fill (`#000000`) where the current page's content belongs, while the same page as a bare root
painted its own fill (`#FF0000`). The shell handler already realizes and arranges the page
(`OpenHarmonyShellHandler.MapShell` / `ArrangeContent`), but neither walk visited it: rc.1's
`Shell` is not an `ILayout` or an `IContentView`, and the `ChildEnumerator` had no Shell case, so
drawing, hit-testing and animation probing stopped at the chrome and bottom bar the platform view
paints itself. `OpenHarmonyAccessibility.PushChildren` carried the identical omission, so
assistive technology never saw the page either.

Both walks now yield `Shell.CurrentPage` exactly like `TabbedPage.CurrentPage` - the same
`!ReferenceEquals(..., _presentedContent)` guard, chained right after the tabbed-page phase and
before the flyout phases (the accessibility builder mirrors it next to its tabbed-page branch) -
so the current page participates in drawing, hit-testing, the ordered (ZIndex) walk and the
published shadow tree, and all of them follow an item switch.

Pinned by four interaction checks in `ohos-workload/test/maui-platform-verify` (485 -> 489,
floor 465 -> 469): `shell draw current` renders a two-item Shell through a text-recording canvas
and requires the current page's label in the frame with the other page's label absent (both pages
are materialized up front through direct `ShellContent.Content`, so the check fails on the pre-fix
slice for the walk and not for lazy creation), `shell a11y current` requires the current page's
subtree in the published tree, and the `after switch` pair taps the second bottom-bar item and
requires both walks to follow `CurrentItem`/`CurrentPage`. The pixel suite
(`ohos-workload/test/headless-render`) gains a control (the page as a bare root paints red) plus
`shell current page draws under the shell` (red) and `shell item switch repaints the new page`
(lime); the pre-fix slice fails the two shell checks against the canvas fill.

## FlyoutPage in the accessibility walk

SOAK-JI traced the device `--a11y-probe` `nodeCount=1` to the walk root: the accessibility walk
starts at `IWindow.Content`, the hello-maui-app window is a `FlyoutPage`, and
`OpenHarmonyAccessibility.PushChildren` had no FlyoutPage branch (the compositor's
`ChildEnumerator` has had the flyout phases since the flyout support landed: `Detail` always
visible, `Flyout` only while `IsPresented`). The shadow tree therefore stopped at the root and
published exactly one node; the shell's self-check dialog reads that number through
`host.accessibilityNodeCount()`.

`PushChildren` now mirrors the compositor: it pushes `FlyoutPage.Detail` unconditionally and
`FlyoutPage.Flyout` while `IsPresented`, so a flyout-rooted window publishes the detail page's
subtree (the sample's Home tab content) and follows a presented panel. rc.1's `FlyoutPage` is not
an `IContentView`, so the presented-content branch cannot reach either pane.

Pinned by two interaction checks in `ohos-workload/test/maui-platform-verify` (591 -> 593,
floor 573 -> 575): `a11y-flyout detail` publishes a FlyoutPage and requires the detail label node
in the tree (parent non-zero, node count > 1; the pre-fix slice publishes only the root, which is
also the negative control), and `a11y-flyout panel` sets `IsPresented` and requires the flyout
label in the tree with the detail kept. Device (probe5 AOT, FIX-A11YFLYOUT + FIX-PREEMPT-RAW
shell abc 370240 / `4b439e83…`): the self-check dialog reads `nodeCount=70` on the Home state
(content-page nodes) where it read 1 before.

## Media playback (`OpenHarmonyMediaPlayer`, T20)

MAUI has no media-player abstraction; the MediaElement-shaped consumer is the CommunityToolkit.Maui
control, so this is a platform extension like the Bluetooth GATT surface. It rides the established
host/ArkTS request-response bridge and owns one process-wide AVPlayer in the shell sink:

  managed call -> P/Invoke ohos_host_media_request(requestId, op, payload) -> the shell's
    registerMediaSink handler lazily imports @kit.MediaKit and drives one AVPlayer ->
    host.notifyMediaResult(requestId, code, payload) -> the awaiting Task; unsolicited player
    events (stateChange/timeUpdate/durationUpdate/error) are pushed through a separate export
    (ohos_host_media_register_event) so an older host library still serves the request half.

Ops: 0 load (payload `kind\tlocation`; kind 0 url / 1 rawfile / 2 sandbox file path), 1 play,
2 pause, 3 stop, 4 seek (milliseconds), 5 release (stop + release + close the descriptor),
6 status (answers `state\tpositionMs\tdurationMs`). The load answer waits for the SDK's
'prepared' transition; play/pause/stop/seek answer when the SDK call resolves. Event payloads are
`state\t<name>[\t<reason>]`, `time\t<ms>`, `duration\t<ms>` and `error\t<code>\t<message>`;
the state names are the AVPlayer states the SDK documents and map onto
OpenHarmonyMediaPlaybackState. Result codes: 0 success, -1 unavailable (no host library, no sink,
no Media Kit), -2 a transient kit failure; -1 flips IsSupported false and keeps it there.

Source descriptors: an http/https/file URL goes to avPlayer.url; a rawfile name resolves through
the ability context's resourceManager.getRawFd into avPlayer.fdSrc and is closed on release; a
sandbox path is opened by the shell (fs.openSync READ_ONLY) and closed on release. A load replaces
the previous source (release first). Requests are serialized through a promise chain, so one load
cannot race another.

Degradation: the Media Kit import is lazy and cached. A runtime that resolves @kit.MediaKit
without the media namespace (or without createAVPlayer) is treated as unavailable and answers -1,
not -2: the local OpenHarmony desktop image (7.0.0.111 system) declares
SystemCapability.Multimedia.Media.Core yet resolves the kit without the player API, so on-device
playback there is blocked at the platform layer while the sink itself stays healthy (the shell
self-test still answers status op 6). On a runtime with the player API the same sink drives real
playback; that path is verified off-device by the interaction suite and was exercised on device up
to the kit boundary.

Limits (recorded once): this MediaKit bridge (`OpenHarmonyMediaPlayer`) owns one AVPlayer per
process (a multi-player extension would add a player id to the payloads) and has no
volume/speed/loop ops; position ticks follow the SDK's timeUpdate cadence. The toolkit control
itself is not part of this slice — the MediaElement shape uses `OpenHarmonyMediaElementSurface`
(overlay page `media.html`), which maps `Volume`/`Muted` through `SetVolumeAsync`/`SetMutedAsync`
and the handler mappers; `media.html` accepts an initial `loop` option, but the surface does
not expose loop/speed setters yet.

Pinned by four interaction checks in ohos-workload/test/maui-platform-verify: the three-pack shell
pins (sink registration, lazy import, AVPlayer calls, event records) plus the host exports/NAPI
module-table/source contract, the off-device degradation of every call (Unavailable, invalid
source/seek fail fast, IsSupported false), the native-shaped event parser (state/time/duration/
error, malformed payloads ignored) and the op-6 status parser. On device the sink is exercised by
the page's media self-test line (`media self-test media-kit=missing media-core-capability=true`)
and, when the kit is present, by the app probe started from an `app://media/probe` activation.

## Map launching (`OpenHarmonyMapLauncher`, `IMap`)

Essentials `Map` (`Microsoft.Maui.ApplicationModel.IMap`) was the last missing Essentials surface
of the slice (T18): `Map.Default` had no platform implementation, so `OpenAsync`/`TryOpenAsync`
fell through to the package's reference implementation. The launcher rides the existing ArkTS
`startAbility` bridge - no new host export or shell sink:

* `OpenHarmonyMapLauncher` builds the Android-shaped `geo:` URI the OpenHarmony ability manager
  matches to installed map applications (the documented platform map-jump: an implicit
  `ohos.want.action.viewData` Want carrying `geo:latitude,longitude?q=...`; the slice's existing
  ability bridge already sends exactly that Want for kind 0, so `OpenHarmonyAbilityBridge.TryOpenUri`
  is the whole dispatch half). Location form: `geo:{lat},{lng}?q={lat},{lng}`; placemark form:
  `geo:0,0?q={escaped address}` (Thoroughfare Locality AdminArea PostalCode CountryName, the same
  five fields MAUI's platforms join, `Uri.EscapeDataString`'d); both append `({escaped name})`
  from `MapLaunchOptions.Name` when set, like Android. Numbers use the invariant culture.
* `Map.Default` installation uses the established field-reflection `InstallDefault` pattern
  (`Map.defaultImplementation`) from a `[ModuleInitializer]`, and `UseOpenHarmony` also registers
  the singleton as `IMap`, so both `Map.Default` and DI resolution land on the slice.
* Limits (documented once, no silent gaps): `MapLaunchOptions.NavigationMode` has no `geo:`
  carrier on OpenHarmony - vendor URIs (`amapuri:`, `baidumap:`, Petal's `maps://`) are not
  generic - so a non-`None` mode still opens the plain location and the unrepresentable part is
  reported once through the status channel; `TryOpenAsync` reports whether the ability bridge
  dispatched the Want, not whether an installed map application matched it (OpenHarmony has no
  synchronous URI-handler query, the same limit `OpenHarmonyLauncher.CanOpenAsync` records); and
  off-device every call answers false / a completed task without throwing.

Pinned by three interaction checks in `ohos-workload/test/maui-platform-verify` (501 -> 504,
floor 481 -> 484): `t18 map defaults` requires `Map.Default` to be the slice singleton and the
same instance DI resolves; `t18 map uri` pins the three URI shapes (plain, named, escaped
placemark with a non-`None` navigation mode left in place); `t18 map degraded off-device` pins
that both `OpenAsync` overloads complete and both `TryOpenAsync` overloads answer false without
throwing when no host library/shell sink exists.

## Uneven TableView rows (`OpenHarmonyItemListMaterializer`, `OpenHarmonyTableViewHandler`)

`TableView.HasUnevenRows` used to be an honest degradation: the shared virtualized list pipeline
modelled one slot height (`TableView.RowHeight`) for every row, the handler mapped the switch to
a one-time status note, and `Cell.Height` was ignored. The materializer now has an opt-in
variable-height mode the TableView handler drives:

* **Contract.** `HasUnevenRows = true` measures every row: a positive `Cell.Height` is the row's
  height (the `Cell.RenderHeight` precedence), otherwise the row keeps its measured content
  height. `RowHeight` (when positive) only seeds the estimate for rows that have not been
  measured yet - Android's adapter ignores `RowHeight` for uneven rows and iOS falls back to
  `UITableView.AutomaticDimension` with a 44pt estimate, which is the default here. Turning the
  switch off restores the one-`RowHeight` slot model; both mapper paths rewrite the materializer
  metrics and reset the window.
* **Slots.** The variable mode keeps the existing slot projection (collapse/expand, span-1 only)
  and maintains a per-row measured-height dictionary plus lazily rebuilt visible-slot prefix
  offsets; unmeasured rows are placed with the estimate, so the scroll extent and the row
  positions converge as rows enter the window. The window is walked over the offsets (margin on
  both ends) and then extended until a measured row covers the viewport bottom, so a
  taller-than-estimated row cannot leave a blank tail. `ScrollTo`, the update anchors and the
  last-visible-item walk use the same per-row heights. The mode is TableView-only: the
  CollectionView grid and the other list controls keep the uniform slot maths.
* **Limits (recorded).** A live `Cell.Height` change is applied on the next arrange/window
  update; `Cell.ForceUpdateSize` is not wired (upstream gates it on `Parent as TableView`, which
  is not a sectioned cell's parent in this MAUI version). The scroll extent of the not-yet-
  measured tail is an estimate, like every virtualizing platform, and the estimate-based window
  can keep rows that a later measurement moves out of view until the next update.

Pinned by five interaction checks in `ohos-workload/test/maui-platform-verify` (513 -> 518,
floor 493 -> 498): `tableview uneven heights` (a 120-high ViewCell row and a `Cell.Height = 90`
row measure at those heights beside a shorter text row; the old pipeline clipped every row to
one slot, so the check fails pre-change), `tableview uneven stack` (the rows stack on each
other's measured height plus the row spacing and the content height ends at the last row's
bottom), `tableview uneven scroll` (a 25-row table materializes a window, not all rows, and a
jump to the content end reaches the last row whose measured bottom is the reported content
height), `tableview uneven toggle` (HasUnevenRows off restores the 52+6 slot pitch and the
`Cell.Height` row measures again when the switch returns), and `tableview uneven pins` (the
handler/materializer contract; the old "not represented" note is gone). The pixel suite is
unchanged and green.
## Rich shell flyout rows (`OpenHarmonyShellFlyout`)

The drawer's item rows are MAUI's canonical flyout model (T14 leftovers): while the panel is open,
`IShellController.GenerateFlyoutGrouping()` supplies the rows instead of a walk over `shell.Items`,
so the compositor shows what every platform renderer shows:

* **Canonical rows.** Implicit `ShellItem`/`ShellSection` wrappers flatten to the `ShellContent`
  they stand for; an element hidden with `FlyoutItemIsVisible=false` disappears; an item or section
  with `FlyoutDisplayOptions.AsMultipleItems` expands into one row per visible child; a plain
  `TabBar` is excluded from the flyout (the grouping drops it, like the platform renderers); and
  the current `ShellContent`'s visible `MenuItems` append right after its row. Every row carries the
  element it stands for (`OpenHarmonyFlyoutRow.Target`): a tap on an `AsMultipleItems` row selects
  the child section/content chain, and a menu row runs `IMenuItemController.Activate()`
  (Clicked/Command, gated by `IsEnabled`).
* **Templates.** An item row resolves `Shell.ItemTemplate` (the element's own attached value first,
  then the shell's), a menu row resolves `Shell.MenuItemTemplate` in MAUI's order (the item's
  parent, then the item, then the shell), and the content is bound to the element. Without an
  explicit template the row keeps the element's text: this compositor cannot host MAUI's default
  flyout cell (a `Cell`), so the text row is the default-cell equivalent.
* **FlyoutContent.** `Shell.FlyoutContent`/`FlyoutContentTemplate` resolves through
  `IShellController.FlyoutContent`; the resolved view replaces the item rows and fills the panel
  between the header and footer rows (`OpenHarmonyFlyoutRow.IsBody`), and its own content receives
  touches first, exactly like an item row. A template content binds against the Shell.
* **Connected section subtrees.** The resolved header/footer/content views are Shell-owned, so the
  materializer connects their subtree (idempotent) before measuring - the section's inner content
  then has a platform view to measure, draw and hit-test like a template row.
* **Limits (recorded).** Row icons are not drawn (the flat rows never drew them either); a
  `DataTemplate` that materializes a `Cell` falls back to the text row; the panel still opens
  without page animation, and `FlyoutHeaderBehavior` (scroll/collapse) stays unmapped.

Pinned by ten interaction checks in `ohos-workload/test/maui-platform-verify` (513 -> 523, floor
493 -> 503): the T14 block now pins the canonical row targets and bindings (an implicit item binds
to its `ShellContent`), `t14 menu item template/text fallback/activation` pin `Shell.MenuItemTemplate`
rows (template binding, the text row without a template, `IMenuItemController.Activate`),
`t14 as-multiple-items rows/select` pin the `AsMultipleItems` expansion and its child selection, and
`t14 flyout content rows/layout/button tap/template` pin `Shell.FlyoutContent` replacing the rows,
filling the panel and owning its touches, with its template resolving against the Shell.
