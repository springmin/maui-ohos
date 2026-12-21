using System;
using System.Runtime.InteropServices;

namespace Microsoft.Maui.Platform;

// Safe wrappers for the pointer-taking Marshal helpers used by the OpenHarmony P/Invoke
// callbacks. MemorySafetyRulesVersion=2 marks those Marshal APIs unsafe, while the
// [UnmanagedCallersOnly] callback methods remain safe entry points.
internal static class OpenHarmonyInterop
{
    internal static string? PtrToStringUtf8(IntPtr pointer)
    {
        unsafe
        {
            return Marshal.PtrToStringUTF8(pointer);
        }
    }

    internal static string? PtrToStringAnsi(IntPtr pointer)
    {
        unsafe
        {
            return Marshal.PtrToStringAnsi(pointer);
        }
    }

    internal static void Copy(IntPtr source, byte[] destination, int startIndex, int length)
    {
        unsafe
        {
            Marshal.Copy(source, destination, startIndex, length);
        }
    }
}
