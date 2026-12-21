#if OPENHARMONY
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.WebView.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using Microsoft.Maui.Maps;
using Microsoft.Maui.Platform;
using Microsoft.OpenHarmony.Hosting;
using Map = Microsoft.Maui.Controls.Maps.Map;

namespace Maui.Controls.Sample;

/// <summary>
/// OpenHarmony-only HostApp startup page that exercises the API26 product paths that the
/// generic controls gallery does not cover on this fork: PlatformImage decode/resize/encode/
/// draw, the non-throwing Maps handlers, and the registered BlazorWebView handler.
/// </summary>
public sealed class OpenHarmonyProductSmokePage : ContentPage
{
	const string OrangePngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAADCAIAAAA2iEnWAAAACXBIWXMAAAABAAAAAQBPJcTWAAAAE0lEQVR4nGP8u5SBgYGBBUTAKQAggQGsd/BKkQAAAABJRU5ErkJggg==";
	const string AlphaPngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAFklEQVR4nGP4z8DQwAAB//8z/Gf4DwAm8gV8MWhVTQAAAABJRU5ErkJggg==";

	readonly Label _status;
	readonly VerticalStackLayout _layout;
	GraphicsView _graphicsView;
	Map _map;
	BlazorWebView _blazor;
	PlatformImageSmokeDrawable _drawable;
	bool _imageOk;
	bool _mapsOk;
	bool _blazorOk;
	bool _mapsFailed;
	bool _blazorFailed;
	string _imageDetails = "not-run";
	string _mapsDetails = "not-run";
	string _blazorDetails = "not-run";
	bool _ran;

