using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Xunit;

namespace Microsoft.Maui.Core.OpenHarmony.UnitTests;

/// <summary>
/// Host-runnable checks for the pure managed contracts in the OpenHarmony platform slice. These
/// intentionally avoid native calls (the host library is absent off-device) and assert the
/// mappings the slice publishes to the platform.
/// </summary>
public class OpenHarmonyPlatformTests
{
    [Theory]
    [InlineData("aBc", TextTransform.None, "aBc")]
    [InlineData("aBc", TextTransform.Uppercase, "ABC")]
    [InlineData("aBc", TextTransform.Lowercase, "abc")]
    [InlineData("", TextTransform.Uppercase, "")]
    public void ApplyTextTransform_MatchesTheMauiTextTransformContract(
        string text, TextTransform transform, string expected)
    {
        Assert.Equal(expected, OpenHarmonyFormattedText.ApplyTextTransform(text, transform));
    }

    [Fact]
    public void ActionsFor_ButtonPublishesClickOnly()
    {
        IReadOnlyList<OpenHarmonyAccessibilityAction> actions = OpenHarmonyAccessibility.ActionsFor("button");

        Assert.Equal(new[] { OpenHarmonyAccessibilityAction.Click }, actions);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("checkBox")]
    [InlineData("switch")]
    public void ActionsFor_OtherClickRolesPublishClickOnly(string role)
    {
        Assert.Equal(
            new[] { OpenHarmonyAccessibilityAction.Click },
            OpenHarmonyAccessibility.ActionsFor(role));
    }

    [Fact]
    public void ActionsFor_TextInputPublishesEditActionsButNotScroll()
    {
        IReadOnlyList<OpenHarmonyAccessibilityAction> actions = OpenHarmonyAccessibility.ActionsFor("textInput");

        Assert.Contains(OpenHarmonyAccessibilityAction.Click, actions);
        Assert.Contains(OpenHarmonyAccessibilityAction.Copy, actions);
        Assert.Contains(OpenHarmonyAccessibilityAction.Paste, actions);
        Assert.Contains(OpenHarmonyAccessibilityAction.Cut, actions);
        Assert.Contains(OpenHarmonyAccessibilityAction.SelectText, actions);
        Assert.DoesNotContain(OpenHarmonyAccessibilityAction.ScrollForward, actions);
        Assert.DoesNotContain(OpenHarmonyAccessibilityAction.ScrollBackward, actions);
    }

    [Theory]
    [InlineData("slider")]
    [InlineData("scroll")]
    public void ActionsFor_ScrollableRolesPublishBothDirections(string role)
    {
        IReadOnlyList<OpenHarmonyAccessibilityAction> actions = OpenHarmonyAccessibility.ActionsFor(role);

        Assert.Equal(
            new[]
            {
                OpenHarmonyAccessibilityAction.ScrollForward,
                OpenHarmonyAccessibilityAction.ScrollBackward,
            },
            actions);
    }

    [Fact]
    public void ActionsFor_UnknownRolePublishesNothing()
    {
        Assert.Empty(OpenHarmonyAccessibility.ActionsFor("not-a-role"));
    }

    [Theory]
    [InlineData("res/icon.png", true)]
    [InlineData("nested/res/icon.png", true)]
    [InlineData("../secret", false)]
    [InlineData("/absolute.png", false)]
    [InlineData("back\\slash.png", false)]
    [InlineData("double//slash.png", false)]
    [InlineData("res/../escape.png", false)]
    [InlineData("", false)]
    public void IsSafeRawFileName_AcceptsOnlyRelativeForwardSlashPaths(string name, bool expected)
    {
        Assert.Equal(expected, OpenHarmonyMediaElementSurface.IsSafeRawFileName(name, out _));
    }

