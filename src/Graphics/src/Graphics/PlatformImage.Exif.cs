#if !PLATFORM || OPENHARMONY
using System;
using System.IO;

namespace Microsoft.Maui.Graphics.Platform
{
	public partial class PlatformImage
	{
		private const string ExifHeader = "Exif\0\0";

		// Pure helpers for JPEG EXIF extraction/injection and EXIF orientation normalization.
		// They are managed and API-version independent so the same path works on every supported
		// OpenHarmony API band (20+) and can be covered by host-side Graphics.Tests.

		internal static bool TryExtractExif(byte[] jpeg, out byte[] exifPayload)
		{
			exifPayload = Array.Empty<byte>();
			if (jpeg is null || jpeg.Length < 4 ||
				jpeg[0] != 0xFF || jpeg[1] != 0xD8)
			{
				return false;
			}

			int pos = 2;
			while (pos < jpeg.Length)
			{
				if (jpeg[pos] != 0xFF)
				{
					return false;
				}

				while (pos < jpeg.Length && jpeg[pos] == 0xFF)
				{
					pos++;
				}
				if (pos >= jpeg.Length)
				{
					return false;
				}

				byte marker = jpeg[pos++];
				if (marker == 0x00)
				{
					return false;
				}
				if (marker == 0xD9 || marker == 0xDA)
				{
					// EOI or start of scan: no further metadata segments.
					return false;
				}
				if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
				{
					continue;
				}
				if (pos + 2 > jpeg.Length)
				{
					return false;
				}

				int length = (jpeg[pos] << 8) | jpeg[pos + 1];
				if (length < 2 || pos + length > jpeg.Length)
				{
					return false;
				}

				int payloadStart = pos + 2;
				int payloadLength = length - 2;
				if (marker == 0xE1 && payloadLength >= ExifHeader.Length && StartsWithExifHeader(jpeg, payloadStart))
				{
					exifPayload = new byte[payloadLength];
					Buffer.BlockCopy(jpeg, payloadStart, exifPayload, 0, payloadLength);
					return true;
				}
				pos += length;
			}
			return false;
		}

		internal static int GetExifOrientation(byte[] jpeg)
		{
			return TryExtractExif(jpeg, out byte[] exifPayload)
				? GetExifOrientationFromExifPayload(exifPayload)
				: 1;
		}

		internal static int GetExifOrientationFromExifPayload(byte[] exifPayload)
		{
			if (!TryFindOrientationEntry(exifPayload, out int entryOffset, out _, out bool littleEndian, out ushort type))
			{
				return 1;
			}

			uint count = ReadUInt32(exifPayload, entryOffset + 4, littleEndian);
			int valueOffset = entryOffset + 8;
			if (count < 1 || valueOffset + (type == 4 ? 4 : 2) > exifPayload.Length)
			{
				return 1;
			}

			uint raw = type == 4
				? ReadUInt32(exifPayload, valueOffset, littleEndian)
				: ReadUInt16(exifPayload, valueOffset, littleEndian);
			return raw is >= 1 and <= 8 ? (int)raw : 1;
		}

		internal static byte[] SetExifOrientation(byte[] exifPayload, int orientation)
		{
			if (exifPayload is null || exifPayload.Length == 0)
			{
				return Array.Empty<byte>();
			}
			if (orientation is < 1 or > 8)
			{
				orientation = 1;
			}

			byte[] copy = (byte[])exifPayload.Clone();
			if (!TryFindOrientationEntry(copy, out int entryOffset, out _, out bool littleEndian, out ushort type))
			{
				return copy;
			}

			int valueOffset = entryOffset + 8;
			if (type == 4)
			{
				if (littleEndian)
				{
					copy[valueOffset] = (byte)orientation;
					copy[valueOffset + 1] = 0;
					copy[valueOffset + 2] = 0;
					copy[valueOffset + 3] = 0;
				}
				else
				{
					copy[valueOffset] = 0;
					copy[valueOffset + 1] = 0;
					copy[valueOffset + 2] = 0;
					copy[valueOffset + 3] = (byte)orientation;
				}
			}
			else if (littleEndian)
			{
				copy[valueOffset] = (byte)orientation;
				copy[valueOffset + 1] = 0;
			}
			else
			{
				copy[valueOffset] = 0;
				copy[valueOffset + 1] = (byte)orientation;
			}
			return copy;
		}