	[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(OpenHarmonyBlazorSmokeComponent))]
	public OpenHarmonyProductSmokePage()
	{
		Title = "OpenHarmony Product Smoke";
		_status = new Label
		{
			Text = "running...",
			FontSize = 18,
			AutomationId = "ohos-product-smoke-status",
		};
		_layout = new VerticalStackLayout
		{
			Padding = 24,
			Spacing = 12,
			Children =
			{
				new Label { Text = "OpenHarmony Product Smoke", FontSize = 28 },
				_status,
			},
		};

		// Build every smoke control before the page connects its handlers so the controls
		// are part of the initial layout pass (adding them from an async continuation would
		// race handler connection and leave Handler null).
		try
		{
			_imageOk = RunPlatformImageSmoke(out _imageDetails, out Microsoft.Maui.Graphics.IImage drawImage);
			if (drawImage is not null)
			{
				_drawable = new PlatformImageSmokeDrawable(drawImage);
				_graphicsView = new GraphicsView
				{
					Drawable = _drawable,
					HeightRequest = 100,
					WidthRequest = 100,
					HorizontalOptions = LayoutOptions.Start,
				};
				_layout.Children.Add(_graphicsView);
			}
		}
		catch (Exception ex)
		{
			_imageDetails = $"{ex.GetType().Name}: {ex.Message}";
			Log("platformimage fail " + _imageDetails);
		}

		try
		{
			_map = new Map(MapSpan.FromCenterAndRadius(new Location(37.7749, -122.4194), Distance.FromKilometers(5)))
			{
				HeightRequest = 140,
				WidthRequest = 280,
				HorizontalOptions = LayoutOptions.Start,
				IsScrollEnabled = true,
				IsZoomEnabled = true,
			};
			_map.Pins.Add(new Pin
			{
				Label = "Smoke Pin",
				Address = "San Francisco",
				Location = new Location(37.7749, -122.4194),
			});
			_layout.Children.Add(_map);
			_mapsOk = true;
		}
		catch (Exception ex)
		{
			_mapsFailed = true;
			_mapsDetails = $"{ex.GetType().Name}: {ex.Message}";
			Log("maps fail " + _mapsDetails);
		}

		try
		{
			// The HostApp build stages OpenHarmonyBlazorSmoke/index.html plus the package's
			// blazor.webview.js/blazor.modules.json into the payload, so this mounts a real
			// component through the OpenHarmony BlazorWebView handler and ArkWeb IPC.
			_blazor = new BlazorWebView
			{
				HostPage = "OpenHarmonyBlazorSmoke/index.html",
				HeightRequest = 60,
				WidthRequest = 280,
				HorizontalOptions = LayoutOptions.Start,
			};
			_blazor.RootComponents.Add(new RootComponent
			{
				Selector = "#app",
				ComponentType = typeof(OpenHarmonyBlazorSmokeComponent),
			});
			_layout.Children.Add(_blazor);
			_blazorOk = true;
		}
		catch (Exception ex)
		{
			_blazorFailed = true;
			_blazorDetails = $"{ex.GetType().Name}: {ex.Message}";
			Log("blazor fail " + _blazorDetails);
		}

		Content = new ScrollView { Content = _layout };
	}

	static void Log(string message)
	{
		OpenHarmonyBridge.WriteStatus("[PRODUCTSMOKE] " + message);
		Console.WriteLine("[PRODUCTSMOKE] " + message);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (_ran)
		{
			return;
		}
		_ran = true;
		Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(2), FinishSmoke);
	}

	void FinishSmoke()
	{
		if (_mapsOk && _map is not null)
		{
			try
			{
				_map.MoveToRegion(MapSpan.FromCenterAndRadius(new Location(37.7749, -122.4194), Distance.FromKilometers(10)));
			}
			catch (Exception ex)
			{
				_mapsFailed = true;
				_mapsDetails = $"{ex.GetType().Name}: {ex.Message}";
				Log("maps move fail " + _mapsDetails);
			}
		}

		string mapHandler = _map?.Handler?.GetType().Name ?? "<null>";
		string blazorHandler = _blazor?.Handler?.GetType().Name ?? "<null>";
		bool mapHandlerOk = _mapsOk && !_mapsFailed && mapHandler == "MapHandler";
		bool blazorComponentOk = OpenHarmonyBlazorSmokeComponent.Initialized;
		bool blazorHandlerOk = _blazorOk && !_blazorFailed && blazorHandler == "OpenHarmonyBlazorWebViewHandler" && blazorComponentOk;
		bool drawOk = _drawable?.Ok == true;

		if (mapHandlerOk)
		{
			_mapsDetails = "handler=MapHandler pin=1 region=10km";
		}
		else
		{
			_mapsDetails = $"handler={mapHandler} {_mapsDetails}";
		}
		if (blazorHandlerOk)
		{
			_blazorDetails = "handler=OpenHarmonyBlazorWebViewHandler hostPage=OpenHarmonyBlazorSmoke/index.html component=initialized";
		}
		else
		{
			_blazorDetails = $"handler={blazorHandler} component={blazorComponentOk} {_blazorDetails}";
		}
		if (_drawable is not null && !drawOk)
		{
			_imageDetails = $"{_imageDetails} drawError={_drawable.Error}";
		}

		string summary = $"summary image={_imageOk && drawOk} maps={mapHandlerOk} blazor={blazorHandlerOk} draw={drawOk} mapHandler={mapHandler} blazorHandler={blazorHandler} image[{_imageDetails}] maps[{_mapsDetails}] blazor[{_blazorDetails}]";
		Log(summary);
		_status.Text = summary;
		_status.TextColor = _imageOk && mapHandlerOk && blazorHandlerOk && drawOk ? Colors.Green : Colors.Red;
		OpenHarmonyBridge.RequestRedraw();
	}

	static bool RunPlatformImageSmoke(out string details, out Microsoft.Maui.Graphics.IImage drawImage)
	{
		drawImage = null;
		byte[] png = Convert.FromBase64String(OrangePngBase64);
		using var source = PlatformImage.FromStream(new MemoryStream(png), ImageFormat.Png);
		if (source.Width != 2 || source.Height != 3)
		{
			throw new InvalidOperationException($"unexpected source dimensions {source.Width}x{source.Height}");
		}

		using var identityStream = new MemoryStream();
		source.Save(identityStream, ImageFormat.Png);
		if (!identityStream.ToArray().AsSpan().SequenceEqual(png))
		{
			throw new InvalidOperationException("same-format Save did not preserve source bytes");
		}

		var noUpscale = source.Downsize(10f, 10f);
		if (noUpscale.Width != 2 || noUpscale.Height != 3)
		{
			throw new InvalidOperationException($"downsize upscaled unexpectedly to {noUpscale.Width}x{noUpscale.Height}");
		}

		using var down = source.Downsize(2f, 2f);
		if (down.Width != 1 || down.Height != 2)
		{
			throw new InvalidOperationException($"unexpected downsize dimensions {down.Width}x{down.Height}");
		}

		using var stretched = source.Resize(4f, 4f, ResizeMode.Stretch);
		using var fit = source.Resize(4f, 4f, ResizeMode.Fit);
		using var bleed = source.Resize(4f, 4f, ResizeMode.Bleed);
		if (stretched.Width != 4 || stretched.Height != 4 ||
			fit.Width != 4 || fit.Height != 4 ||
			bleed.Width != 4 || bleed.Height != 4)
		{
			throw new InvalidOperationException(
				$"unexpected resize dimensions stretch={stretched.Width}x{stretched.Height} fit={fit.Width}x{fit.Height} bleed={bleed.Width}x{bleed.Height}");
		}

		using var jpegStream = new MemoryStream();
		source.Save(jpegStream, ImageFormat.Jpeg, 0.8f);
		byte[] jpeg = jpegStream.ToArray();
		if (jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != 0xD8)
		{
			throw new InvalidOperationException("JPEG conversion did not produce a JPEG stream");
		}

		using var jpegImage = new PlatformImage(jpeg, ImageFormat.Jpeg);
		if (jpegImage.Width != 2 || jpegImage.Height != 3)
		{
			throw new InvalidOperationException($"unexpected jpeg dimensions {jpegImage.Width}x{jpegImage.Height}");
		}

		using var asyncJpeg = new MemoryStream();
		source.SaveAsync(asyncJpeg, ImageFormat.Jpeg, 0.5f).GetAwaiter().GetResult();
		byte[] asyncJpegBytes = asyncJpeg.ToArray();
		if (asyncJpegBytes.Length < 4 || asyncJpegBytes[0] != 0xFF || asyncJpegBytes[1] != 0xD8)
		{
			throw new InvalidOperationException("SaveAsync JPEG conversion did not produce a JPEG stream");
		}

		using var convertedPng = new MemoryStream();
		jpegImage.Save(convertedPng, ImageFormat.Png);
		byte[] pngAgain = convertedPng.ToArray();
		if (pngAgain.Length < 8 || pngAgain[0] != 0x89 || pngAgain[1] != 0x50 || pngAgain[2] != 0x4E || pngAgain[3] != 0x47)
		{
			throw new InvalidOperationException("PNG conversion did not produce a PNG stream");
		}
		using var pngImage = new PlatformImage(pngAgain, ImageFormat.Png);
		if (pngImage.Width != 2 || pngImage.Height != 3)
		{
			throw new InvalidOperationException($"unexpected converted png dimensions {pngImage.Width}x{pngImage.Height}");
		}

		using var alphaSource = new PlatformImage(Convert.FromBase64String(AlphaPngBase64), ImageFormat.Png);
		using var alphaResized = alphaSource.Resize(4f, 4f, ResizeMode.Fit);
		using var alphaPng = new MemoryStream();
		alphaResized.Save(alphaPng, ImageFormat.Png);
		using var alphaReloaded = new PlatformImage(alphaPng.ToArray(), ImageFormat.Png);
		if (alphaReloaded.Width != 4 || alphaReloaded.Height != 4)
		{
			throw new InvalidOperationException($"unexpected alpha resize dimensions {alphaReloaded.Width}x{alphaReloaded.Height}");
		}

		drawImage = fit.Resize(120f, 120f, ResizeMode.Fit);
		details = $"source=2x3 identity=ok down=1x2 noUpscale=2x3 fit=4x4 bleed=4x4 stretch=4x4 jpeg={jpeg.Length} asyncJpeg={asyncJpegBytes.Length} png={pngAgain.Length} alpha=4x4";
		return true;
	}

	public sealed class OpenHarmonyBlazorSmokeComponent : ComponentBase
	{
		public static bool Initialized { get; private set; }

		protected override void OnInitialized()
		{
			base.OnInitialized();
			Initialized = true;
			OpenHarmonyBridge.WriteStatus("[PRODUCTSMOKE] blazor component initialized");
		}

		protected override void BuildRenderTree(RenderTreeBuilder builder)
		{
			builder.OpenElement(0, "p");
			builder.AddContent(1, "OpenHarmony BlazorWebView smoke component");
			builder.CloseElement();
		}
	}

	sealed class PlatformImageSmokeDrawable : IDrawable
	{
		readonly Microsoft.Maui.Graphics.IImage _image;

		public PlatformImageSmokeDrawable(Microsoft.Maui.Graphics.IImage image) => _image = image;

		public bool Ok { get; private set; }
		public string Error { get; private set; } = "-";

		public void Draw(ICanvas canvas, RectF dirtyRect)
		{
			try
			{
				_image.Draw(canvas, dirtyRect);
				Ok = true;
			}
			catch (Exception ex)
			{
				Ok = false;
				Error = ex.GetType().Name + ": " + ex.Message;
				Log("platformimage draw fail " + Error);
			}
		}
	}
}

