using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Unico;

// Stock WinUI controls, nothing custom: what an ordinary Uno app looks like in the terminal.
// Tab moves between controls, Space or Enter activates. Ctrl+C twice quits.
await UnicoHost.RunAsync(() => new Gallery(), args);

sealed class Gallery : Application
{
	public Gallery() => RequestedTheme = ApplicationTheme.Dark;

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		Resources.MergedDictionaries.Add(new XamlControlsResources());

		var status = new TextBlock { Text = "Nothing pressed yet" };
		var clicks = 0;
		var save = new Button { Content = "Save" };
		save.Click += (_, _) => status.Text = $"Save pressed {++clicks} time(s)";
		var cancel = new Button { Content = "Cancel", IsEnabled = false };

		var check = new CheckBox { Content = "Remember me" };
		check.Checked += (_, _) => status.Text = "Remember me: on";
		check.Unchecked += (_, _) => status.Text = "Remember me: off";

		var name = new TextBox { PlaceholderText = "Your name", Width = 240, HorizontalAlignment = HorizontalAlignment.Left };
		var note = new Border
		{
			BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Gray), BorderThickness = new Thickness(1), Padding = new Thickness(16),
			HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = "A card with a one-pixel border.\nIt still gets a frame." },
		};

		var page = new StackPanel { Margin = new Thickness(16), Spacing = 16 };
		page.Children.Add(new TextBlock { Text = "CONTROLS", FontFamily = new FontFamily("Block") });
		page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { save, cancel } });
		page.Children.Add(check);
		page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { new RadioButton { Content = "Small", GroupName = "size", IsChecked = true }, new RadioButton { Content = "Large", GroupName = "size" } } });
		page.Children.Add(new ToggleSwitch { Header = "Notifications" });
		page.Children.Add(name);
		page.Children.Add(new ProgressBar { Value = 50, Maximum = 100, Width = 240, HorizontalAlignment = HorizontalAlignment.Left });
		page.Children.Add(new ProgressBar { Value = 60, Maximum = 100, Width = 240, HorizontalAlignment = HorizontalAlignment.Left });
		page.Children.Add(new Slider { Value = 30, Width = 240, HorizontalAlignment = HorizontalAlignment.Left });
		var styles = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
		styles.Children.Add(new TextBlock { Text = "Bold", FontWeight = Microsoft.UI.Text.FontWeights.Bold });
		styles.Children.Add(new TextBlock { Text = "Italic", FontStyle = Windows.UI.Text.FontStyle.Italic });
		styles.Children.Add(new TextBlock { Text = "Underline", TextDecorations = Windows.UI.Text.TextDecorations.Underline });
		styles.Children.Add(new TextBlock { Text = "Strike", TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough });
		styles.Children.Add(new TextBlock { Text = "Faded", Opacity = 0.4 });
		styles.Children.Add(new TextBlock { Text = "日本語 한국어 🚀 🇸🇻 👩‍💻" });
		page.Children.Add(styles);
		// An icon font character, a small shape (drawn with braille dots), and letter spacing, which must not split words.
		var icons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
		icons.Children.Add(new TextBlock { Text = "\uE711 \uE713 \uE721", FontFamily = new FontFamily("Segoe Fluent Icons") });
		icons.Children.Add(new Microsoft.UI.Xaml.Shapes.Polygon { Points = { new(0, 16), new(12, 0), new(24, 16) }, Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 232, 125, 62)) });
		icons.Children.Add(new TextBlock { Text = "letter spacing keeps words whole", CharacterSpacing = 60 });
		page.Children.Add(icons);
		var sunset = new LinearGradientBrush { StartPoint = new Windows.Foundation.Point(0, 0), EndPoint = new Windows.Foundation.Point(1, 0) };
		sunset.GradientStops.Add(new GradientStop { Color = Windows.UI.Color.FromArgb(255, 150, 110, 255), Offset = 0 });
		sunset.GradientStops.Add(new GradientStop { Color = Windows.UI.Color.FromArgb(255, 232, 125, 62), Offset = 1 });
		page.Children.Add(new Border { Background = sunset, Width = 320, Height = 16, HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = " a gradient brush", Foreground = new SolidColorBrush(Microsoft.UI.Colors.White) } });
		page.Children.Add(note);
		page.Children.Add(status);

		var window = new Window { Content = new Grid { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 16, 16, 22)), Children = { page } } };
		window.Activate();
	}
}