		internal static (byte[] Pixels, int Width, int Height) ApplyExifOrientation(
			byte[] rgba,
			int width,
			int height,
			int orientation)
		{
			if (rgba is null)
			{
				throw new ArgumentNullException(nameof(rgba));
			}
			if (width <= 0 || height <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions must be positive.");
			}
			if (rgba.Length < checked(width * height * 4))
			{
				throw new ArgumentException("Source pixel buffer is too small.", nameof(rgba));
			}
			if (orientation is < 1 or > 8 || orientation == 1)
			{
				return (rgba, width, height);
			}

			bool swap = orientation >= 5;
			int outputWidth = swap ? height : width;
			int outputHeight = swap ? width : height;
			byte[] output = new byte[checked(outputWidth * outputHeight * 4)];

			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					int destinationX;
					int destinationY;
					switch (orientation)
					{
						case 2:
							destinationX = width - 1 - x;
							destinationY = y;
							break;
						case 3:
							destinationX = width - 1 - x;
							destinationY = height - 1 - y;
							break;
						case 4:
							destinationX = x;
							destinationY = height - 1 - y;
							break;
						case 5:
							destinationX = y;
							destinationY = x;
							break;
						case 6:
							destinationX = height - 1 - y;
							destinationY = x;
							break;
						case 7:
							destinationX = height - 1 - y;
							destinationY = width - 1 - x;
							break;
						default: // 8
							destinationX = y;
							destinationY = width - 1 - x;
							break;
					}

					int sourceIndex = (y * width + x) * 4;
					int destinationIndex = (destinationY * outputWidth + destinationX) * 4;
					output[destinationIndex] = rgba[sourceIndex];
					output[destinationIndex + 1] = rgba[sourceIndex + 1];
					output[destinationIndex + 2] = rgba[sourceIndex + 2];
					output[destinationIndex + 3] = rgba[sourceIndex + 3];
				}
			}

