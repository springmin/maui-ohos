#if !PLATFORM || OPENHARMONY
using System;

namespace Microsoft.Maui.Graphics.Platform
{
	public partial class PlatformImage
	{
		internal static (int Width, int Height) ComputeDecodeSize(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, ResizeMode resizeMode)
		{
			if (sourceWidth <= 0 || sourceHeight <= 0 || targetWidth <= 0 || targetHeight <= 0)
			{
				return (0, 0);
			}

			double scaleX = targetWidth / (double)sourceWidth;
			double scaleY = targetHeight / (double)sourceHeight;
			double drawWidth;
			double drawHeight;
			if (resizeMode == ResizeMode.Stretch)
			{
				drawWidth = targetWidth;
				drawHeight = targetHeight;
			}
			else
			{
				double scale = resizeMode == ResizeMode.Bleed
					? Math.Max(scaleX, scaleY)
					: Math.Min(scaleX, scaleY);
				drawWidth = sourceWidth * scale;
				drawHeight = sourceHeight * scale;
			}

			int decodeWidth = Math.Max(1, (int)Math.Round(drawWidth));
			int decodeHeight = Math.Max(1, (int)Math.Round(drawHeight));
			// Let ImageKit scale during decode only when that reduces the decoded pixel count;
			// upscales or near-1:1 requests keep the full decode and managed resampler.
			if ((long)decodeWidth * decodeHeight >= (long)sourceWidth * sourceHeight)
			{
				return (0, 0);
			}
			return (decodeWidth, decodeHeight);
		}

		// Pure bilinear RGBA resampler shared by the OpenHarmony ImageKit path and host tests.
		// Input/output pixels are straight-alpha RGBA; sampling accumulates premultiplied color so
		// transparent pixels do not bleed dark halos into edges.
		internal static byte[] ResampleRgba(
			byte[] sourcePixels,
			int sourceWidth,
			int sourceHeight,
			int targetWidth,
			int targetHeight,
			ResizeMode resizeMode)
		{
			if (sourcePixels is null)
				throw new ArgumentNullException(nameof(sourcePixels));
			if (sourceWidth <= 0 || sourceHeight <= 0 || targetWidth <= 0 || targetHeight <= 0)
				throw new ArgumentOutOfRangeException(nameof(sourceWidth), "source and target dimensions must be positive");
			if (sourcePixels.Length < sourceWidth * sourceHeight * 4)
				throw new ArgumentException("Source pixel buffer is too small.", nameof(sourcePixels));

			byte[] destination = new byte[checked(targetWidth * targetHeight * 4)];
			double scaleX = targetWidth / (double)sourceWidth;
			double scaleY = targetHeight / (double)sourceHeight;
			double drawWidth;
			double drawHeight;
			if (resizeMode == ResizeMode.Stretch)
			{
				drawWidth = targetWidth;
				drawHeight = targetHeight;
			}
			else
			{
				double scale = resizeMode == ResizeMode.Bleed
					? Math.Max(scaleX, scaleY)
					: Math.Min(scaleX, scaleY);
				drawWidth = sourceWidth * scale;
				drawHeight = sourceHeight * scale;
			}
			double offsetX = (targetWidth - drawWidth) / 2.0;
			double offsetY = (targetHeight - drawHeight) / 2.0;

			for (int dy = 0; dy < targetHeight; dy++)
			{
				double py = dy + 0.5 - offsetY;
				bool rowInside = resizeMode != ResizeMode.Fit || (py >= 0 && py < drawHeight);
				for (int dx = 0; dx < targetWidth; dx++)
				{
					double px = dx + 0.5 - offsetX;
					if (!rowInside || (resizeMode == ResizeMode.Fit && (px < 0 || px >= drawWidth)))
					{
						continue; // transparent pixel already zeroed
					}

					double sourceX = (px * sourceWidth / drawWidth) - 0.5;
					double sourceY = (py * sourceHeight / drawHeight) - 0.5;
					SampleBilinear(sourcePixels, sourceWidth, sourceHeight, sourceX, sourceY,
						destination, (dy * targetWidth + dx) * 4);
				}
			}
			return destination;
		}

		private static void SampleBilinear(byte[] source, int width, int height, double sourceX, double sourceY, byte[] destination, int destinationIndex)
		{
			int x0 = (int)Math.Floor(sourceX);
			int y0 = (int)Math.Floor(sourceY);
			double tx = sourceX - x0;
			double ty = sourceY - y0;
			int x1 = x0 + 1;
			int y1 = y0 + 1;
			x0 = Math.Clamp(x0, 0, width - 1);
			x1 = Math.Clamp(x1, 0, width - 1);
			y0 = Math.Clamp(y0, 0, height - 1);
			y1 = Math.Clamp(y1, 0, height - 1);

			double w00 = (1 - tx) * (1 - ty);
			double w10 = tx * (1 - ty);
			double w01 = (1 - tx) * ty;
			double w11 = tx * ty;
			double r = 0, g = 0, b = 0, a = 0;

			AccumulateSample(source, (y0 * width + x0) * 4, w00, ref r, ref g, ref b, ref a);
			AccumulateSample(source, (y0 * width + x1) * 4, w10, ref r, ref g, ref b, ref a);
			AccumulateSample(source, (y1 * width + x0) * 4, w01, ref r, ref g, ref b, ref a);
			AccumulateSample(source, (y1 * width + x1) * 4, w11, ref r, ref g, ref b, ref a);

			if (a > 0.000001)
			{
				r /= a;
				g /= a;
				b /= a;
			}

			destination[destinationIndex] = (byte)Math.Clamp((int)Math.Round(r), 0, 255);
			destination[destinationIndex + 1] = (byte)Math.Clamp((int)Math.Round(g), 0, 255);
			destination[destinationIndex + 2] = (byte)Math.Clamp((int)Math.Round(b), 0, 255);
			destination[destinationIndex + 3] = (byte)Math.Clamp((int)Math.Round(a * 255.0), 0, 255);
		}

		private static void AccumulateSample(byte[] source, int index, double weight, ref double r, ref double g, ref double b, ref double a)
		{
			if (weight <= 0)
			{
				return;
			}

			double alpha = source[index + 3] / 255.0;
			double premultiplied = alpha * weight;
			a += premultiplied;
			r += source[index] * premultiplied;
			g += source[index + 1] * premultiplied;
			b += source[index + 2] * premultiplied;
		}
	}
}
#endif
