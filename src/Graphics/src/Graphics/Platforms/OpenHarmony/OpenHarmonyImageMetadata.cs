namespace Microsoft.Maui.Graphics.Platform
{
	/// <summary>
	/// OpenHarmony <see cref="IImageMetadata"/> implementation. Captures the source JPEG's EXIF
	/// APP1 payload so it can be re-embedded (JPEG only) after a load/transform/save round trip.
	/// </summary>
	internal sealed class OpenHarmonyImageMetadata : IImageMetadata
	{
		readonly byte[] _exifPayload;

		public OpenHarmonyImageMetadata(byte[] exifPayload, int orientation)
		{
			_exifPayload = exifPayload ?? System.Array.Empty<byte>();
			Orientation = orientation is >= 1 and <= 8 ? orientation : 1;
		}

		/// <summary>
		/// The EXIF orientation (1-8) written when saving. Set to 1 after orientation normalization
		/// has baked the rotation into the pixels.
		/// </summary>
		public int Orientation { get; }

		public OpenHarmonyImageMetadata WithOrientation(int orientation) =>
			new OpenHarmonyImageMetadata(_exifPayload, orientation);

		public byte[] GetExifPayloadForSave() =>
			PlatformImage.SetExifOrientation(_exifPayload, Orientation);
	}
}
