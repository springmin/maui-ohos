#if OPENHARMONY
#nullable enable
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Maui.Graphics.Platform
{
	public partial class PlatformImage
	{
		// OpenHarmony product implementation backed by ImageKit (ImageSourceNative decode,
		// PixelmapNative raw pixels, ImagePackerNative encode). All entry points used here are
		// API 12+, so the same code works on every supported API band (20+).
		private const string ImageSourceLibrary = "libimage_source.so";
		private const string PixelmapLibrary = "libpixelmap.so";
		private const string ImagePackerLibrary = "libimage_packer.so";
		private const int PixelFormatRgba8888 = 3;
		private const int PixelFormatBgra8888 = 4;
		private const int PixelFormatRgb888 = 5;
		private const int PixelFormatRgb565 = 2;
		private const int AlphaTypeUnpremultiplied = 3;

		private OpenHarmonyImageMetadata? _metadata;

		private static partial class OpenHarmonyImageNative
		{
			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_ImageSourceNative_CreateFromData")]
			internal static safe partial int ImageSourceCreateFromData(IntPtr data, nuint dataSize, out IntPtr source);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_ImageSourceNative_CreatePixelmap")]
			internal static safe partial int ImageSourceCreatePixelmap(IntPtr source, IntPtr options, out IntPtr pixelmap);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_ImageSourceNative_Release")]
			internal static safe partial int ImageSourceRelease(IntPtr source);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_DecodingOptions_Create")]
			internal static safe partial int DecodingOptionsCreate(out IntPtr options);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_DecodingOptions_SetPixelFormat")]
			internal static safe partial int DecodingOptionsSetPixelFormat(IntPtr options, int pixelFormat);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_DecodingOptions_SetDesiredSize")]
			internal static safe partial int DecodingOptionsSetDesiredSize(IntPtr options, ref ImageSize desiredSize);

			[LibraryImport(ImageSourceLibrary, EntryPoint = "OH_DecodingOptions_Release")]
			internal static safe partial int DecodingOptionsRelease(IntPtr options);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_Create")]
			internal static safe partial int PixelmapImageInfoCreate(out IntPtr info);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_GetWidth")]
			internal static safe partial int PixelmapImageInfoGetWidth(IntPtr info, out uint width);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_GetHeight")]
			internal static safe partial int PixelmapImageInfoGetHeight(IntPtr info, out uint height);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_GetRowStride")]
			internal static safe partial int PixelmapImageInfoGetRowStride(IntPtr info, out uint rowStride);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_GetPixelFormat")]
			internal static safe partial int PixelmapImageInfoGetPixelFormat(IntPtr info, out int pixelFormat);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_GetAlphaType")]
			internal static safe partial int PixelmapImageInfoGetAlphaType(IntPtr info, out int alphaType);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapImageInfo_Release")]
			internal static safe partial int PixelmapImageInfoRelease(IntPtr info);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapNative_GetImageInfo")]
			internal static safe partial int PixelmapNativeGetImageInfo(IntPtr pixelmap, IntPtr info);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapNative_ReadPixels")]
			internal static safe partial int PixelmapNativeReadPixels(IntPtr pixelmap, IntPtr destination, IntPtr bufferSize);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapNative_CreatePixelmap")]
			internal static safe partial int PixelmapNativeCreatePixelmap(IntPtr data, nuint dataLength, IntPtr options, out IntPtr pixelmap);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapNative_Release")]
			internal static safe partial int PixelmapNativeRelease(IntPtr pixelmap);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_Create")]
			internal static safe partial int PixelmapInitializationOptionsCreate(out IntPtr options);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_SetWidth")]
			internal static safe partial int PixelmapInitializationOptionsSetWidth(IntPtr options, uint width);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_SetHeight")]
			internal static safe partial int PixelmapInitializationOptionsSetHeight(IntPtr options, uint height);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_SetRowStride")]
			internal static safe partial int PixelmapInitializationOptionsSetRowStride(IntPtr options, uint rowStride);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_SetPixelFormat")]
			internal static safe partial int PixelmapInitializationOptionsSetPixelFormat(IntPtr options, int pixelFormat);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_SetAlphaType")]
			internal static safe partial int PixelmapInitializationOptionsSetAlphaType(IntPtr options, int alphaType);

			[LibraryImport(PixelmapLibrary, EntryPoint = "OH_PixelmapInitializationOptions_Release")]
			internal static safe partial int PixelmapInitializationOptionsRelease(IntPtr options);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_ImagePackerNative_Create")]
			internal static safe partial int ImagePackerCreate(out IntPtr packer);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_ImagePackerNative_PackToDataFromPixelmap")]
			internal static safe partial int ImagePackerPackToDataFromPixelmap(IntPtr packer, IntPtr options, IntPtr pixelmap, IntPtr outData, IntPtr size);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_ImagePackerNative_Release")]
			internal static safe partial int ImagePackerRelease(IntPtr packer);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_PackingOptions_Create")]
			internal static safe partial int PackingOptionsCreate(out IntPtr options);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_PackingOptions_SetMimeType")]
			internal static safe partial int PackingOptionsSetMimeType(IntPtr options, IntPtr mimeType);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_PackingOptions_SetQuality")]
			internal static safe partial int PackingOptionsSetQuality(IntPtr options, uint quality);

			[LibraryImport(ImagePackerLibrary, EntryPoint = "OH_PackingOptions_Release")]
			internal static safe partial int PackingOptionsRelease(IntPtr options);
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct NativeImageMimeType
		{
			public IntPtr Data;
			public nuint Size;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct ImageSize
		{
			public uint Width;
			public uint Height;
		}

		internal PlatformImage(byte[] bytes, ImageFormat originalFormat, OpenHarmonyImageMetadata? metadata)
			: this(bytes, originalFormat)
		{
			_metadata = metadata;
		}

		private sealed class OpenHarmonyBitmap
		{
			public OpenHarmonyBitmap(int width, int height, byte[] rgba)
			{
				Width = width;
				Height = height;
				Rgba = rgba;
			}

			public int Width { get; }
			public int Height { get; }
			public byte[] Rgba { get; }
		}

		private IImage DownsizeOpenHarmony(float maxWidth, float maxHeight, bool disposeOriginal)
		{
			if (float.IsNaN(maxWidth) || float.IsInfinity(maxWidth))
				throw new ArgumentOutOfRangeException(nameof(maxWidth), "maxWidth must be a finite value");
			if (float.IsNaN(maxHeight) || float.IsInfinity(maxHeight))
				throw new ArgumentOutOfRangeException(nameof(maxHeight), "maxHeight must be a finite value");
			if (maxWidth <= 0 || maxHeight <= 0 || _width <= 0 || _height <= 0)
			{
				return this;
			}

			if (_width <= maxWidth && _height <= maxHeight)
			{
				return this;
			}

			float factor = Math.Min(maxWidth / (float)_width, maxHeight / (float)_height);
			int targetWidth = Math.Max(1, (int)Math.Round(factor * _width));
			int targetHeight = Math.Max(1, (int)Math.Round(factor * _height));

			IImage result = ResizeInternal(targetWidth, targetHeight, ResizeMode.Stretch);
			if (disposeOriginal)
			{
				Dispose();
			}
			return result;
		}

		private IImage ResizeOpenHarmony(float width, float height, ResizeMode resizeMode, bool disposeOriginal)
		{
			if (float.IsNaN(width) || float.IsInfinity(width) || float.IsNaN(height) || float.IsInfinity(height) ||
				width < 1 || height < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(width), "width and height must be positive finite values");
			}

			int targetWidth = (int)Math.Round(width);
			int targetHeight = (int)Math.Round(height);
			if (targetWidth < 1)
			{
				targetWidth = 1;
			}
			if (targetHeight < 1)
			{
				targetHeight = 1;
			}

			IImage result = ResizeInternal(targetWidth, targetHeight, resizeMode);
			if (disposeOriginal)
			{
				Dispose();
			}
			return result;
		}

		private IImage ResizeInternal(int targetWidth, int targetHeight, ResizeMode resizeMode)
		{
			// Aspect-preserving Stretch (including Downsize) can stay in ImageKit end-to-end:
			// decode directly at the target size and pack the native PixelMap to PNG without a
			// managed ReadPixels round trip. Fit/Bleed, aspect-changing Stretch and upscales keep
			// the managed resampler path so their pixel mapping is unchanged.
			if (resizeMode == ResizeMode.Stretch &&
				(long)targetWidth * targetHeight <= (long)_width * _height &&
				(long)_width * targetHeight == (long)_height * targetWidth)
			{
				try
				{
					byte[] scaled = EncodeOpenHarmonyFromImageBytes(ImageFormat.Png, 1f, targetWidth, targetHeight);
					var scaledImage = new PlatformImage(scaled, ImageFormat.Png, _metadata);
					if (scaledImage.Width == targetWidth && scaledImage.Height == targetHeight)
					{
						return scaledImage;
					}
					scaledImage.Dispose();
				}
				catch (PlatformNotSupportedException)
				{
					// Fall back to the managed path for any ImageKit scaling limitation.
				}
			}

			(int decodeWidth, int decodeHeight) = ComputeDecodeSize(_width, _height, targetWidth, targetHeight, resizeMode);
			OpenHarmonyBitmap source = DecodeOpenHarmony(_bytes, decodeWidth, decodeHeight);
			byte[] pixels = resizeMode == ResizeMode.Stretch && source.Width == targetWidth && source.Height == targetHeight
				? source.Rgba
				: ResampleRgba(source.Rgba, source.Width, source.Height, targetWidth, targetHeight, resizeMode);
			byte[] encoded = EncodeOpenHarmony(pixels, targetWidth, targetHeight, ImageFormat.Png, 1f);
			return new PlatformImage(encoded, ImageFormat.Png, _metadata);
		}

		private void SaveOpenHarmony(Stream stream, ImageFormat format, float quality)
		{
			if (format != ImageFormat.Png && format != ImageFormat.Jpeg)
			{
				throw new NotSupportedException($"Image format {format} is not supported on OpenHarmony.");
			}

			byte[] encoded = EncodeOpenHarmonyFromImageBytes(format, quality);
			stream.Write(encoded, 0, encoded.Length);
		}

		private static IImage FromStreamOpenHarmony(Stream stream, ImageFormat formatHint)
			=> FromStreamOpenHarmonyCore(stream, formatHint, new ImageLoadOptions());

		public static IImage FromStream(Stream stream, ImageLoadOptions? options)
		{
			options ??= new ImageLoadOptions();
			return FromStreamOpenHarmonyCore(stream, null, options);
		}

		private static IImage FromStreamOpenHarmonyCore(Stream stream, ImageFormat? formatHint, ImageLoadOptions options)
		{
			ArgumentNullException.ThrowIfNull(stream);
			byte[] bytes;
			using (var memoryStream = new MemoryStream())
			{
				using (stream)
				{
					stream.CopyTo(memoryStream);
				}
				bytes = memoryStream.ToArray();
			}

			ImageFormat format = formatHint ?? DetectImageFormat(bytes, nameof(stream));
			if (format != ImageFormat.Png && format != ImageFormat.Jpeg)
			{
				throw new NotSupportedException($"Image format {format} is not supported on OpenHarmony.");
			}

			OpenHarmonyImageMetadata? metadata = null;
			int orientation = 1;
			if (format == ImageFormat.Jpeg)
			{
				orientation = GetExifOrientation(bytes);
				if (options.PreserveMetadata && TryExtractExif(bytes, out byte[] exifPayload))
				{
					metadata = new OpenHarmonyImageMetadata(exifPayload, orientation);
				}
			}

			if (!options.DisableRotationNormalization && orientation != 1)
			{
				OpenHarmonyBitmap source = DecodeOpenHarmony(bytes);
				(byte[] pixels, int width, int height) = ApplyExifOrientation(source.Rgba, source.Width, source.Height, orientation);
				byte[] normalized = EncodeOpenHarmony(pixels, width, height, ImageFormat.Png, 1f);
				if (metadata is not null)
				{
					// Pixels are upright now; saved metadata must report orientation 1.
					metadata = metadata.WithOrientation(1);
				}
				return new PlatformImage(normalized, ImageFormat.Png, metadata);
			}

			return new PlatformImage(bytes, format, metadata);
		}

		private static ImageFormat DetectImageFormat(byte[] bytes, string parameterName)
		{
			if (bytes is not null && bytes.Length >= 8 &&
				bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
				bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
			{
				return ImageFormat.Png;
			}
			if (bytes is not null && bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xD8)
			{
				return ImageFormat.Jpeg;
			}
			throw new ArgumentException("The stream does not contain a supported PNG or JPEG image.", parameterName);
		}

		private void SaveWithMetadataOpenHarmony(Stream stream, float quality, OpenHarmonyImageMetadata metadata)
		{
			byte[] encoded = EncodeOpenHarmonyFromImageBytes(ImageFormat.Jpeg, quality);
			byte[] exifPayload = metadata.GetExifPayloadForSave();
			if (exifPayload.Length > 0 && TryInjectExif(encoded, exifPayload, out byte[] withMetadata))
			{
				encoded = withMetadata;
			}
			stream.Write(encoded, 0, encoded.Length);
		}

		private void DrawOpenHarmony(ICanvas canvas, RectF dirtyRect)
		{
			if (canvas is null)
			{
				return;
			}

			canvas.DrawImage(this, dirtyRect.Left, dirtyRect.Top, dirtyRect.Width, dirtyRect.Height);
		}

		private static OpenHarmonyBitmap DecodeOpenHarmony(byte[] bytes, int desiredWidth = 0, int desiredHeight = 0)
		{
			if (bytes is null || bytes.Length == 0)
			{
				throw new ArgumentException("Image data is empty.", nameof(bytes));
			}

			IntPtr source = IntPtr.Zero;
			IntPtr options = IntPtr.Zero;
			IntPtr pixelmap = IntPtr.Zero;
			IntPtr info = IntPtr.Zero;
			try
			{
				int rc;
				unsafe
				{
					fixed (byte* dataPtr = bytes)
					{
						rc = OpenHarmonyImageNative.ImageSourceCreateFromData((IntPtr)dataPtr, (nuint)bytes.Length, out source);
					}
				}
				if (rc != 0 || source == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony image decode failed to open the source (rc={rc}).");
				}

				if (OpenHarmonyImageNative.DecodingOptionsCreate(out options) == 0 && options != IntPtr.Zero)
				{
					// Request RGBA_8888 so the pixel buffer layout is stable across decoders.
					_ = OpenHarmonyImageNative.DecodingOptionsSetPixelFormat(options, PixelFormatRgba8888);
					if (desiredWidth > 0 && desiredHeight > 0)
					{
						ImageSize desired = new ImageSize { Width = (uint)desiredWidth, Height = (uint)desiredHeight };
						_ = OpenHarmonyImageNative.DecodingOptionsSetDesiredSize(options, ref desired);
					}
				}

				rc = OpenHarmonyImageNative.ImageSourceCreatePixelmap(source, options, out pixelmap);
				if (rc != 0 || pixelmap == IntPtr.Zero)
				{
					if (options != IntPtr.Zero)
					{
						OpenHarmonyImageNative.DecodingOptionsRelease(options);
						options = IntPtr.Zero;
					}
					rc = OpenHarmonyImageNative.ImageSourceCreatePixelmap(source, IntPtr.Zero, out pixelmap);
				}
				if (rc != 0 || pixelmap == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony image decode failed to create a pixelmap (rc={rc}).");
				}

				rc = OpenHarmonyImageNative.PixelmapImageInfoCreate(out info);
				if (rc != 0 || info == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony pixelmap info create failed (rc={rc}).");
				}
				rc = OpenHarmonyImageNative.PixelmapNativeGetImageInfo(pixelmap, info);
				if (rc != 0)
				{
					throw new PlatformNotSupportedException($"OpenHarmony pixelmap info query failed (rc={rc}).");
				}

				_ = OpenHarmonyImageNative.PixelmapImageInfoGetWidth(info, out uint width);
				_ = OpenHarmonyImageNative.PixelmapImageInfoGetHeight(info, out uint height);
				_ = OpenHarmonyImageNative.PixelmapImageInfoGetRowStride(info, out uint rowStride);
				_ = OpenHarmonyImageNative.PixelmapImageInfoGetPixelFormat(info, out int pixelFormat);
				_ = OpenHarmonyImageNative.PixelmapImageInfoGetAlphaType(info, out int alphaType);

				if (width == 0 || height == 0)
				{
					throw new PlatformNotSupportedException("OpenHarmony image decode returned an empty image.");
				}

				int bytesPerPixel = pixelFormat switch
				{
					PixelFormatRgba8888 or PixelFormatBgra8888 => 4,
					PixelFormatRgb888 => 3,
					PixelFormatRgb565 => 2,
					_ => throw new PlatformNotSupportedException($"Unsupported OpenHarmony pixel format {pixelFormat}.")
				};
				int effectiveStride = rowStride > 0 ? (int)rowStride : checked((int)width * bytesPerPixel);
				if (effectiveStride < (int)width * bytesPerPixel)
				{
					effectiveStride = checked((int)width * bytesPerPixel);
				}
				int sourceLength = checked(effectiveStride * (int)height);
				int rgbaLength = checked((int)width * (int)height * 4);
				byte[] rgba;
				if (pixelFormat == PixelFormatRgba8888 && effectiveStride == checked((int)width * 4))
				{
					// The common RGBA_8888 stride matches tightly packed output; read straight
					// into the final buffer and unpremultiply in place to avoid a second 4-byte
					// pixel copy (48 MB at 12 MP).
					rgba = new byte[rgbaLength];
					unsafe
					{
						fixed (byte* destPtr = rgba)
						{
							nuint bufferSize = (nuint)rgba.Length;
							rc = OpenHarmonyImageNative.PixelmapNativeReadPixels(pixelmap, (IntPtr)destPtr, (IntPtr)(&bufferSize));
						}
					}
					if (rc != 0)
					{
						throw new PlatformNotSupportedException($"OpenHarmony pixelmap read failed (rc={rc}).");
					}
					if (alphaType != AlphaTypeUnpremultiplied)
					{
						UnpremultiplyRgbaInPlace(rgba);
					}
				}
				else
				{
					byte[] sourcePixels = new byte[sourceLength];
					unsafe
					{
						fixed (byte* destPtr = sourcePixels)
						{
							nuint bufferSize = (nuint)sourcePixels.Length;
							rc = OpenHarmonyImageNative.PixelmapNativeReadPixels(pixelmap, (IntPtr)destPtr, (IntPtr)(&bufferSize));
						}
					}
					if (rc != 0)
					{
						throw new PlatformNotSupportedException($"OpenHarmony pixelmap read failed (rc={rc}).");
					}
					rgba = ConvertToStraightRgba(sourcePixels, (int)width, (int)height, effectiveStride, pixelFormat, alphaType);
				}
				return new OpenHarmonyBitmap((int)width, (int)height, rgba);
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
			{
				throw new PlatformNotSupportedException("OpenHarmony ImageKit native libraries are unavailable.", ex);
			}
			finally
			{
				if (info != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PixelmapImageInfoRelease(info);
				}
				if (pixelmap != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PixelmapNativeRelease(pixelmap);
				}
				if (options != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.DecodingOptionsRelease(options);
				}
				if (source != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.ImageSourceRelease(source);
				}
			}
		}

		private static void UnpremultiplyRgbaInPlace(byte[] rgba)
		{
			for (int i = 0; i < rgba.Length; i += 4)
			{
				byte a = rgba[i + 3];
				if (a == 0 || a == 255)
				{
					continue;
				}
				rgba[i] = (byte)Math.Min(255, (rgba[i] * 255 + a / 2) / a);
				rgba[i + 1] = (byte)Math.Min(255, (rgba[i + 1] * 255 + a / 2) / a);
				rgba[i + 2] = (byte)Math.Min(255, (rgba[i + 2] * 255 + a / 2) / a);
			}
		}

		private static byte[] ConvertToStraightRgba(byte[] source, int width, int height, int stride, int pixelFormat, int alphaType)
		{
			byte[] rgba = new byte[checked(width * height * 4)];
			// ImageKit's RGBA_8888 decode returns premultiplied pixels and reports
			// PIXELMAP_ALPHA_TYPE_UNKNOWN (0) for the PNG case; only an explicit
			// UNPREMULTIPLIED (3) pixelmap is already straight alpha.
			bool unpremultiply = alphaType != AlphaTypeUnpremultiplied;
			for (int y = 0; y < height; y++)
			{
				int srcRow = y * stride;
				int dstRow = y * width * 4;
				for (int x = 0; x < width; x++)
				{
					byte r, g, b, a;
					if (pixelFormat == PixelFormatRgba8888 || pixelFormat == PixelFormatBgra8888)
					{
						int i = srcRow + x * 4;
						byte c0 = source[i];
						byte c1 = source[i + 1];
						byte c2 = source[i + 2];
						a = source[i + 3];
						if (pixelFormat == PixelFormatRgba8888)
						{
							r = c0; g = c1; b = c2;
						}
						else
						{
							b = c0; g = c1; r = c2;
						}
					}
					else if (pixelFormat == PixelFormatRgb888)
					{
						int i = srcRow + x * 3;
						r = source[i]; g = source[i + 1]; b = source[i + 2]; a = 255;
					}
					else
					{
						int i = srcRow + x * 2;
						ushort v = (ushort)(source[i] | (source[i + 1] << 8));
						byte r5 = (byte)((v >> 11) & 0x1F);
						byte g6 = (byte)((v >> 5) & 0x3F);
						byte b5 = (byte)(v & 0x1F);
						r = (byte)((r5 << 3) | (r5 >> 2));
						g = (byte)((g6 << 2) | (g6 >> 4));
						b = (byte)((b5 << 3) | (b5 >> 2));
						a = 255;
					}

					if (unpremultiply && a > 0 && a < 255)
					{
						r = (byte)Math.Min(255, (r * 255 + a / 2) / a);
						g = (byte)Math.Min(255, (g * 255 + a / 2) / a);
						b = (byte)Math.Min(255, (b * 255 + a / 2) / a);
					}

					int d = dstRow + x * 4;
					rgba[d] = r;
					rgba[d + 1] = g;
					rgba[d + 2] = b;
					rgba[d + 3] = a;
				}
			}
			return rgba;
		}


		private static string GetMimeType(ImageFormat format)
		{
			return format switch
			{
				ImageFormat.Png => "image/png",
				ImageFormat.Jpeg => "image/jpeg",
				_ => throw new NotSupportedException($"Image format {format} is not supported on OpenHarmony.")
			};
		}

		// Encode straight from an ImageSource-owned PixelMap. ImagePacker handles the
		// premultiplied source pixel map's alpha unpremultiplication itself (verified on device
		// with transparent PNG pixels), so format conversions no longer need to ReadPixels into
		// a managed 48 MB RGBA buffer for a 12 MP image.
		private byte[] EncodeOpenHarmonyFromImageBytes(ImageFormat format, float quality, int desiredWidth = 0, int desiredHeight = 0)
		{
			string mime = GetMimeType(format);
			IntPtr source = IntPtr.Zero;
			IntPtr decodingOptions = IntPtr.Zero;
			IntPtr pixelmap = IntPtr.Zero;
			try
			{
				int rc;
				unsafe
				{
					fixed (byte* dataPtr = _bytes)
					{
						rc = OpenHarmonyImageNative.ImageSourceCreateFromData((IntPtr)dataPtr, (nuint)_bytes.Length, out source);
					}
				}
				if (rc != 0 || source == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony image decode failed to open the source (rc={rc}).");
				}

				if (OpenHarmonyImageNative.DecodingOptionsCreate(out decodingOptions) == 0 && decodingOptions != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.DecodingOptionsSetPixelFormat(decodingOptions, PixelFormatRgba8888);
					if (desiredWidth > 0 && desiredHeight > 0)
					{
						ImageSize desired = new ImageSize { Width = (uint)desiredWidth, Height = (uint)desiredHeight };
						_ = OpenHarmonyImageNative.DecodingOptionsSetDesiredSize(decodingOptions, ref desired);
					}
				}
				rc = OpenHarmonyImageNative.ImageSourceCreatePixelmap(source, decodingOptions, out pixelmap);
				if (rc != 0 || pixelmap == IntPtr.Zero)
				{
					if (decodingOptions != IntPtr.Zero)
					{
						OpenHarmonyImageNative.DecodingOptionsRelease(decodingOptions);
						decodingOptions = IntPtr.Zero;
					}
					rc = OpenHarmonyImageNative.ImageSourceCreatePixelmap(source, IntPtr.Zero, out pixelmap);
					if (rc != 0 || pixelmap == IntPtr.Zero)
					{
						throw new PlatformNotSupportedException($"OpenHarmony image decode failed to create a pixelmap (rc={rc}).");
					}
				}

				return PackPixelmapOpenHarmony(
					pixelmap,
					mime,
					quality,
					desiredWidth > 0 ? desiredWidth : _width,
					desiredHeight > 0 ? desiredHeight : _height);
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
			{
				throw new PlatformNotSupportedException("OpenHarmony ImageKit native libraries are unavailable.", ex);
			}
			finally
			{
				if (pixelmap != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PixelmapNativeRelease(pixelmap);
				}
				if (decodingOptions != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.DecodingOptionsRelease(decodingOptions);
				}
				if (source != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.ImageSourceRelease(source);
				}
			}
		}

		private static byte[] EncodeOpenHarmony(byte[] rgba, int width, int height, ImageFormat format, float quality)
		{
			string mime = GetMimeType(format);

			// OH_PixelmapNative_CreatePixelmap documents its input buffer as BGRA_8888
			// regardless of the requested format; feed it BGRA-ordered straight-alpha pixels so
			// ImagePacker emits correct red/blue channels. Callers pass a fresh buffer they do
			// not reuse after encoding, so swap channels in place and avoid another full-size copy.
			byte[] bgra = rgba;
			for (int i = 0; i < bgra.Length; i += 4)
			{
				byte r = bgra[i];
				bgra[i] = bgra[i + 2];
				bgra[i + 2] = r;
			}

			IntPtr initOptions = IntPtr.Zero;
			IntPtr pixelmap = IntPtr.Zero;
			try
			{
				int rc = OpenHarmonyImageNative.PixelmapInitializationOptionsCreate(out initOptions);
				if (rc != 0 || initOptions == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony pixelmap options create failed (rc={rc}).");
				}
				_ = OpenHarmonyImageNative.PixelmapInitializationOptionsSetWidth(initOptions, (uint)width);
				_ = OpenHarmonyImageNative.PixelmapInitializationOptionsSetHeight(initOptions, (uint)height);
				_ = OpenHarmonyImageNative.PixelmapInitializationOptionsSetRowStride(initOptions, (uint)(width * 4));
				_ = OpenHarmonyImageNative.PixelmapInitializationOptionsSetPixelFormat(initOptions, PixelFormatBgra8888);
				_ = OpenHarmonyImageNative.PixelmapInitializationOptionsSetAlphaType(initOptions, AlphaTypeUnpremultiplied);

				unsafe
				{
					fixed (byte* pixelsPtr = bgra)
					{
						rc = OpenHarmonyImageNative.PixelmapNativeCreatePixelmap((IntPtr)pixelsPtr, (nuint)bgra.Length, initOptions, out pixelmap);
					}
				}
				if (rc != 0 || pixelmap == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony pixelmap create failed (rc={rc}).");
				}

				return PackPixelmapOpenHarmony(pixelmap, mime, quality, width, height);
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
			{
				throw new PlatformNotSupportedException("OpenHarmony ImageKit native libraries are unavailable.", ex);
			}
			finally
			{
				if (pixelmap != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PixelmapNativeRelease(pixelmap);
				}
				if (initOptions != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PixelmapInitializationOptionsRelease(initOptions);
				}
			}
		}

		private static byte[] PackPixelmapOpenHarmony(IntPtr pixelmap, string mime, float quality, int width, int height)
		{
			IntPtr packingOptions = IntPtr.Zero;
			IntPtr packer = IntPtr.Zero;
			try
			{
				int rc = OpenHarmonyImageNative.PackingOptionsCreate(out packingOptions);
				if (rc != 0 || packingOptions == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony packing options create failed (rc={rc}).");
				}
				byte[] mimeBytes = Encoding.UTF8.GetBytes(mime);
				unsafe
				{
					fixed (byte* mimePtr = mimeBytes)
					{
						NativeImageMimeType mimeType = new NativeImageMimeType
						{
							Data = (IntPtr)mimePtr,
							Size = (nuint)mimeBytes.Length
						};
						rc = OpenHarmonyImageNative.PackingOptionsSetMimeType(packingOptions, (IntPtr)(&mimeType));
					}
				}
				if (rc != 0)
				{
					throw new PlatformNotSupportedException($"OpenHarmony packing mime type failed (rc={rc}).");
				}

				uint qualityPercent = quality <= 0 ? 1u : (uint)Math.Clamp((int)Math.Round(quality * 100f), 1, 100);
				_ = OpenHarmonyImageNative.PackingOptionsSetQuality(packingOptions, qualityPercent);

				rc = OpenHarmonyImageNative.ImagePackerCreate(out packer);
				if (rc != 0 || packer == IntPtr.Zero)
				{
					throw new PlatformNotSupportedException($"OpenHarmony image packer create failed (rc={rc}).");
				}

				// JPEG/PNG output is usually a fraction of raw RGBA; grow on failure instead
				// of preallocating width*height*4 for a 12 MP image (48 MB).
				long estimate = (long)width * height / 4L + 131072L;
				int capacity = (int)Math.Max(65536L, Math.Min(estimate, int.MaxValue));
				for (int attempt = 0; attempt < 8; attempt++)
				{
					byte[] output = new byte[capacity];
					nuint outputSize = (nuint)capacity;
					unsafe
					{
						fixed (byte* outputPtr = output)
						{
							rc = OpenHarmonyImageNative.ImagePackerPackToDataFromPixelmap(
								packer, packingOptions, pixelmap, (IntPtr)outputPtr, (IntPtr)(&outputSize));
						}
					}
					if (rc == 0 && outputSize > 0 && outputSize <= (nuint)capacity)
					{
						byte[] result = new byte[(int)outputSize];
						Buffer.BlockCopy(output, 0, result, 0, result.Length);
						return result;
					}
					if (attempt < 7 && capacity <= int.MaxValue / 2)
					{
						capacity *= 2;
						continue;
					}
					throw new PlatformNotSupportedException($"OpenHarmony image encode failed (rc={rc}, size={outputSize}).");
				}
				throw new PlatformNotSupportedException("OpenHarmony image encode did not produce output.");
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
			{
				throw new PlatformNotSupportedException("OpenHarmony ImageKit native libraries are unavailable.", ex);
			}
			finally
			{
				if (packer != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.ImagePackerRelease(packer);
				}
				if (packingOptions != IntPtr.Zero)
				{
					_ = OpenHarmonyImageNative.PackingOptionsRelease(packingOptions);
				}
			}
		}

	}
}
#endif
