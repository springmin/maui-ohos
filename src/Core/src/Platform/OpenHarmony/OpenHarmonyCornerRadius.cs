namespace Microsoft.Maui.Platform;

/// <summary>
/// Converts the MAUI button corner-radius surface to the single uniform radius the compositor
/// can draw. MAUI 11 exposed an int here; the current interface exposes a per-corner
/// <see cref="CornerRadius"/> struct, so this accepts both shapes while the local test apps
/// still compile the platform slice against the 11.0 package.
/// </summary>
internal static class OpenHarmonyCornerRadius
{
    public static float ToUniform(object? value, float fallback)
    {
        return value switch
        {
            CornerRadius radius => (float)radius.TopLeft,
            int radius => radius,
            float radius => radius,
            double radius => (float)radius,
            _ => fallback,
        };
    }
}