			return (output, outputWidth, outputHeight);
		}

		internal static bool TryInjectExif(byte[] jpeg, byte[] exifPayload, out byte[] result)
		{
			result = Array.Empty<byte>();
			if (jpeg is null || jpeg.Length < 2 || jpeg[0] != 0xFF || jpeg[1] != 0xD8)
			{
				return false;
			}
			if (exifPayload is null || exifPayload.Length < ExifHeader.Length ||
				exifPayload.Length + 2 > ushort.MaxValue || !StartsWithExifHeader(exifPayload, 0))
			{
				return false;
			}

			using var output = new MemoryStream(jpeg.Length + exifPayload.Length + 4);
			output.WriteByte(0xFF);
			output.WriteByte(0xD8);
			output.WriteByte(0xFF);
			output.WriteByte(0xE1);
			int segmentLength = exifPayload.Length + 2;
			output.WriteByte((byte)(segmentLength >> 8));
			output.WriteByte((byte)segmentLength);
			output.Write(exifPayload, 0, exifPayload.Length);

			int pos = 2;
			while (pos < jpeg.Length)
			{
				int segmentStart = pos;
				if (jpeg[pos] != 0xFF)
				{
					output.Write(jpeg, pos, jpeg.Length - pos);
					break;
				}
				while (pos < jpeg.Length && jpeg[pos] == 0xFF)
				{
					pos++;
				}
				if (pos >= jpeg.Length)
				{
					output.Write(jpeg, segmentStart, jpeg.Length - segmentStart);
					break;
				}

				byte marker = jpeg[pos++];
				if (marker == 0x00)
				{
					output.Write(jpeg, segmentStart, jpeg.Length - segmentStart);
					break;
				}
				if (marker == 0xD9 || marker == 0xDA)
				{
					output.Write(jpeg, segmentStart, jpeg.Length - segmentStart);
					break;
				}
				if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
				{
					output.Write(jpeg, segmentStart, pos - segmentStart);
					continue;
				}
				if (pos + 2 > jpeg.Length)
				{
					output.Write(jpeg, segmentStart, jpeg.Length - segmentStart);
					break;
				}

				int length = (jpeg[pos] << 8) | jpeg[pos + 1];
				if (length < 2 || pos + length > jpeg.Length)
				{
					output.Write(jpeg, segmentStart, jpeg.Length - segmentStart);
					break;
				}

				int segmentEnd = pos + length;
				bool existingExif = marker == 0xE1 &&
					length - 2 >= ExifHeader.Length &&
					StartsWithExifHeader(jpeg, pos + 2);
				if (!existingExif)
				{
					output.Write(jpeg, segmentStart, segmentEnd - segmentStart);
				}
				pos = segmentEnd;
			}

			result = output.ToArray();
			return true;
		}

		private static bool StartsWithExifHeader(byte[] bytes, int offset)
		{
			return offset >= 0 && offset + ExifHeader.Length <= bytes.Length &&
				bytes[offset] == (byte)'E' &&
				bytes[offset + 1] == (byte)'x' &&
				bytes[offset + 2] == (byte)'i' &&
				bytes[offset + 3] == (byte)'f' &&
				bytes[offset + 4] == 0 &&
				bytes[offset + 5] == 0;
		}

		private static bool TryFindOrientationEntry(
			byte[] exifPayload,
			out int entryOffset,
			out int tiffStart,
			out bool littleEndian,
			out ushort type)
		{
			entryOffset = -1;
			tiffStart = -1;
			littleEndian = false;
			type = 0;
			if (exifPayload is null || exifPayload.Length < ExifHeader.Length + 8 ||
				!StartsWithExifHeader(exifPayload, 0))
			{
				return false;
			}

			tiffStart = ExifHeader.Length;
			bool little = exifPayload[tiffStart] == (byte)'I' && exifPayload[tiffStart + 1] == (byte)'I';
			bool big = exifPayload[tiffStart] == (byte)'M' && exifPayload[tiffStart + 1] == (byte)'M';
			if (!little && !big)
			{
				return false;
			}
			littleEndian = little;

			ushort magic = ReadUInt16(exifPayload, tiffStart + 2, littleEndian);
			if (magic != 42)
			{
				return false;
			}
			uint ifdOffset = ReadUInt32(exifPayload, tiffStart + 4, littleEndian);
			long ifdStartLong = (long)tiffStart + ifdOffset;
			if (ifdStartLong < tiffStart || ifdStartLong + 2 > exifPayload.Length)
			{
				return false;
			}
			int ifdStart = (int)ifdStartLong;
			ushort count = ReadUInt16(exifPayload, ifdStart, littleEndian);
			long entriesStart = ifdStart + 2L;
			long entriesEnd = entriesStart + count * 12L;
			if (entriesEnd > exifPayload.Length)
			{
				return false;
			}

			for (int i = 0; i < count; i++)
			{
				int entry = (int)(entriesStart + i * 12L);
				ushort tag = ReadUInt16(exifPayload, entry, littleEndian);
				if (tag != 0x0112)
				{
					continue;
				}
				type = ReadUInt16(exifPayload, entry + 2, littleEndian);
				if (type != 3 && type != 4)
				{
					return false;
				}
				entryOffset = entry;
				return true;
			}
			return false;
		}

		private static ushort ReadUInt16(byte[] bytes, int offset, bool littleEndian)
		{
			return littleEndian
				? (ushort)(bytes[offset] | (bytes[offset + 1] << 8))
				: (ushort)((bytes[offset] << 8) | bytes[offset + 1]);
		}

		private static uint ReadUInt32(byte[] bytes, int offset, bool littleEndian)
		{
			return littleEndian
				? (uint)(bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24))
				: (uint)((bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3]);
		}
	}
}
#endif
