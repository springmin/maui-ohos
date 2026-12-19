#if OPENHARMONY_AOT
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Platform;
using Microsoft.OpenHarmony.Hosting;

namespace Maui.Controls.Sample;

// OpenHarmony NativeAOT launch surface: the native HAP host dlopens lib<stem>.so and calls
// openharmony_app_main before hostfxr; this entry constructs the MAUI app through the same
// MauiProgram.CreateMauiApp path as the JIT route and runs it on the OpenHarmony platform host.
public static class OpenHarmonyAotEntry
{
	[UnmanagedCallersOnly(EntryPoint = "openharmony_app_main")]
	public static int Main(IntPtr payload)
	{
		var mauiApp = MauiProgram.CreateMauiApp();
		var host = mauiApp.Services.GetRequiredService<OpenHarmonyMauiAppHost>();
		OpenHarmonyBridge.WriteStatus("[Controls.TestCases.HostApp] starting MAUI application (AOT)");
		host.Run(mauiApp.Services.GetRequiredService<IApplication>());

		using var finished = new ManualResetEventSlim(false);
		OpenHarmonyBridge.LifecycleChanged += e =>
		{
			if (e == OpenHarmonyLifecycleEvent.Destroy)
				finished.Set();
		};
		if (OpenHarmonyBridge.Context is not null)
			finished.Wait();
		return 0;
	}
}
#endif
