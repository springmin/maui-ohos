#if OPENHARMONY_BLAZOR_WEBVIEW
// Source-generated JSON context for the BlazorWebView platform handler that is compiled into
// the Microsoft.AspNetCore.Components.WebView.Maui package for OpenHarmony. Keeping these
// registrations in a context owned by the handler lets the package compile the handler without
// making Core/Controls.Core reference the BlazorWebView package types (which would form a
// project-reference cycle).
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;

namespace Microsoft.Maui.Platform;

[JsonSerializable(typeof(OpenHarmonyBlazorWebViewHandler.BlazorAssetsConfig))]
[JsonSerializable(typeof(JsonElement[]))]
[JsonSerializable(typeof(JSCallResultType))]
[JsonSerializable(typeof(JSCallType))]
[JsonSerializable(typeof(NavigationOptions))]
[JsonSerializable(typeof(string))]
internal sealed partial class OpenHarmonyBlazorJsonContext : JsonSerializerContext
{
}
#endif
