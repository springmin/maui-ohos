// ContentView/TemplatedView handler for OpenHarmony: the content is arranged inside the view's
// frame (MAUI has no platform layout for them without a handler, so their children would stay
// unarranged otherwise).
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;

namespace Microsoft.Maui.Platform;

/// <summary>Handler for <see cref="TemplatedView"/> that arranges the presented content inside the view's frame on OpenHarmony.</summary>
public sealed class OpenHarmonyContentViewHandler : OpenHarmonyViewHandler<TemplatedView>
{
    public static readonly IPropertyMapper<TemplatedView, OpenHarmonyContentViewHandler> Mapper =
        new PropertyMapper<TemplatedView, OpenHarmonyContentViewHandler>(ViewMapper);

    /// <summary>Initializes a new instance of the <see cref="OpenHarmonyContentViewHandler"/> class.</summary>
    public OpenHarmonyContentViewHandler() : base(Mapper) { }

    protected override OpenHarmonyView CreatePlatformView() => new();

    // AUTODISCONNECT: a ContentView's Content swap removes the old content from the logical
    // tree; watching the view's subtree releases an overlay owned by a removed web control and
    // re-claims it when it is set back (the page/layout watchers cover the nested cases too,
    // and the owner calls are idempotent).
    protected override void ConnectHandler(OpenHarmonyView platformView)
    {
        base.ConnectHandler(platformView);
        OpenHarmonyOverlaySlotWatch.Watch(VirtualView);
    }

    protected override void DisconnectHandler(OpenHarmonyView platformView)
    {
        OpenHarmonyOverlaySlotWatch.Unwatch(VirtualView);
        base.DisconnectHandler(platformView);
    }

    private IView? Content => (VirtualView as IContentView)?.PresentedContent as IView;

    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
        => Content is { } content
            ? content.Measure(widthConstraint, heightConstraint)
            : base.GetDesiredSize(widthConstraint, heightConstraint);

    public override void PlatformArrange(Rect frame)
    {
        base.PlatformArrange(frame);
        if (Content is { } content)
        {
            OpenHarmonyHandlerConnector.ConnectTree(content);
            content.Measure(frame.Width, frame.Height);
            content.Arrange(new Rect(frame.X, frame.Y, frame.Width, frame.Height));
        }
    }
}
