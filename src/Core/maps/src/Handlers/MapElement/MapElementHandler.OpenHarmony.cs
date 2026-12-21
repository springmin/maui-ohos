#if OPENHARMONY
using Microsoft.Maui.Handlers;

namespace Microsoft.Maui.Maps.Handlers
{
	public partial class MapElementHandler : ElementHandler<IMapElement, object>
	{
		protected override object CreatePlatformElement() => new();

		public static void MapStroke(IMapElementHandler handler, IMapElement mapElement) { }

		public static void MapStrokeThickness(IMapElementHandler handler, IMapElement mapElement) { }

		public static void MapFill(IMapElementHandler handler, IMapElement mapElement) { }

		public static void MapIsVisible(IMapElementHandler handler, IMapElement mapElement) { }

		public static void MapZIndex(IMapElementHandler handler, IMapElement mapElement) { }
	}
}
#endif
