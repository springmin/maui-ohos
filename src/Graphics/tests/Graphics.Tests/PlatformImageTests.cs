using System;
using System.IO;
using Xunit;

namespace Microsoft.Maui.Graphics.Tests;

public class PlatformImageTests
{
	const string ExifOrientation6JpegBase64 = "/9j/4QA6RXhpZgAASUkqAAgAAAACABIBAwABAAAABgAAAA4BAgAMAAAAJgAAAAAAAABPcGVuSGFybW9ueSH/4AAQSkZJRgABAQAAAQABAAD/4gHYSUNDX1BST0ZJTEUAAQEAAAHIAAAAAAQwAABtbnRyUkdCIFhZWiAH4AABAAEAAAAAAABhY3NwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAA9tYAAQAAAADTLQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAlkZXNjAAAA8AAAACRyWFlaAAABFAAAABRnWFlaAAABKAAAABRiWFlaAAABPAAAABR3dHB0AAABUAAAABRyVFJDAAABZAAAAChnVFJDAAABZAAAAChiVFJDAAABZAAAAChjcHJ0AAABjAAAADxtbHVjAAAAAAAAAAEAAAAMZW5VUwAAAAgAAAAcAHMAUgBHAEJYWVogAAAAAAAAb6IAADj1AAADkFhZWiAAAAAAAABimQAAt4UAABjaWFlaIAAAAAAAACSgAAAPhAAAts9YWVogAAAAAAAA9tYAAQAAAADTLXBhcmEAAAAAAAQAAAACZmYAAPKnAAANWQAAE9AAAApbAAAAAAAAAABtbHVjAAAAAAAAAAEAAAAMZW5VUwAAACAAAAAcAEcAbwBvAGcAbABlACAASQBuAGMALgAgADIAMAAxADb/2wBDAAMDAgEEBAQEBAQGBAcGAwkGBgYEEQ8IBAwOCRMJCQ0IDQsODBkVFQ0JEg8YGw4RDBYeFg8bDRQbHholJB8cFiT/2wBDAQMDBAMDCQgPFRQLCQwLCwgOFw4IDBwTCxsPEBgcFxkSDw8bERQSFBkbGBgWExcPFw8aGxskGCYeGCIhIyMBHyT/wAARCAADAAIDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAP/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/8QAFAEBAAAAAAAAAAAAAAAAAAAACP/EABQRAQAAAAAAAAAAAAAAAAAAAAD/2gAMAwEAAhEDEQA/AJAGAB7/2Q==";

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void PlatformImageFromStreamTest(bool seekable)
	{
		byte[] orange2x3pxPngBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAADCAIAAAA2iEnWAAAACXBIWXMAAAABAAAAAQBPJcTWAAAAE0lEQVR4nGP8u5SBgYGBBUTAKQAggQGsd/BKkQAAAABJRU5ErkJggg==");
		using MemoryStream memoryStream = new(orange2x3pxPngBytes);
		Stream stream = seekable ? memoryStream : new NonSeekableReadOnlyStream(memoryStream);

		var image = Microsoft.Maui.Graphics.Platform.PlatformImage.FromStream(stream);

		Assert.NotNull(image);
		Assert.Equal(2f, image.Width);
		Assert.Equal(3f, image.Height);
	}

	[Theory]
	[InlineData(-1f)]
	[InlineData(2f)]
	public void SaveWithOptionsClampsQuality(float quality)
	{
		byte[] orange1x1pxPngBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIW2P4v5ThPwAG7wKklwQ/bwAAAABJRU5ErkJggg==");
		using var image = new Microsoft.Maui.Graphics.Platform.PlatformImage(orange1x1pxPngBytes);
		using var output = new MemoryStream();

		image.Save(output, ImageFormat.Png, new ImageSaveOptions { Quality = quality });

		Assert.Equal(orange1x1pxPngBytes, output.ToArray());
	}

	[Fact]
	public void SaveWithNullOptionsUsesDefaults()
	{
		byte[] orange1x1pxPngBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIW2P4v5ThPwAG7wKklwQ/bwAAAABJRU5ErkJggg==");
		using var image = new Microsoft.Maui.Graphics.Platform.PlatformImage(orange1x1pxPngBytes);
		using var output = new MemoryStream();

		image.Save(output, ImageFormat.Png, options: null);

		Assert.Equal(orange1x1pxPngBytes, output.ToArray());
	}