    [Theory]
    [InlineData("/data/storage/el2/base/files/movie.mp4", true)]
    [InlineData("/data/storage/el2/base/files/../escape.mp4", false)]
    [InlineData("relative/movie.mp4", false)]
    [InlineData("/data/storage/el2/base/files\\movie.mp4", false)]
    [InlineData("", false)]
    public void IsSafeFilePath_AcceptsOnlyAbsoluteSandboxPaths(string path, bool expected)
    {
        Assert.Equal(expected, OpenHarmonyMediaElementSurface.IsSafeFilePath(path, out _));
    }

    [Fact]
    public void ImageDimensions_ParseSupportedHeaders()
    {
        AssertImageSize(PngHeader(320, 180), 320, 180);
        AssertImageSize(JpegHeader(640, 480), 640, 480);
        AssertImageSize(GifHeader(120, 90), 120, 90);
        AssertImageSize(BmpHeader(200, 100, topDown: true), 200, 100);
        AssertImageSize(WebPVp8xHeader(800, 600), 800, 600);
        AssertImageSize(WebPVp8lHeader(1024, 768), 1024, 768);
        AssertImageSize(WebPVp8Header(480, 360), 480, 360);
        Assert.False(OpenHarmonyImageDimensions.TryGetSize(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, out _, out _));
    }

    [Fact]
    public void ComputeImageDestination_AspectFitUsesIntrinsicAspectAndCenters()
    {
        RectF square = OpenHarmonyView.ComputeImageDestination(new RectF(0, 0, 200, 100), Aspect.AspectFit, 100, 100);
        Assert.Equal(50f, square.X);
        Assert.Equal(0f, square.Y);
        Assert.Equal(100f, square.Width);
        Assert.Equal(100f, square.Height);

        RectF tall = OpenHarmonyView.ComputeImageDestination(new RectF(0, 0, 200, 100), Aspect.AspectFit, 100, 200);
        Assert.Equal(75f, tall.X);
        Assert.Equal(0f, tall.Y);
        Assert.Equal(50f, tall.Width);
        Assert.Equal(100f, tall.Height);

        RectF wide = OpenHarmonyView.ComputeImageDestination(new RectF(0, 0, 200, 100), Aspect.AspectFit, 200, 100);
        Assert.Equal(new RectF(0, 0, 200, 100), wide);

        RectF fallback = OpenHarmonyView.ComputeImageDestination(new RectF(0, 0, 200, 100), Aspect.AspectFit, 0, 0);
        Assert.Equal(50f, fallback.X);
        Assert.Equal(100f, fallback.Width);

        RectF fill = OpenHarmonyView.ComputeImageDestination(new RectF(0, 0, 200, 100), Aspect.AspectFill, 100, 200);
        Assert.Equal(new RectF(0, 0, 200, 100), fill);
    }

    [Fact]
    public void ImageHandler_ExplicitSizeOverridesIntrinsicImageAndConstraints()
    {
        var image = new Image { WidthRequest = 640, HeightRequest = 480 };
        var handler = new OpenHarmonyImageHandler();
        handler.SetVirtualView(image);
        var view = (OpenHarmonyView)handler.PlatformView;
        view.ImageBytes = PngHeader(1, 1);

        Size explicitSize = handler.GetDesiredSize(1032, double.PositiveInfinity);
        Assert.Equal(640, explicitSize.Width, 3);
        Assert.Equal(480, explicitSize.Height, 3);

        // An explicit request overrides the available-space constraints on that axis, matching
        // the Android/iOS image handlers.
        Size underConstraint = handler.GetDesiredSize(200, 100);
        Assert.Equal(640, underConstraint.Width, 3);
        Assert.Equal(480, underConstraint.Height, 3);

        image.MaximumWidthRequest = 500;
        image.MinimumHeightRequest = 500;
        Size bounded = handler.GetDesiredSize(1032, double.PositiveInfinity);
        Assert.Equal(500, bounded.Width, 3);
        Assert.Equal(500, bounded.Height, 3);
    }

