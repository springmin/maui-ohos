namespace Maui.Controls.Sample;

internal class TableViewCoreGalleryPage : ContentPage
{
	public TableViewCoreGalleryPage()
	{
		var root = new TableRoot
		{
			new TableSection("Settings")
			{
				new TextCell { Text = "Text row", Detail = "Detail" },
				new SwitchCell { Text = "Switch row" },
			},
			new TableSection("Values")
			{
				new TextCell { Text = "Row 1" },
				new TextCell { Text = "Row 2" },
				new TextCell { Text = "Row 3" },
			},
		};

		Content = new VerticalStackLayout
		{
			Padding = 20,
			Spacing = 12,
			Children =
			{
				new Label { Text = "TableView Gallery", FontSize = 24 },
				new TableView(root)
				{
					HeightRequest = 500,
					RowHeight = 56,
				},
			},
		};
	}
}