	[Fact]
	public void ConstructorValidatesDataAndFormat()
	{
		Assert.Throws<ArgumentNullException>(() => new Microsoft.Maui.Graphics.Platform.PlatformImage((byte[])null));
		Assert.Throws<ArgumentException>(() => new Microsoft.Maui.Graphics.Platform.PlatformImage(Array.Empty<byte>()));
		Assert.Throws<ArgumentException>(() => new Microsoft.Maui.Graphics.Platform.PlatformImage(new byte[] { 1, 2, 3 }, ImageFormat.Png));
		Assert.Throws<ArgumentException>(() => new Microsoft.Maui.Graphics.Platform.PlatformImage(new byte[] { 1, 2, 3, 4 }, ImageFormat.Jpeg));
	}

	[Fact]
	public void JpegSofDimensionsReadHeightBeforeWidth()
	{
		byte[] jpeg = Convert.FromBase64String("/9j/4AAQSkZJRgABAQAAAQABAAD/4gHYSUNDX1BST0ZJTEUAAQEAAAHIAAAAAAQwAABtbnRyUkdCIFhZWiAH4AABAAEAAAAAAABhY3NwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAA9tYAAQAAAADTLQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAlkZXNjAAAA8AAAACRyWFlaAAABFAAAABRnWFlaAAABKAAAABRiWFlaAAABPAAAABR3dHB0AAABUAAAABRyVFJDAAABZAAAAChnVFJDAAABZAAAAChiVFJDAAABZAAAAChjcHJ0AAABjAAAADxtbHVjAAAAAAAAAAEAAAAMZW5VUwAAAAgAAAAcAHMAUgBHAEJYWVogAAAAAAAAb6IAADj1AAADkFhZWiAAAAAAAABimQAAt4UAABjaWFlaIAAAAAAAACSgAAAPhAAAts9YWVogAAAAAAAA9tYAAQAAAADTLXBhcmEAAAAAAAQAAAACZmYAAPKnAAANWQAAE9AAAApbAAAAAAAAAABtbHVjAAAAAAAAAAEAAAAMZW5VUwAAACAAAAAcAEcAbwBvAGcAbABlACAASQBuAGMALgAgADIAMAAxADb/2wBDAAMDAgEEBAQEBAQGBAcGAwkGBgYEEQ8IBAwOCRMJCQ0IDQsODBkVFQ0JEg8YGw4RDBYeFg8bDRQbHholJB8cFiT/2wBDAQMDBAMDCQgPFRQLCQwLCwgOFw4IDBwTCxsPEBgcFxkSDw8bERQSFBkbGBgWExcPFw8aGxskGCYeGCIhIyMBHyT/wAARCAADAAIDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAP/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/8QAFAEBAAAAAAAAAAAAAAAAAAAACP/EABQRAQAAAAAAAAAAAAAAAAAAAAD/2gAMAwEAAhEDEQA/AJAGAB7/2Q==");
		using var image = new Microsoft.Maui.Graphics.Platform.PlatformImage(jpeg, ImageFormat.Jpeg);
		Assert.Equal(2f, image.Width);
		Assert.Equal(3f, image.Height);
	}

	[Fact]
	public void SaveValidatesStreamAndQuality()
	{
		byte[] png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIW2P4v5ThPwAG7wKklwQ/bwAAAABJRU5ErkJggg==");
		using var image = new Microsoft.Maui.Graphics.Platform.PlatformImage(png);
		Assert.Throws<ArgumentNullException>(() => image.Save((Stream)null));
		Assert.Throws<ArgumentOutOfRangeException>(() => image.Save(new MemoryStream(), ImageFormat.Png, 1.1f));
		Assert.Throws<ArgumentNullException>(() => { _ = image.SaveAsync((Stream)null); });
		Assert.Throws<ArgumentOutOfRangeException>(() => { _ = image.SaveAsync(new MemoryStream(), ImageFormat.Png, -0.1f); });
	}

	[Fact]
	public void ResampleStretchSameSizePreservesStraightAlphaPixels()
	{
		byte[] source =
		{
			255, 0, 0, 128, 0, 0, 0, 0,
			0, 0, 255, 255, 0, 255, 0, 255,
		};
		byte[] result = Microsoft.Maui.Graphics.Platform.PlatformImage.ResampleRgba(source, 2, 2, 2, 2, ResizeMode.Stretch);
		Assert.Equal(source, result);
	}