    [Fact]
    public void ImageHandler_IntrinsicAspectScalesToConstraintsAndExplicitWidth()
    {
        var image = new Image();
        var handler = new OpenHarmonyImageHandler();
        handler.SetVirtualView(image);
        var view = (OpenHarmonyView)handler.PlatformView;
        view.ImageBytes = PngHeader(2048, 1536);

        Size widthFit = handler.GetDesiredSize(1032, double.PositiveInfinity);
        Assert.Equal(1032, widthFit.Width, 3);
        Assert.Equal(774, widthFit.Height, 3);

        Size bothFit = handler.GetDesiredSize(100, 100);
        Assert.Equal(100, bothFit.Width, 3);
        Assert.Equal(75, bothFit.Height, 3);

        // Explicit width grows past the intrinsic width while preserving the aspect ratio.
        image.WidthRequest = 4096;
        Size explicitWidth = handler.GetDesiredSize(1032, double.PositiveInfinity);
        Assert.Equal(4096, explicitWidth.Width, 3);
        Assert.Equal(3072, explicitWidth.Height, 3);
    }

    [Fact]
    public void ImageHandler_UnknownHeaderUsesSquareFallbackAndExplicitSize()
    {
        var image = new Image();
        var handler = new OpenHarmonyImageHandler();
        handler.SetVirtualView(image);
        var view = (OpenHarmonyView)handler.PlatformView;
        view.ImageBytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        Size fallback = handler.GetDesiredSize(1000, 1000);
        Assert.Equal(200, fallback.Width, 3);
        Assert.Equal(200, fallback.Height, 3);

        Size constrainedFallback = handler.GetDesiredSize(100, 80);
        Assert.Equal(100, constrainedFallback.Width, 3);
        Assert.Equal(80, constrainedFallback.Height, 3);

        image.WidthRequest = 320;
        image.HeightRequest = 240;
        Size explicitFallback = handler.GetDesiredSize(1000, 1000);
        Assert.Equal(320, explicitFallback.Width, 3);
        Assert.Equal(240, explicitFallback.Height, 3);
    }

    [Fact]
    public void WebViewHandler_HonorsExplicitHeightRequest()
    {
        var web = new WebView { HeightRequest = 900 };
        var handler = new OpenHarmonyWebViewHandler();
        handler.SetVirtualView(web);

        Size desired = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(1200, desired.Width, 3);
        Assert.Equal(900, desired.Height, 3);

        web.HeightRequest = -1;
        Size defaulted = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(400, defaulted.Height, 3);
    }

    [Fact]
    public void HybridWebViewHandler_HonorsExplicitHeightRequest()
    {
        var web = new HybridWebView { HeightRequest = 900 };
        var handler = new OpenHarmonyHybridWebViewHandler();
        handler.SetVirtualView(web);

        Size desired = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(1200, desired.Width, 3);
        Assert.Equal(900, desired.Height, 3);

        web.HeightRequest = -1;
        Size defaulted = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(400, defaulted.Height, 3);
    }

    [Fact]
    public void MediaElementHandler_HonorsExplicitHeightRequest()
    {
        var element = new FakeMediaElementView { HeightRequest = 900 };
        var handler = new OpenHarmonyMediaElementHandler();
        handler.SetVirtualView(element);

        Size desired = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(1200, desired.Width, 3);
        Assert.Equal(900, desired.Height, 3);

        element.HeightRequest = -1;
        Size defaulted = handler.GetDesiredSize(1200, 1400);
        Assert.Equal(400, defaulted.Height, 3);
    }

    [Fact]
    public void CornerRadiusConversion_AcceptsPerCornerAndLegacyIntShapes()
    {
        Assert.Equal(8f, OpenHarmonyCornerRadius.ToUniform(new CornerRadius(8, 4, 2, 1), 24));
        Assert.Equal(24f, OpenHarmonyCornerRadius.ToUniform(24, 0));
        Assert.Equal(0f, OpenHarmonyCornerRadius.ToUniform(null, 0));
    }

    sealed class FakeMediaElementView : View, IOpenHarmonyMediaElementView
    {
        public OpenHarmonyMediaSource Source => OpenHarmonyMediaSource.FromUrl("https://example.com/probe.mp4");
        public OpenHarmonyMediaAspect Aspect => OpenHarmonyMediaAspect.AspectFit;
        public double Volume => 1;
        public bool Muted => false;
    }

