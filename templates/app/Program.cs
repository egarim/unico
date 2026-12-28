using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Uno.UI.Hosting;
using Uno.UI.Runtime;

// A WinUI app in the terminal. Tab moves between controls, Enter or Space presses, the mouse works too.
// Ctrl+C twice quits.   dotnet run
UnoPlatformHostBuilder.Create().App(() => new App()).UseConsole().Build().Run();

sealed class App : Application
{
	public App() => RequestedTheme = ApplicationTheme.Dark;

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		Resources.MergedDictionaries.Add(new XamlControlsResources());

		// One layout unit is not a pixel here: a character cell is 8 wide and 16 high, so sizes are multiples of those.
		var name = new TextBox { PlaceholderText = "Your name", Width = 240, HorizontalAlignment = HorizontalAlignment.Left };
		var hello = new TextBlock { Text = "Type a name and press the button." };
		var greet = new Button { Content = "Greet" };
		greet.Click += (_, _) => hello.Text = $"Hello, {(name.Text.Length > 0 ? name.Text : "world")}!";

		var page = new StackPanel { Margin = new Thickness(16), Spacing = 16, Children = { new TextBlock { Text = "UnicoApp" }, name, greet, hello } };
		new Window { Content = new Grid { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 16, 16, 22)), Children = { page } } }.Activate();
	}
}