	[Fact]
	public void ResampleFitPadsTransparentBorders()
	{
		byte[] orange = new byte[2 * 3 * 4];
		for (int i = 0; i < orange.Length; i += 4)
		{
			orange[i] = 253;
			orange[i + 1] = 165;
			orange[i + 2] = 0;
			orange[i + 3] = 255;
		}

		byte[] fit = Microsoft.Maui.Graphics.Platform.PlatformImage.ResampleRgba(orange, 2, 3, 4, 4, ResizeMode.Fit);
		AssertPixel(fit, 4, 0, 0, 0, 0, 0, 0, 0);
		AssertPixel(fit, 4, 3, 0, 0, 0, 0, 0, 0);
		AssertPixel(fit, 4, 0, 3, 0, 0, 0, 0, 0);
		AssertPixel(fit, 4, 3, 3, 0, 0, 0, 0, 0);
		AssertPixel(fit, 4, 1, 1, 253, 165, 0, 255, 1);
		AssertPixel(fit, 4, 2, 2, 253, 165, 0, 255, 1);

		byte[] bleed = Microsoft.Maui.Graphics.Platform.PlatformImage.ResampleRgba(orange, 2, 3, 4, 4, ResizeMode.Bleed);
		AssertPixel(bleed, 4, 0, 0, 253, 165, 0, 255, 1);
		AssertPixel(bleed, 4, 3, 3, 253, 165, 0, 255, 1);

		byte[] stretch = Microsoft.Maui.Graphics.Platform.PlatformImage.ResampleRgba(orange, 2, 3, 4, 4, ResizeMode.Stretch);
		AssertPixel(stretch, 4, 0, 0, 253, 165, 0, 255, 1);
		AssertPixel(stretch, 4, 3, 3, 253, 165, 0, 255, 1);
	}