    static void AssertImageSize(byte[] data, int expectedWidth, int expectedHeight)
    {
        Assert.True(OpenHarmonyImageDimensions.TryGetSize(data, out int width, out int height));
        Assert.Equal(expectedWidth, width);
        Assert.Equal(expectedHeight, height);
    }

    static byte[] PngHeader(int width, int height)
    {
        byte[] data = new byte[24];
        data[0] = 0x89;
        data[1] = 0x50;
        data[2] = 0x4E;
        data[3] = 0x47;
        data[4] = 0x0D;
        data[5] = 0x0A;
        data[6] = 0x1A;
        data[7] = 0x0A;
        data[12] = (byte)'I';
        data[13] = (byte)'H';
        data[14] = (byte)'D';
        data[15] = (byte)'R';
        data[16] = (byte)(width >> 24);
        data[17] = (byte)(width >> 16);
        data[18] = (byte)(width >> 8);
        data[19] = (byte)width;
        data[20] = (byte)(height >> 24);
        data[21] = (byte)(height >> 16);
        data[22] = (byte)(height >> 8);
        data[23] = (byte)height;
        return data;
    }

    static byte[] JpegHeader(int width, int height) => new byte[]
    {
        0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x11, 0x08,
        (byte)(height >> 8), (byte)height,
        (byte)(width >> 8), (byte)width,
        0x00, 0x00,
    };

    static byte[] GifHeader(int width, int height) => new byte[]
    {
        (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a',
        (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8),
    };

    static byte[] BmpHeader(int width, int height, bool topDown)
    {
        byte[] data = new byte[26];
        data[0] = (byte)'B';
        data[1] = (byte)'M';
        data[18] = (byte)width;
        data[19] = (byte)(width >> 8);
        data[20] = (byte)(width >> 16);
        data[21] = (byte)(width >> 24);
        int storedHeight = topDown ? -height : height;
        data[22] = (byte)storedHeight;
        data[23] = (byte)(storedHeight >> 8);
        data[24] = (byte)(storedHeight >> 16);
        data[25] = (byte)(storedHeight >> 24);
        return data;
    }

    static byte[] WebPVp8xHeader(int width, int height)
    {
        byte[] data = new byte[30];
        WriteAscii(data, 0, "RIFF");
        WriteAscii(data, 8, "WEBP");
        WriteAscii(data, 12, "VP8X");
        int w = width - 1;
        int h = height - 1;
        data[24] = (byte)w;
        data[25] = (byte)(w >> 8);
        data[26] = (byte)(w >> 16);
        data[27] = (byte)h;
        data[28] = (byte)(h >> 8);
        data[29] = (byte)(h >> 16);
        return data;
    }

    static byte[] WebPVp8lHeader(int width, int height)
    {
        byte[] data = new byte[25];
        WriteAscii(data, 0, "RIFF");
        WriteAscii(data, 8, "WEBP");
        WriteAscii(data, 12, "VP8L");
        data[20] = 0x2F;
        uint bits = (uint)(width - 1) | ((uint)(height - 1) << 14);
        data[21] = (byte)bits;
        data[22] = (byte)(bits >> 8);
        data[23] = (byte)(bits >> 16);
        data[24] = (byte)(bits >> 24);
        return data;
    }

    static byte[] WebPVp8Header(int width, int height)
    {
        byte[] data = new byte[30];
        WriteAscii(data, 0, "RIFF");
        WriteAscii(data, 8, "WEBP");
        WriteAscii(data, 12, "VP8 ");
        data[23] = 0x9D;
        data[24] = 0x01;
        data[25] = 0x2A;
        data[26] = (byte)width;
        data[27] = (byte)(width >> 8);
        data[28] = (byte)height;
        data[29] = (byte)(height >> 8);
        return data;
    }

    static void WriteAscii(byte[] data, int offset, string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            data[offset + i] = (byte)text[i];
        }
    }
}
