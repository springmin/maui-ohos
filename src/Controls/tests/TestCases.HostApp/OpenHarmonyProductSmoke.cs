#if OPENHARMONY
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Text;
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
	const string DistinctPngBase64 = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAwCAYAAABwrHhvAAAAQ0lEQVR42u3OsQ0AMAwCMP5/Ou0PVEoHJ2IFZ5Jp8uABAAAAAAAAlgHl/r1UAQAAAAAAAPgAUFaU+wAAAAAAAAD7gAMYqPHTUQlrRwAAAABJRU5ErkJggg==";
	const string ExifJpegBase64 = "/9j/4QA6RXhpZgAASUkqAAgAAAACABIBAwABAAAABgAAAA4BAgAMAAAAJgAAAAAAAABPcGVuSGFybW9ueSH/4AAQSkZJRgABAQAAAQABAAD/4gHYSUNDX1BST0ZJTEUAAQEAAAHIAAAAAAQwAABtbnRyUkdCIFhZWiAH4AABAAEAAAAAAABhY3NwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAA9tYAAQAAAADTLQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAlkZXNjAAAA8AAAACRyWFlaAAABFAAAABRnWFlaAAABKAAAABRiWFlaAAABPAAAABR3dHB0AAABUAAAABRyVFJDAAABZAAAAChnVFJDAAABZAAAAChiVFJDAAABZAAAAChjcHJ0AAABjAAAADxtbHVjAAAAAAAAAAEAAAAMZW5VUwAAAAgAAAAcAHMAUgBHAEJYWVogAAAAAAAAb6IAADj1AAADkFhZWiAAAAAAAABimQAAt4UAABjaWFlaIAAAAAAAACSgAAAPhAAAts9YWVogAAAAAAAA9tYAAQAAAADTLXBhcmEAAAAAAAQAAAACZmYAAPKnAAANWQAAE9AAAApbAAAAAAAAAABtbHVjAAAAAAAAAAEAAAAMZW5VUwAAACAAAAAcAEcAbwBvAGcAbABlACAASQBuAGMALgAgADIAMAAxADb/2wBDAAMDAgEEBAQEBAQGBAcGAwkGBgYEEQ8IBAwOCRMJCQ0IDQsODBkVFQ0JEg8YGw4RDBYeFg8bDRQbHholJB8cFiT/2wBDAQMDBAMDCQgPFRQLCQwLCwgOFw4IDBwTCxsPEBgcFxkSDw8bERQSFBkbGBgWExcPFw8aGxskGCYeGCIhIyMBHyT/wAARCAADAAIDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAP/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/8QAFAEBAAAAAAAAAAAAAAAAAAAACP/EABQRAQAAAAAAAAAAAAAAAAAAAAD/2gAMAwEAAhEDEQA/AJAGAB7/2Q==";

	readonly Label _status;
	readonly VerticalStackLayout _layout;
	readonly bool _runBenchmark;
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
	public OpenHarmonyProductSmokePage(bool runBenchmark = false)
	{
		_runBenchmark = runBenchmark;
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
		if (_runBenchmark)
		{
			RunPlatformImageBenchmark();
		}
	}

	static void RunPlatformImageBenchmark()
	{
		try
		{
			const int width = 4000;
			const int height = 3000;
			using var seed = new PlatformImage(Convert.FromBase64String(OrangePngBase64), ImageFormat.Png);
			using var generated = seed.Resize(width, height, ResizeMode.Stretch);
			byte[] largePng = SavePng(generated);

			long wsBefore = Environment.WorkingSet;
			long allocBefore = GC.GetAllocatedBytesForCurrentThread();
			var downWatch = Stopwatch.StartNew();
			using var downInput = new PlatformImage(largePng, ImageFormat.Png);
			using var down = downInput.Downsize(1024f, 1024f);
			downWatch.Stop();
			long downAlloc = GC.GetAllocatedBytesForCurrentThread() - allocBefore;

			long allocBeforeResize = GC.GetAllocatedBytesForCurrentThread();
			var resizeWatch = Stopwatch.StartNew();
			using var resizeInput = new PlatformImage(largePng, ImageFormat.Png);
			using var resized = resizeInput.Resize(1920f, 1080f, ResizeMode.Stretch);
			resizeWatch.Stop();
			long resizeAlloc = GC.GetAllocatedBytesForCurrentThread() - allocBeforeResize;

			long allocBeforeSave = GC.GetAllocatedBytesForCurrentThread();
			var saveWatch = Stopwatch.StartNew();
			using var jpegStream = new MemoryStream();
			using var saveInput = new PlatformImage(largePng, ImageFormat.Png);
			saveInput.Save(jpegStream, ImageFormat.Jpeg, 0.8f);
			saveWatch.Stop();
			long saveAlloc = GC.GetAllocatedBytesForCurrentThread() - allocBeforeSave;
			long wsDelta = Environment.WorkingSet - wsBefore;

			using var largeJpegStream = new MemoryStream();
			using (var jpegSeed = new PlatformImage(largePng, ImageFormat.Png))
			{
				jpegSeed.Save(largeJpegStream, ImageFormat.Jpeg, 0.9f);
			}
			byte[] largeJpeg = largeJpegStream.ToArray();
			long jpegAllocBefore = GC.GetAllocatedBytesForCurrentThread();
			var jpegDownWatch = Stopwatch.StartNew();
			using var jpegInput = new PlatformImage(largeJpeg, ImageFormat.Jpeg);
			using var jpegDown = jpegInput.Downsize(1024f, 1024f);
			jpegDownWatch.Stop();
			long jpegDownAlloc = GC.GetAllocatedBytesForCurrentThread() - jpegAllocBefore;
			long jpegPngAllocBefore = GC.GetAllocatedBytesForCurrentThread();
			var jpegPngWatch = Stopwatch.StartNew();
			using var jpegPngStream = new MemoryStream();
			using (var jpegPngInput = new PlatformImage(largeJpeg, ImageFormat.Jpeg))
			{
				jpegPngInput.Save(jpegPngStream, ImageFormat.Png);
			}
			jpegPngWatch.Stop();
			long jpegPngAlloc = GC.GetAllocatedBytesForCurrentThread() - jpegPngAllocBefore;
			byte[] jpegDownPng = jpegPngStream.ToArray();
			if (jpegDownPng.Length < 24 || jpegDownPng[0] != 0x89 || jpegDownPng[1] != 0x50 ||
				ReadBigEndianInt32(jpegDownPng, 16) != width || ReadBigEndianInt32(jpegDownPng, 20) != height)
			{
				throw new InvalidOperationException("large JPEG to PNG conversion produced unexpected output");
			}

			Log($"[PRODUCTBENCH] source={width}x{height} png={largePng.Length} downsize={downWatch.ElapsedMilliseconds}ms alloc={downAlloc} dims={down.Width}x{down.Height} resize={resizeWatch.ElapsedMilliseconds}ms alloc={resizeAlloc} dims={resized.Width}x{resized.Height} saveJpeg={saveWatch.ElapsedMilliseconds}ms alloc={saveAlloc} bytes={jpegStream.Length} jpeg={largeJpeg.Length} jpegDownsize={jpegDownWatch.ElapsedMilliseconds}ms jpegAlloc={jpegDownAlloc} jpegDims={jpegDown.Width}x{jpegDown.Height} jpegPng={jpegPngWatch.ElapsedMilliseconds}ms jpegPngAlloc={jpegPngAlloc} jpegPngBytes={jpegDownPng.Length} wsDelta={wsDelta} overall=ok");
		}
		catch (Exception ex)
		{
			Log("[PRODUCTBENCH] fail " + ex.GetType().Name + ": " + ex.Message);
		}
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

		using var asyncJpegImage = new PlatformImage(asyncJpegBytes, ImageFormat.Jpeg);
		if (asyncJpegImage.Width != 2 || asyncJpegImage.Height != 3)
		{
			throw new InvalidOperationException($"unexpected async jpeg dimensions {asyncJpegImage.Width}x{asyncJpegImage.Height}");
		}

		using var alphaSource = new PlatformImage(Convert.FromBase64String(AlphaPngBase64), ImageFormat.Png);
		using var alphaExact = alphaSource.Resize(2f, 2f, ResizeMode.Stretch);
		byte[] alphaExactPng = SavePng(alphaExact);
		DecodedPng alphaExactPixels = DecodePng(alphaExactPng);
		if (alphaExactPixels.Width != 2 || alphaExactPixels.Height != 2)
		{
			throw new InvalidOperationException($"unexpected alpha exact dimensions {alphaExactPixels.Width}x{alphaExactPixels.Height}");
		}
		AssertPixel(alphaExactPixels, 0, 0, 255, 0, 0, 128, 2, "alpha red");
		AssertPixel(alphaExactPixels, 1, 0, 0, 0, 0, 0, 0, "alpha transparent");
		AssertPixel(alphaExactPixels, 0, 1, 0, 0, 255, 255, 0, "alpha blue");
		AssertPixel(alphaExactPixels, 1, 1, 0, 255, 0, 255, 0, "alpha green");

		DecodedPng downPixels = DecodePng(SavePng(down));
		if (downPixels.Width != 1 || downPixels.Height != 2)
		{
			throw new InvalidOperationException($"unexpected downsize pixel dimensions {downPixels.Width}x{downPixels.Height}");
		}
		AssertPixel(downPixels, 0, 0, 253, 165, 0, 255, 4, "downsize orange top");
		AssertPixel(downPixels, 0, 1, 253, 165, 0, 255, 4, "downsize orange bottom");

		DecodedPng fitPixels = DecodePng(SavePng(fit));
		AssertPixel(fitPixels, 0, 0, 0, 0, 0, 0, 0, "fit corner TL");
		AssertPixel(fitPixels, 3, 0, 0, 0, 0, 0, 0, "fit corner TR");
		AssertPixel(fitPixels, 0, 3, 0, 0, 0, 0, 0, "fit corner BL");
		AssertPixel(fitPixels, 3, 3, 0, 0, 0, 0, 0, "fit corner BR");
		AssertPixel(fitPixels, 1, 1, 253, 165, 0, 255, 4, "fit center");
		AssertPixel(fitPixels, 2, 2, 253, 165, 0, 255, 4, "fit center2");

		DecodedPng bleedPixels = DecodePng(SavePng(bleed));
		AssertPixel(bleedPixels, 0, 0, 253, 165, 0, 255, 4, "bleed corner TL");
		AssertPixel(bleedPixels, 3, 0, 253, 165, 0, 255, 4, "bleed corner TR");
		AssertPixel(bleedPixels, 0, 3, 253, 165, 0, 255, 4, "bleed corner BL");
		AssertPixel(bleedPixels, 3, 3, 253, 165, 0, 255, 4, "bleed corner BR");

		DecodedPng stretchPixels = DecodePng(SavePng(stretched));
		AssertPixel(stretchPixels, 0, 0, 253, 165, 0, 255, 4, "stretch corner TL");
		AssertPixel(stretchPixels, 3, 3, 253, 165, 0, 255, 4, "stretch corner BR");

		DecodedPng convertedPixels = DecodePng(pngAgain);
		if (convertedPixels.Width != 2 || convertedPixels.Height != 3)
		{
			throw new InvalidOperationException($"unexpected converted png pixel dimensions {convertedPixels.Width}x{convertedPixels.Height}");
		}
		AssertPixel(convertedPixels, 0, 0, 253, 165, 0, 255, 24, "jpeg roundtrip orange");

		ValidatePlatformImageFailures(source);
		ValidateExifAndLoadingOptions();
		if (source.Metadata is not null)
		{
			throw new InvalidOperationException("metadata should be null unless PreserveMetadata was requested");
		}
		using var optionsStream = new MemoryStream();
		source.Save(optionsStream, ImageFormat.Png, new ImageSaveOptions { PreserveMetadata = true, Quality = 0.5f });
		if (!optionsStream.ToArray().AsSpan().SequenceEqual(png))
		{
			throw new InvalidOperationException("Save with ImageSaveOptions should preserve the same-format bytes");
		}

		drawImage = fit.Resize(120f, 120f, ResizeMode.Fit);
		details = $"source=2x3 identity=ok down=1x2 noUpscale=2x3 fit=4x4 bleed=4x4 stretch=4x4 jpeg={jpeg.Length} asyncJpeg={asyncJpegBytes.Length} png={pngAgain.Length} alpha=2x2 pixels=ok validation=ok metadata=ok";
		return true;
	}

	static void ValidateExifAndLoadingOptions()
	{
		byte[] exifJpeg = Convert.FromBase64String(ExifJpegBase64);
		var loading = new PlatformImageLoadingService();
		using (Microsoft.Maui.Graphics.IImage normalized = loading.FromStream(new MemoryStream(exifJpeg), new ImageLoadOptions { PreserveMetadata = true }))
		{
			if (normalized.Width != 3 || normalized.Height != 2)
			{
				throw new InvalidOperationException($"EXIF orientation normalization produced {normalized.Width}x{normalized.Height}");
			}
			if (normalized.Metadata is null)
			{
				throw new InvalidOperationException("PreserveMetadata did not capture EXIF metadata");
			}

			using var saved = new MemoryStream();
			normalized.Save(saved, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = true, Quality = 0.9f });
			byte[] savedBytes = saved.ToArray();
			if (FindSequence(savedBytes, Encoding.ASCII.GetBytes("Exif\0\0")) < 0)
			{
				throw new InvalidOperationException("saved JPEG did not embed the preserved EXIF segment");
			}
			using Microsoft.Maui.Graphics.IImage reloaded = loading.FromStream(new MemoryStream(savedBytes), new ImageLoadOptions { PreserveMetadata = true });
			if (reloaded.Width != 3 || reloaded.Height != 2 || reloaded.Metadata is null)
			{
				throw new InvalidOperationException($"preserved metadata JPEG reloaded as {reloaded.Width}x{reloaded.Height} metadata={reloaded.Metadata is not null}");
			}

			using var resizedStream = new MemoryStream();
			using Microsoft.Maui.Graphics.IImage resized = normalized.Resize(6f, 6f, ResizeMode.Stretch);
			resized.Save(resizedStream, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = true, Quality = 0.8f });
			using Microsoft.Maui.Graphics.IImage resizedReloaded = loading.FromStream(new MemoryStream(resizedStream.ToArray()), new ImageLoadOptions { PreserveMetadata = true });
			if (resizedReloaded.Width != 6 || resizedReloaded.Height != 6 || resizedReloaded.Metadata is null)
			{
				throw new InvalidOperationException("metadata did not survive Resize");
			}

			using var stripped = new MemoryStream();
			normalized.Save(stripped, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = false, Quality = 0.9f });
			using Microsoft.Maui.Graphics.IImage strippedReloaded = loading.FromStream(new MemoryStream(stripped.ToArray()), new ImageLoadOptions { PreserveMetadata = true });
			if (strippedReloaded.Metadata is not null)
			{
				throw new InvalidOperationException("PreserveMetadata=false still emitted EXIF metadata");
			}

			using var savedAsync = new MemoryStream();
			normalized.SaveAsync(savedAsync, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = true, Quality = 0.9f }).GetAwaiter().GetResult();
			byte[] savedAsyncBytes = savedAsync.ToArray();
			if (FindSequence(savedAsyncBytes, Encoding.ASCII.GetBytes("Exif\0\0")) < 0)
			{
				throw new InvalidOperationException("async options save did not embed EXIF metadata");
			}
			using Microsoft.Maui.Graphics.IImage reloadedAsync = loading.FromStream(new MemoryStream(savedAsyncBytes), new ImageLoadOptions { PreserveMetadata = true });
			if (reloadedAsync.Width != 3 || reloadedAsync.Height != 2 || reloadedAsync.Metadata is null)
			{
				throw new InvalidOperationException("async options save metadata did not round-trip");
			}
			using var strippedAsync = new MemoryStream();
			normalized.SaveAsync(strippedAsync, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = false, Quality = 0.9f }).GetAwaiter().GetResult();
			using Microsoft.Maui.Graphics.IImage strippedAsyncReloaded = loading.FromStream(new MemoryStream(strippedAsync.ToArray()), new ImageLoadOptions { PreserveMetadata = true });
			if (strippedAsyncReloaded.Metadata is not null)
			{
				throw new InvalidOperationException("async PreserveMetadata=false still emitted EXIF metadata");
			}
		}

		using (Microsoft.Maui.Graphics.IImage raw = loading.FromStream(new MemoryStream(exifJpeg), new ImageLoadOptions { DisableRotationNormalization = true, PreserveMetadata = true }))
		{
			if (raw.Width != 2 || raw.Height != 3 || raw.Metadata is null)
			{
				throw new InvalidOperationException($"DisableRotationNormalization produced {raw.Width}x{raw.Height} metadata={raw.Metadata is not null}");
			}
			using var savedRaw = new MemoryStream();
			raw.Save(savedRaw, ImageFormat.Jpeg, new ImageSaveOptions { PreserveMetadata = true, Quality = 0.9f });
			using Microsoft.Maui.Graphics.IImage reloadedRaw = loading.FromStream(new MemoryStream(savedRaw.ToArray()), new ImageLoadOptions { DisableRotationNormalization = true, PreserveMetadata = true });
			if (reloadedRaw.Width != 2 || reloadedRaw.Height != 3 || reloadedRaw.Metadata is null)
			{
				throw new InvalidOperationException("raw-orientation metadata did not round-trip");
			}
			using Microsoft.Maui.Graphics.IImage normalizedAgain = loading.FromStream(new MemoryStream(savedRaw.ToArray()), new ImageLoadOptions());
			if (normalizedAgain.Width != 3 || normalizedAgain.Height != 2)
			{
				throw new InvalidOperationException("preserved EXIF orientation was not applied on reload");
			}
		}

		using (Microsoft.Maui.Graphics.IImage plain = loading.FromStream(new MemoryStream(exifJpeg), ImageFormat.Jpeg))
		{
			if (plain.Width != 3 || plain.Height != 2)
			{
				throw new InvalidOperationException($"plain loading service did not normalize orientation: {plain.Width}x{plain.Height}");
			}
			if (plain.Metadata is not null)
			{
				throw new InvalidOperationException("plain loading service unexpectedly captured metadata");
			}
		}

		ValidateExifOrientationFixtures(loading);
		ExpectThrows<ArgumentNullException>(() => loading.FromStream(null, new ImageLoadOptions()), "loading options null stream");
		ExpectThrows<ArgumentException>(() => loading.FromStream(new MemoryStream(new byte[] { 1, 2, 3, 4 }), new ImageLoadOptions()), "loading options invalid bytes");
	}

	static void ValidateExifOrientationFixtures(PlatformImageLoadingService loading)
	{
		using var distinctSource = new PlatformImage(Convert.FromBase64String(DistinctPngBase64), ImageFormat.Png);
		using var baseJpegStream = new MemoryStream();
		distinctSource.Save(baseJpegStream, ImageFormat.Jpeg, 1f);
		byte[] baseJpeg = baseJpegStream.ToArray();
		byte[] exifJpeg = Convert.FromBase64String(ExifJpegBase64);
		byte[] exifSegment = ExtractExifSegment(exifJpeg);
		byte[] exifHeader = Encoding.ASCII.GetBytes("Exif\0\0");
		if (FindSequence(baseJpeg, exifHeader) >= 0)
		{
			throw new InvalidOperationException("base JPEG unexpectedly already contains EXIF");
		}

		(int R, int G, int B)[] colors =
		{
			(255, 0, 0),
			(0, 255, 0),
			(0, 0, 255),
			(255, 255, 0),
			(0, 255, 255),
			(255, 0, 255),
		};
		int[][] expectedOrders =
		{
			new[] { 0, 1, 2, 3, 4, 5 },
			new[] { 1, 0, 3, 2, 5, 4 },
			new[] { 5, 4, 3, 2, 1, 0 },
			new[] { 4, 5, 2, 3, 0, 1 },
			new[] { 0, 2, 4, 1, 3, 5 },
			new[] { 4, 2, 0, 5, 3, 1 },
			new[] { 5, 3, 1, 4, 2, 0 },
			new[] { 1, 3, 5, 0, 2, 4 },
		};

		using var distinctDown = distinctSource.Resize(16f, 24f, ResizeMode.Stretch);
		DecodedPng distinctDownPixels = DecodePng(SavePng(distinctDown));
		if (distinctDownPixels.Width != 16 || distinctDownPixels.Height != 24)
		{
			throw new InvalidOperationException($"distinct aspect-preserving resize produced {distinctDownPixels.Width}x{distinctDownPixels.Height}");
		}
		for (int blockRow = 0; blockRow < 3; blockRow++)
		{
			for (int blockCol = 0; blockCol < 2; blockCol++)
			{
				int expected = blockRow * 2 + blockCol;
				int px = blockCol * 8 + 4;
				int py = blockRow * 8 + 4;
				int index = (py * distinctDownPixels.Width + px) * 4;
				int r = distinctDownPixels.Rgba[index];
				int g = distinctDownPixels.Rgba[index + 1];
				int b = distinctDownPixels.Rgba[index + 2];
				int best = -1;
				long bestDistance = long.MaxValue;
				for (int c = 0; c < colors.Length; c++)
				{
					long dr = r - colors[c].R;
					long dg = g - colors[c].G;
					long db = b - colors[c].B;
					long distance = dr * dr + dg * dg + db * db;
					if (distance < bestDistance)
					{
						bestDistance = distance;
						best = c;
					}
				}
				if (best != expected)
				{
					throw new InvalidOperationException($"distinct downsize block ({blockCol},{blockRow}) expected {expected} got {best} rgb=({r},{g},{b})");
				}
			}
		}

		for (int orientation = 1; orientation <= 8; orientation++)
		{
			byte[] jpeg = PrependExifSegment(baseJpeg, WithExifOrientation(exifSegment, orientation));
			using Microsoft.Maui.Graphics.IImage normalized = loading.FromStream(new MemoryStream(jpeg), new ImageLoadOptions { PreserveMetadata = true });
			int outWidth = orientation >= 5 ? 48 : 32;
			int outHeight = orientation >= 5 ? 32 : 48;
			if (normalized.Width != outWidth || normalized.Height != outHeight || normalized.Metadata is null)
			{
				throw new InvalidOperationException($"orientation {orientation} produced {normalized.Width}x{normalized.Height} metadata={normalized.Metadata is not null}");
			}
			DecodedPng decoded = DecodePng(SavePng(normalized));
			if (decoded.Width != outWidth || decoded.Height != outHeight)
			{
				throw new InvalidOperationException($"orientation {orientation} PNG probe produced {decoded.Width}x{decoded.Height}");
			}

			int cols = orientation >= 5 ? 3 : 2;
			int rows = orientation >= 5 ? 2 : 3;
			int blockWidth = outWidth / cols;
			int blockHeight = outHeight / rows;
			int[] order = expectedOrders[orientation - 1];
			for (int row = 0; row < rows; row++)
			{
				for (int col = 0; col < cols; col++)
				{
					int x = col * blockWidth + blockWidth / 2;
					int y = row * blockHeight + blockHeight / 2;
					int index = (y * decoded.Width + x) * 4;
					int r = decoded.Rgba[index];
					int g = decoded.Rgba[index + 1];
					int b = decoded.Rgba[index + 2];
					int best = -1;
					long bestDistance = long.MaxValue;
					for (int c = 0; c < colors.Length; c++)
					{
						long dr = r - colors[c].R;
						long dg = g - colors[c].G;
						long db = b - colors[c].B;
						long distance = dr * dr + dg * dg + db * db;
						if (distance < bestDistance)
						{
							bestDistance = distance;
							best = c;
						}
					}
					int expected = order[row * cols + col];
					if (best != expected || bestDistance > 90L * 90L * 3L)
					{
						throw new InvalidOperationException($"orientation {orientation} block ({col},{row}) expected color {expected} got {best} rgb=({r},{g},{b})");
					}
				}
			}
		}
	}

	static byte[] ExtractExifSegment(byte[] jpeg)
	{
		int exif = FindSequence(jpeg, Encoding.ASCII.GetBytes("Exif\0\0"));
		if (exif < 4)
		{
			throw new InvalidOperationException("fixture has no EXIF APP1 segment");
		}
		int segmentStart = exif - 4;
		int length = (jpeg[exif - 2] << 8) | jpeg[exif - 1];
		int total = 2 + length;
		if (total < 4 || segmentStart + total > jpeg.Length)
		{
			throw new InvalidOperationException("fixture EXIF APP1 segment is truncated");
		}
		byte[] segment = new byte[total];
		Buffer.BlockCopy(jpeg, segmentStart, segment, 0, total);
		return segment;
	}

	static byte[] WithExifOrientation(byte[] segment, int orientation)
	{
		byte[] copy = (byte[])segment.Clone();
		int exif = FindSequence(copy, Encoding.ASCII.GetBytes("Exif\0\0"));
		int tiff = exif + 6;
		bool littleEndian = copy[tiff] == (byte)'I';
		ushort Read16(int offset) => littleEndian
			? (ushort)(copy[offset] | (copy[offset + 1] << 8))
			: (ushort)((copy[offset] << 8) | copy[offset + 1]);
		uint Read32(int offset) => littleEndian
			? (uint)(copy[offset] | (copy[offset + 1] << 8) | (copy[offset + 2] << 16) | (copy[offset + 3] << 24))
			: (uint)((copy[offset] << 24) | (copy[offset + 1] << 16) | (copy[offset + 2] << 8) | copy[offset + 3]);

		int ifd = tiff + (int)Read32(tiff + 4);
		int count = Read16(ifd);
		for (int i = 0; i < count; i++)
		{
			int entry = ifd + 2 + i * 12;
			if (Read16(entry) != 0x0112)
			{
				continue;
			}
			if (littleEndian)
			{
				copy[entry + 8] = (byte)orientation;
				copy[entry + 9] = 0;
			}
			else
			{
				copy[entry + 8] = 0;
				copy[entry + 9] = (byte)orientation;
			}
			return copy;
		}
		throw new InvalidOperationException("fixture EXIF has no Orientation entry");
	}

	static byte[] PrependExifSegment(byte[] jpeg, byte[] segment)
	{
		using var output = new MemoryStream(jpeg.Length + segment.Length);
		output.Write(jpeg, 0, 2);
		output.Write(segment, 0, segment.Length);
		output.Write(jpeg, 2, jpeg.Length - 2);
		return output.ToArray();
	}

	static int FindSequence(byte[] data, byte[] needle)
	{
		for (int i = 0; i <= data.Length - needle.Length; i++)
		{
			bool match = true;
			for (int j = 0; j < needle.Length; j++)
			{
				if (data[i + j] != needle[j])
				{
					match = false;
					break;
				}
			}
			if (match)
			{
				return i;
			}
		}
		return -1;
	}

	static void ValidatePlatformImageFailures(Microsoft.Maui.Graphics.IImage source)
	{
		ExpectThrows<ArgumentNullException>(() => new PlatformImage((byte[])null), "null bytes");
		ExpectThrows<ArgumentException>(() => new PlatformImage(Array.Empty<byte>()), "empty bytes");
		ExpectThrows<ArgumentException>(() => new PlatformImage(new byte[] { 1, 2, 3 }, ImageFormat.Png), "invalid png header");
		ExpectThrows<ArgumentException>(() => new PlatformImage(new byte[] { 1, 2, 3, 4 }, ImageFormat.Jpeg), "invalid jpeg header");
		ExpectThrows<NotSupportedException>(() => new PlatformImage(SavePng(source), ImageFormat.Gif), "unsupported gif ctor");
		ExpectThrows<NotSupportedException>(() => new PlatformImage(SavePng(source), ImageFormat.Bmp), "unsupported bmp ctor");
		using var stream = new MemoryStream();
		ExpectThrows<NotSupportedException>(() => source.Save(stream, ImageFormat.Gif), "unsupported gif save");
		ExpectThrows<NotSupportedException>(() => source.Save(stream, ImageFormat.Tiff), "unsupported tiff save");
		ExpectThrows<NotSupportedException>(() => source.Save(stream, ImageFormat.Bmp), "unsupported bmp save");
		ExpectThrows<ArgumentNullException>(() => source.Save(null), "null save stream");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Save(stream, ImageFormat.Png, 1.01f), "bad save quality");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Save(stream, ImageFormat.Jpeg, -0.01f), "bad jpeg quality");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.SaveAsync(stream, ImageFormat.Jpeg, 2f).GetAwaiter().GetResult(), "bad async quality");
		ExpectThrows<ArgumentNullException>(() => source.SaveAsync(null, ImageFormat.Jpeg).GetAwaiter().GetResult(), "null async stream");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Resize(0f, 2f), "zero resize width");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Resize(2f, float.NaN), "nan resize height");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Resize(float.PositiveInfinity, 3f), "infinite resize width");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Downsize(float.NaN), "nan downsize");
		ExpectThrows<ArgumentOutOfRangeException>(() => source.Downsize(2f, float.PositiveInfinity), "infinite downsize");
	}

	static void ExpectThrows<T>(Action action, string label)
		where T : Exception
	{
		try
		{
			action();
		}
		catch (T)
		{
			return;
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException($"{label}: expected {typeof(T).Name}, got {ex.GetType().Name}: {ex.Message}");
		}

		throw new InvalidOperationException($"{label}: expected {typeof(T).Name}, no exception was thrown");
	}

	static byte[] SavePng(Microsoft.Maui.Graphics.IImage image)
	{
		using var stream = new MemoryStream();
		image.Save(stream, ImageFormat.Png);
		return stream.ToArray();
	}

	static void AssertPixel(DecodedPng image, int x, int y, int r, int g, int b, int a, int tolerance, string label)
	{
		int index = (y * image.Width + x) * 4;
		if (index < 0 || index + 3 >= image.Rgba.Length)
		{
			throw new InvalidOperationException($"{label}: pixel ({x},{y}) is outside {image.Width}x{image.Height}");
		}

		int dr = Math.Abs(image.Rgba[index] - r);
		int dg = Math.Abs(image.Rgba[index + 1] - g);
		int db = Math.Abs(image.Rgba[index + 2] - b);
		int da = Math.Abs(image.Rgba[index + 3] - a);
		if (dr > tolerance || dg > tolerance || db > tolerance || da > tolerance)
		{
			throw new InvalidOperationException(
				$"{label}: pixel ({x},{y}) expected ({r},{g},{b},{a}) got ({image.Rgba[index]},{image.Rgba[index + 1]},{image.Rgba[index + 2]},{image.Rgba[index + 3]}) tolerance={tolerance}");
		}
	}

	readonly record struct DecodedPng(int Width, int Height, byte[] Rgba);

	static DecodedPng DecodePng(byte[] png)
	{
		ReadOnlySpan<byte> signature = stackalloc byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
		if (png is null || png.Length < 33 || !png.AsSpan(0, 8).SequenceEqual(signature))
		{
			throw new InvalidOperationException("PNG pixel probe: invalid signature");
		}

		int pos = 8;
		int width = 0;
		int height = 0;
		int bitDepth = 0;
		int colorType = 0;
		int interlace = 0;
		using var idat = new MemoryStream();
		while (pos + 12 <= png.Length)
		{
			int length = ReadBigEndianInt32(png, pos);
			pos += 4;
			string type = Encoding.ASCII.GetString(png, pos, 4);
			pos += 4;
			if (length < 0 || pos + length + 4 > png.Length)
			{
				throw new InvalidOperationException($"PNG pixel probe: truncated {type} chunk");
			}

			if (type == "IHDR")
			{
				if (length < 13)
				{
					throw new InvalidOperationException("PNG pixel probe: short IHDR");
				}
				width = ReadBigEndianInt32(png, pos);
				height = ReadBigEndianInt32(png, pos + 4);
				bitDepth = png[pos + 8];
				colorType = png[pos + 9];
				interlace = png[pos + 12];
			}
			else if (type == "IDAT")
			{
				idat.Write(png, pos, length);
			}
			else if (type == "IEND")
			{
				break;
			}

			pos += length + 4;
		}

		if (width <= 0 || height <= 0 || bitDepth != 8 || interlace != 0 || (colorType != 6 && colorType != 2))
		{
			throw new InvalidOperationException(
				$"PNG pixel probe: unsupported PNG {width}x{height} bitDepth={bitDepth} colorType={colorType} interlace={interlace}");
		}

		int channels = colorType == 6 ? 4 : 3;
		int stride = checked(width * channels);
		byte[] raw = new byte[checked(height * (stride + 1))];
		using (var zlib = new ZLibStream(new MemoryStream(idat.ToArray()), CompressionMode.Decompress))
		{
			int read = 0;
			while (read < raw.Length)
			{
				int count = zlib.Read(raw, read, raw.Length - read);
				if (count <= 0)
				{
					break;
				}
				read += count;
			}
			if (read != raw.Length)
			{
				throw new InvalidOperationException($"PNG pixel probe: decompressed {read}/{raw.Length} bytes");
			}
		}

		byte[] rgba = new byte[checked(width * height * 4)];
		byte[] previous = new byte[stride];
		byte[] current = new byte[stride];
		int rawPos = 0;
		for (int y = 0; y < height; y++)
		{
			int filter = raw[rawPos++];
			for (int x = 0; x < stride; x++)
			{
				int value = raw[rawPos++];
				int left = x >= channels ? current[x - channels] : 0;
				int up = previous[x];
				int upLeft = x >= channels ? previous[x - channels] : 0;
				value = filter switch
				{
					0 => value,
					1 => value + left,
					2 => value + up,
					3 => value + ((left + up) >> 1),
					4 => value + Paeth(left, up, upLeft),
					_ => throw new InvalidOperationException($"PNG pixel probe: unsupported filter {filter}")
				};
				current[x] = (byte)(value & 0xFF);
			}

			int dstRow = y * width * 4;
			for (int x = 0; x < width; x++)
			{
				int src = x * channels;
				int dst = dstRow + x * 4;
				rgba[dst] = current[src];
				rgba[dst + 1] = current[src + 1];
				rgba[dst + 2] = current[src + 2];
				rgba[dst + 3] = channels == 4 ? current[src + 3] : (byte)255;
			}

			(previous, current) = (current, previous);
		}

		return new DecodedPng(width, height, rgba);
	}

	static int ReadBigEndianInt32(byte[] data, int offset) =>
		(data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];

	static int Paeth(int a, int b, int c)
	{
		int p = a + b - c;
		int pa = Math.Abs(p - a);
		int pb = Math.Abs(p - b);
		int pc = Math.Abs(p - c);
		return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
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
	static bool s_openHarmonyProductBench;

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
				if (document.RootElement.ValueKind == JsonValueKind.Object)
				{
					if (document.RootElement.TryGetProperty("mauiProductSmoke", out JsonElement value) &&
						value.ValueKind == JsonValueKind.String &&
						value.GetString() == "1")
					{
						s_openHarmonyProductSmoke = true;
					}
					if (document.RootElement.TryGetProperty("mauiProductBench", out JsonElement bench) &&
						bench.ValueKind == JsonValueKind.String &&
						bench.GetString() == "1")
					{
						s_openHarmonyProductBench = true;
					}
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
		if (!s_openHarmonyProductSmoke && !s_openHarmonyProductBench)
		{
			return;
		}

		OpenHarmonyBridge.WriteStatus("[PRODUCTSMOKE] want parameter mauiProductSmoke=1; starting product smoke root page");
		mainPage = new OpenHarmonyProductSmokePage(s_openHarmonyProductBench);
	}
}
#endif
