namespace Microsoft.Maui.Platform;

// Controls does not reference the BlazorWebView package; the real handler ships in that package
// for the OpenHarmony TFM and installs this release hook from its static constructor. Keeping
// the hook in Core/Controls lets OpenHarmonyWebViewHandler release Blazor overlay slots when a
// window closes without creating a Controls -> BlazorWebView package cycle.
internal static class OpenHarmonyBlazorWebViewOverlayHook
{
    internal static System.Action<string>? Handler;

    internal static void ReleaseWindowOverlays(string windowId)
    {
        Handler?.Invoke(windowId);
    }
}
