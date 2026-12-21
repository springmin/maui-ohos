#if OPENHARMONY
using System;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Microsoft.Maui.Maps.Handlers
{
	/// <summary>
	/// OpenHarmony map handler. The stock OpenHarmony SDK shell has no embeddable
	/// MapComponent, so the control renders a non-throwing placeholder and property
	/// updates are accepted as no-ops instead of throwing NotImplementedException.
	/// Apps that need the HMS MapComponent overlay use Microsoft.Maui.Platform.OpenHarmonyMap
	/// with a harmony-flavor shell and the AGC map AppKey.
	/// </summary>
	public partial class MapHandler : ViewHandler<IMap, OpenHarmonyView>
	{
		protected override OpenHarmonyView CreatePlatformView() => new();

		public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
		{
			double width = VirtualView?.Width is double requestedWidth && requestedWidth > 0
				? requestedWidth
				: Math.Min(200, widthConstraint);
			double height = VirtualView?.Height is double requestedHeight && requestedHeight > 0
				? requestedHeight
				: Math.Min(200, heightConstraint);
			return new Size(Math.Min(width, widthConstraint), Math.Min(height, heightConstraint));
		}

		public static void MapMapType(IMapHandler handler, IMap map) { }

		public static void MapIsShowingUser(IMapHandler handler, IMap map) { }

		public static void MapIsScrollEnabled(IMapHandler handler, IMap map) { }

		public static void MapIsTrafficEnabled(IMapHandler handler, IMap map) { }

		public static void MapIsZoomEnabled(IMapHandler handler, IMap map) { }

		public static void MapIsClusteringEnabled(IMapHandler handler, IMap map) { }

		public static void MapMapStyle(IMapHandler handler, IMap map) { }

		public static void MapMoveToRegion(IMapHandler handler, IMap map, object? arg) { }

		public static void MapPins(IMapHandler handler, IMap map) { }

		public static void MapElements(IMapHandler handler, IMap map) { }

		public void UpdateMapElement(IMapElement element) { }

		void ShowInfoWindow(IMapPin pin) { }

		void HideInfoWindow(IMapPin pin) { }
	}
}
#endif
