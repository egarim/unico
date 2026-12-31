using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Unico;

// Stock WinUI controls, nothing custom: what an ordinary Uno app looks like in the terminal.
// Tab moves between controls, Space or Enter activates. Ctrl+C twice quits.
await UnicoHost.RunAsync(() => new Gallery(), args);

sealed class Gallery : Application
{
	// The second page (--more): lists, drop-downs, menus, a dialog. Controls that open something over the page.
	private static void More()
	{
		var status = new TextBlock { Text = "Nothing chosen yet" };
		var combo = new ComboBox { PlaceholderText = "Pick a fruit", Width = 200, ItemsSource = new[] { "Apple", "Banana", "Cherry", "Date" } };
		combo.SelectionChanged += (_, _) => status.Text = $"Fruit: {combo.SelectedItem}";
		var list = new ListView { Height = 64, Width = 200, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = Enumerable.Range(1, 12).Select(i => $"Row {i}").ToArray() };
		list.SelectionChanged += (_, _) => status.Text = $"List: {list.SelectedItem}";

		var menu = new MenuFlyout();
		foreach (var word in new[] { "Open", "Rename", "Delete" })
		{
			var item = new MenuFlyoutItem { Text = word };
			item.Click += (_, _) => status.Text = $"Menu: {word}";
			menu.Items.Add(item);
		}
		var menuButton = new Button { Content = "Menu", Flyout = menu };

		var ask = new Button { Content = "Ask" };
		ask.Click += async (_, _) =>
		{
			var dialog = new ContentDialog { Title = "Delete the file?", Content = "This cannot be undone.", PrimaryButtonText = "Delete", CloseButtonText = "Keep", XamlRoot = ask.XamlRoot };
			status.Text = $"Dialog: {await dialog.ShowAsync()}";
		};

		var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { menuButton, ask, new ToggleButton { Content = "Bold" }, new HyperlinkButton { Content = "A link" } } };
		var more = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { new PasswordBox { Width = 160, PlaceholderText = "Password" }, new NumberBox { Width = 120, Value = 3, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline } } };
		var expander = new Expander { Header = "Details", Content = new TextBlock { Text = "Hidden until opened." } };
		ToolTipService.SetToolTip(ask, "Opens a dialog");
		var page = new StackPanel { Margin = new Thickness(16, 16, 0, 0), Spacing = 16, Children = { new TextBlock { Text = "More controls" }, combo, list, buttons, more, expander, new ProgressRing { IsActive = true, Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left }, status } };
		new Window { Content = new Grid { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 16, 16, 22)), Children = { page } } }.Activate();
	}

	public Gallery() => RequestedTheme = ApplicationTheme.Dark;

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		Resources.MergedDictionaries.Add(new XamlControlsResources());
		if (Environment.GetCommandLineArgs().Contains("--more")) { More(); return; }
		// --video file.mp4: a film in the terminal (needs ffmpeg on the PATH).
		if (Environment.GetCommandLineArgs() is var all && Array.IndexOf(all, "--video") is >= 0 and var at && at + 1 < all.Length)
		{
			var film = new MediaPlayerElement { AutoPlay = true, AreTransportControlsEnabled = true, Source = Windows.Media.Core.MediaSource.CreateFromUri(new Uri(Path.GetFullPath(all[at + 1]))) };
			new Window { Content = film }.Activate();
			return;
		}

		var status = new TextBlock { Text = "Nothing pressed yet" };
		var clicks = 0;
		var save = new Button { Content = "Save" };
		save.Click += (_, _) => status.Text = $"Save pressed {++clicks} time(s)";
		var cancel = new Button { Content = "Cancel", IsEnabled = false };

		var row = new Button { Content = new TextBlock { Text = "Two lines\nin a button" }, Width = 160, HorizontalContentAlignment = HorizontalAlignment.Left, IsTabStop = false };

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
		page.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { save, cancel, row } });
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
