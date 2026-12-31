using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.WebView;
using Microsoft.Extensions.FileProviders;
using Microsoft.Maui.Handlers;

namespace Microsoft.AspNetCore.Components.WebView.Maui
{
	// Minimal OpenHarmony platform partial so the shared package surface compiles in the
	// maui-ohos tree. The OpenHarmony platform slice ships its own OpenHarmonyBlazorWebViewHandler
	// for Controls hosts; this package-level handler stays inert unless a platform host supplies one.
	public partial class BlazorWebViewHandler : ViewHandler<IBlazorWebView, object>
	{
#pragma warning disable CS0649 // The inert OpenHarmony platform partial never starts a WebViewManager.
		private WebViewManager? _webviewManager;
#pragma warning restore CS0649

		protected override object CreatePlatformView() => throw new NotSupportedException();

		public virtual IFileProvider CreateFileProvider(string contentRootDir) => throw new NotSupportedException();

		public virtual Task<bool> TryDispatchAsync(Action<IServiceProvider> workItem) => throw new NotSupportedException();

		private void StartWebViewCore(IServiceProvider services, BlazorWebViewHostPage hostPage)
		{
		}
	}
}