	[Fact]
	public void ExifExtractionPatchAndInjectionRoundTrip()
	{
		byte[] jpeg = Convert.FromBase64String(ExifOrientation6JpegBase64);
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientation(jpeg));
		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(jpeg, out byte[] exif));
		Assert.Equal((byte)'E', exif[0]);
		Assert.Equal((byte)'x', exif[1]);
		Assert.Equal((byte)'i', exif[2]);
		Assert.Equal((byte)'f', exif[3]);
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(exif));

		byte[] patched = Microsoft.Maui.Graphics.Platform.PlatformImage.SetExifOrientation(exif, 1);
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(patched));
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(exif));

		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryInjectExif(jpeg, patched, out byte[] injected));
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientation(injected));
		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(injected, out byte[] roundTripped));
		Assert.Equal(patched, roundTripped);
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientation(jpeg));

		Assert.False(Microsoft.Maui.Graphics.Platform.PlatformImage.TryInjectExif(new byte[] { 1, 2 }, patched, out _));
		Assert.False(Microsoft.Maui.Graphics.Platform.PlatformImage.TryInjectExif(jpeg, new byte[] { 1, 2, 3 }, out _));
	}

	[Fact]
	public void ApplyExifOrientationAllValues()
	{
		byte[] source = new byte[2 * 3 * 4];
		for (int i = 0; i < 6; i++)
		{
			source[i * 4] = (byte)(i + 1);
			source[i * 4 + 3] = 255;
		}

		byte[][] expectedPixels =
		{
			new byte[] { 1, 2, 3, 4, 5, 6 },
			new byte[] { 2, 1, 4, 3, 6, 5 },
			new byte[] { 6, 5, 4, 3, 2, 1 },
			new byte[] { 5, 6, 3, 4, 1, 2 },
			new byte[] { 1, 3, 5, 2, 4, 6 },
			new byte[] { 5, 3, 1, 6, 4, 2 },
			new byte[] { 6, 4, 2, 5, 3, 1 },
			new byte[] { 2, 4, 6, 1, 3, 5 },
		};
		(int Width, int Height)[] expectedDimensions =
		{
			(2, 3), (2, 3), (2, 3), (2, 3),
			(3, 2), (3, 2), (3, 2), (3, 2),
		};

		for (int orientation = 1; orientation <= 8; orientation++)
		{
			var (pixels, width, height) = Microsoft.Maui.Graphics.Platform.PlatformImage.ApplyExifOrientation(source, 2, 3, orientation);
			Assert.Equal(expectedDimensions[orientation - 1], (width, height));
			for (int i = 0; i < expectedPixels[orientation - 1].Length; i++)
			{
				Assert.Equal(expectedPixels[orientation - 1][i], pixels[i * 4]);
				Assert.Equal(255, pixels[i * 4 + 3]);
			}
		}
	}

	[Fact]
	public void ComputeDecodeSizeDownscalesAndPreservesModeAspect()
	{
		Assert.Equal((1024, 768), Microsoft.Maui.Graphics.Platform.PlatformImage.ComputeDecodeSize(4000, 3000, 1024, 768, ResizeMode.Stretch));
		Assert.Equal((800, 600), Microsoft.Maui.Graphics.Platform.PlatformImage.ComputeDecodeSize(4000, 3000, 800, 800, ResizeMode.Fit));
		Assert.Equal((1067, 800), Microsoft.Maui.Graphics.Platform.PlatformImage.ComputeDecodeSize(4000, 3000, 800, 800, ResizeMode.Bleed));
		Assert.Equal((0, 0), Microsoft.Maui.Graphics.Platform.PlatformImage.ComputeDecodeSize(2, 3, 100, 100, ResizeMode.Stretch));
	}

	[Fact]
	public void ExifBigEndianOrientationRoundTripAndExtraTagsSurvive()
	{
		byte[] bigEndian = BuildBigEndianExifPayload(6);
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(bigEndian));
		byte[] patchedBig = Microsoft.Maui.Graphics.Platform.PlatformImage.SetExifOrientation(bigEndian, 3);
		Assert.Equal(3, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(patchedBig));
		Assert.Equal(6, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(bigEndian));
		Assert.Equal(bigEndian.Length, patchedBig.Length);

		byte[] jpeg = Convert.FromBase64String(ExifOrientation6JpegBase64);
		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(jpeg, out byte[] littleEndian));
		byte[] description = System.Text.Encoding.ASCII.GetBytes("OpenHarmony!");
		int originalDescription = IndexOfBytes(littleEndian, description);
		Assert.True(originalDescription > 0);
		byte[] patchedLittle = Microsoft.Maui.Graphics.Platform.PlatformImage.SetExifOrientation(littleEndian, 1);
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(patchedLittle));
		Assert.Equal(littleEndian.Length, patchedLittle.Length);
		Assert.Equal(originalDescription, IndexOfBytes(patchedLittle, description));
		Assert.Equal(littleEndian.Length, patchedLittle.Length);
	}

	[Fact]
	public void ExifMalformedAndOversizedPayloadsAreRejectedOrIgnored()
	{
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(Array.Empty<byte>()));
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(new byte[] { 1, 2, 3, 4 }));
		byte[] malformed = new byte[] { (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, 0x49, 0x49, 0x2A, 0x00, 0xFF, 0xFF };
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientationFromExifPayload(malformed));
		Assert.Equal(malformed, Microsoft.Maui.Graphics.Platform.PlatformImage.SetExifOrientation(malformed, 1));
		Assert.False(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(new byte[] { 1, 2, 3 }, out _));
		Assert.Equal(1, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientation(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }));

		byte[] jpeg = Convert.FromBase64String(ExifOrientation6JpegBase64);
		byte[] oversized = new byte[65534];
		System.Text.Encoding.ASCII.GetBytes("Exif\0\0").CopyTo(oversized, 0);
		Assert.False(Microsoft.Maui.Graphics.Platform.PlatformImage.TryInjectExif(jpeg, oversized, out _));
	}

	[Fact]
	public void ExifInjectionReplacesExistingExifApp1Segments()
	{
		byte[] jpeg = Convert.FromBase64String(ExifOrientation6JpegBase64);
		byte[] exifSegment = ExtractExifSegment(jpeg);
		byte[] duplicateJpeg = new byte[jpeg.Length + exifSegment.Length];
		Buffer.BlockCopy(jpeg, 0, duplicateJpeg, 0, 2);
		Buffer.BlockCopy(exifSegment, 0, duplicateJpeg, 2, exifSegment.Length);
		Buffer.BlockCopy(jpeg, 2, duplicateJpeg, 2 + exifSegment.Length, jpeg.Length - 2);
		Assert.Equal(2, CountBytes(duplicateJpeg, System.Text.Encoding.ASCII.GetBytes("Exif\0\0")));

		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(jpeg, out byte[] originalExif));
		byte[] patched = Microsoft.Maui.Graphics.Platform.PlatformImage.SetExifOrientation(originalExif, 3);
		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryInjectExif(duplicateJpeg, patched, out byte[] injected));
		Assert.Equal(1, CountBytes(injected, System.Text.Encoding.ASCII.GetBytes("Exif\0\0")));
		Assert.Equal(3, Microsoft.Maui.Graphics.Platform.PlatformImage.GetExifOrientation(injected));
		Assert.True(Microsoft.Maui.Graphics.Platform.PlatformImage.TryExtractExif(injected, out byte[] roundTripped));
		Assert.Equal(patched, roundTripped);
	}

	static byte[] BuildBigEndianExifPayload(byte orientation)
	{
		byte[] payload = new byte[32];
		System.Text.Encoding.ASCII.GetBytes("Exif\0\0").CopyTo(payload, 0);
		int tiff = 6;
		payload[tiff] = (byte)'M';
		payload[tiff + 1] = (byte)'M';
		payload[tiff + 2] = 0;
		payload[tiff + 3] = 0x2A;
		payload[tiff + 4] = 0;
		payload[tiff + 5] = 0;
		payload[tiff + 6] = 0;
		payload[tiff + 7] = 8;
		int ifd = tiff + 8;
		payload[ifd] = 0;
		payload[ifd + 1] = 1;
		int entry = ifd + 2;
		payload[entry] = 0x01;
		payload[entry + 1] = 0x12;
		payload[entry + 2] = 0;
		payload[entry + 3] = 3;
		payload[entry + 4] = 0;
		payload[entry + 5] = 0;
		payload[entry + 6] = 0;
		payload[entry + 7] = 1;
		payload[entry + 8] = 0;
		payload[entry + 9] = orientation;
		payload[entry + 10] = 0;
		payload[entry + 11] = 0;
		return payload;
	}

	static byte[] ExtractExifSegment(byte[] jpeg)
	{
		int exif = IndexOfBytes(jpeg, System.Text.Encoding.ASCII.GetBytes("Exif\0\0"));
		int segmentStart = exif - 4;
		int length = (jpeg[exif - 2] << 8) | jpeg[exif - 1];
		int total = 2 + length;
		byte[] segment = new byte[total];
		Buffer.BlockCopy(jpeg, segmentStart, segment, 0, total);
		return segment;
	}

	static int IndexOfBytes(byte[] data, byte[] needle)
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

	static int CountBytes(byte[] data, byte[] needle)
	{
		int count = 0;
		int offset = 0;
		while (offset <= data.Length - needle.Length)
		{
			int relative = IndexOfBytes(data[offset..], needle);
			if (relative < 0)
			{
				break;
			}
			count++;
			offset += relative + needle.Length;
		}
		return count;
	}

	static void AssertPixel(byte[] rgba, int width, int x, int y, int r, int g, int b, int a, int tolerance)
	{
		int index = (y * width + x) * 4;
		Assert.InRange(Math.Abs(rgba[index] - r), 0, tolerance);
		Assert.InRange(Math.Abs(rgba[index + 1] - g), 0, tolerance);
		Assert.InRange(Math.Abs(rgba[index + 2] - b), 0, tolerance);
		Assert.InRange(Math.Abs(rgba[index + 3] - a), 0, tolerance);
	}

	private class NonSeekableReadOnlyStream(Stream stream) : Stream
	{
		public override bool CanRead => stream.CanRead;

		public override bool CanSeek => false;

		public override bool CanWrite => false;

		public override long Length => throw new NotSupportedException();

		public override long Position
		{
			get { return stream.Position; }
			set { throw new NotSupportedException(); }
		}

		public override void Flush() => throw new NotSupportedException();

		public override int Read(byte[] buffer, int offset, int count)
		{
			return stream.Read(buffer, offset, count);
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

		public override void SetLength(long value) => throw new NotSupportedException();

		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
	}
}