public static partial class MauiProgram
{
	static bool s_openHarmonyProductSmoke;

	static void ListenForOpenHarmonyProductSmoke()
	{
		// The shell forwards the want's parameters as a JSON object string. The product
		// validation script launches with "--ps mauiProductSmoke 1" (cold start); normal
		// launches keep the Controls TestCases gallery as the root page.
		OpenHarmonyBridge.Activation += activation =>
		{
			try
			{
				using JsonDocument document = JsonDocument.Parse(activation.Parameters);
				if (document.RootElement.ValueKind == JsonValueKind.Object &&
					document.RootElement.TryGetProperty("mauiProductSmoke", out JsonElement value) &&
					value.ValueKind == JsonValueKind.String &&
					value.GetString() == "1")
				{
					s_openHarmonyProductSmoke = true;
				}
			}
			catch (JsonException)
			{
				// Not a JSON parameters object; no smoke request.
			}
		};
	}

	static partial void OverrideMainPage(ref Page mainPage)
	{
		if (!s_openHarmonyProductSmoke)
		{
			return;
		}

		OpenHarmonyBridge.WriteStatus("[PRODUCTSMOKE] want parameter mauiProductSmoke=1; starting product smoke root page");
		mainPage = new OpenHarmonyProductSmokePage();
	}
}
#endif
