// Layout handler for OpenHarmony: keeps the compositor's child list in sync with ILayout.
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Graphics;

namespace Microsoft.Maui.Platform;

/// <summary>Handler for <see cref="ILayout"/> that keeps the OpenHarmony compositor's child list in sync with MAUI layout children.</summary>
public sealed class OpenHarmonyLayoutHandler : OpenHarmonyViewHandler<ILayout>, ILayoutHandler
{
    public static readonly IPropertyMapper<ILayout, OpenHarmonyLayoutHandler> Mapper =
        new PropertyMapper<ILayout, OpenHarmonyLayoutHandler>(ViewMapper);

    /// <summary>Initializes a new instance of the <see cref="OpenHarmonyLayoutHandler"/> class.</summary>
    public OpenHarmonyLayoutHandler() : base(Mapper) { }

    // ILayoutHandler redeclares PlatformView as non-nullable in the platform contract.
    object ILayoutHandler.PlatformView => PlatformView!;

    protected override OpenHarmonyView CreatePlatformView() => new();

    // AUTODISCONNECT: a layout removal (Clear/Remove/indexer update) keeps the removed child's
    // Element handler connected (MAUI semantics), so the web controls' ArkWeb overlays would
    // stay claimed. Watch the layout's subtree and release/re-claim through the owner contract;
    // the page and content-view handlers watch their own subtrees too, and the calls are
    // idempotent.
    protected override void ConnectHandler(OpenHarmonyView platformView)
    {
        base.ConnectHandler(platformView);
        OpenHarmonyOverlaySlotWatch.Watch(VirtualView as Microsoft.Maui.Controls.Element);
    }

    protected override void DisconnectHandler(OpenHarmonyView platformView)
    {
        OpenHarmonyOverlaySlotWatch.Unwatch(VirtualView as Microsoft.Maui.Controls.Element);
        base.DisconnectHandler(platformView);
    }

    // Drive MAUI's cross-platform layout pipeline: Measure/Arrange on the virtual view are
    // routed through the layout's own measure/arrange logic (as the platform handlers do).
    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
        => VirtualView is Microsoft.Maui.Controls.Layout layout
            ? layout.CrossPlatformMeasure(widthConstraint, heightConstraint)
            : base.GetDesiredSize(widthConstraint, heightConstraint);

    public override void PlatformArrange(Rect frame)
    {
        if (VirtualView is Microsoft.Maui.Controls.Layout layout)
        {
            // Children whose handlers were connected after the last measure pass (for example
            // collection views built during tree connection) still report an empty desired size;
            // MAUI's arrange would skip them, so measure them again first.
            foreach (IView child in layout)
            {
                Size desired = child.DesiredSize;
                if (desired.Width <= 0 || desired.Height <= 0)
                {
                    child.Measure(frame.Width, frame.Height);
                }
            }
            layout.CrossPlatformArrange(frame);
        }
        else
        {
            base.PlatformArrange(frame);
        }
    }

    public void Add(IView child)
    {
        if (child.Handler?.PlatformView is OpenHarmonyView platformChild && !PlatformView.Children.Contains(platformChild))
        {
            PlatformView.Children.Add(platformChild);
        }
    }

    public void Remove(IView child)
    {
        if (child.Handler?.PlatformView is OpenHarmonyView platformChild)
        {
            PlatformView.Children.Remove(platformChild);
        }
    }

    public void Clear() => PlatformView.Children.Clear();

    public void Insert(int index, IView child)
    {
        if (child.Handler?.PlatformView is not OpenHarmonyView platformChild)
        {
            return;
        }
        PlatformView.Children.Remove(platformChild);
        if (index < 0 || index > PlatformView.Children.Count)
        {
            PlatformView.Children.Add(platformChild);
        }
        else
        {
            PlatformView.Children.Insert(index, platformChild);
        }
    }

    public void Update(int index, IView child) => Insert(index, child);

    public void UpdateZIndex(IView child)
    {
        // The compositor re-reads each child's ZIndex when it draws, so the change only needs a
        // frame: the child list itself stays in insertion order (the draw/hit-test walk orders it
        // iteratively by ZIndex).
        Microsoft.OpenHarmony.Hosting.OpenHarmonyBridge.RequestRedraw();
    }
}
