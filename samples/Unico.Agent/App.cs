using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.System;
using Windows.UI;

namespace Unico.Agent;

/// <summary>
/// "Uno Agent": a code-assistant demo, shared by every platform. Structure and behaviour live here; anything
/// that depends on cells versus pixels comes from <see cref="Theme"/>. The agent is a canned script.
/// </summary>
public sealed class App : Application
{
	private static Theme Th => Theme.Current;
	private static Color C(byte r, byte g, byte b) => Color.FromArgb(255, r, g, b);
	private static SolidColorBrush B(Color c) => new(c);
	private static Color Mix(Color a, Color b, double t) => C((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

	private static readonly Color Bg = C(16, 16, 22), Text = C(222, 222, 228), Dim = C(120, 120, 135), Orange = C(232, 125, 62),
		Violet = C(150, 110, 255), Green = C(110, 205, 125), Red = C(235, 100, 100), UserBg = C(34, 34, 48),
		AddBg = C(18, 56, 32), DelBg = C(66, 22, 28);

	private Window _window = null!;
	private readonly StackPanel _transcript = new();
	private ScrollViewer _scroller = null!;
	private TextBox _input = null!;
	private readonly StackPanel _status = new() { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
	private readonly TextBlock _statusText = Th.Text("", Orange);
	private readonly SolidColorBrush _inputBorder = B(Dim);
	private readonly Storyboard _pulse = new();
	private Run[] _titleLetters = [];
	private SolidColorBrush[] _shimmer = [];
	private Action<int> _spin = _ => { };
	private Run? _metaRun, _runningBullet;
	private readonly Llm? _llm = Llm.FromEnvironment();   // null: nothing configured, play the scripted demo
	private CancellationTokenSource _cts = new();
	private bool _busy;
	private int _tick, _tokens;
	private DateTime _started;

	// /paint: the transcript's place is taken by an Image fed from a WriteableBitmap that the timer repaints.
	public enum Mode { Chat, Sky, Places }
	public static Mode StartMode;
	private Mode _mode;
	private int _scene = -1;
	private readonly Image _canvas = new() { Stretch = Stretch.Fill };
	private readonly Border _canvasHost = new() { Visibility = Visibility.Collapsed };
	private readonly StackPanel _caption = new() { Visibility = Visibility.Collapsed };
	private WriteableBitmap? _bitmap;
	private byte[] _pixels = [];
	private DateTime _paintStart;

	public App() => RequestedTheme = ApplicationTheme.Dark;

	private static TextBlock T(string text, Color? fg = null) => Th.Text(text, fg ?? Text);
	private static Run R(string text, Color fg) => new() { Text = text, Foreground = B(fg) };
	private static Thickness Below => new(0, 0, 0, Th.Gap);

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		Resources.MergedDictionaries.Add(new XamlControlsResources());

		var header = new StackPanel { Margin = new Thickness(Th.Indent, Th.Gap, 0, 0) };
		header.Children.Add(Th.Title("UNICO AGENT", Orange, out _titleLetters));
		header.Children.Add(T((Th.IsTerminal ? "XAML, rendered as terminal cells" : "XAML, rendered as pixels") + (_llm is null ? " · scripted demo" : " · " + _llm.Model), Dim));

		_transcript.Margin = new Thickness(Th.Indent, Th.Gap, Th.Indent, 0);
		_transcript.Children.Add(T("Tips: type a request and press Enter. /help lists commands.", Dim));
		_scroller = new ScrollViewer { Content = _transcript, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };

		// A stock TextBox; its own Fluent chrome is switched off and a themed Border frames it instead.
		var clear = B(Color.FromArgb(0, 0, 0, 0));
		_input = new TextBox
		{
			PlaceholderText = "Ask Unico Agent something", BorderThickness = new Thickness(0), Padding = new Thickness(0),
			MinHeight = 0, Background = clear, Foreground = B(Text), FontSize = Th.BodySize, VerticalAlignment = VerticalAlignment.Center,
		};
		if (Th.IsTerminal) _input.Height = CellGrid.CellH;
		if (Th.BodyFont is { } font) _input.FontFamily = new FontFamily(font);
		foreach (var key in new[] { "TextControlBackgroundFocused", "TextControlBackgroundPointerOver", "TextControlBackground", "TextControlBorderBrushFocused" })
			_input.Resources[key] = clear;
		_input.KeyDown += OnKey;
		_input.Loaded += (_, _) => _input.Focus(FocusState.Programmatic);
		var inputRow = new Grid();
		inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		var marker = T(">", Orange); marker.Margin = new Thickness(0, 0, Th.Indent, 0); marker.VerticalAlignment = VerticalAlignment.Center;
		inputRow.Children.Add(marker);
		Grid.SetColumn(_input, 1); inputRow.Children.Add(_input);
		var inputBox = new Border
		{
			BorderBrush = _inputBorder, BorderThickness = Th.Frame, CornerRadius = Th.Radius, Padding = Th.BoxPadding, Child = inputRow,
			Margin = Th.IsTerminal ? new Thickness(0) : new Thickness(Th.Indent, 0, Th.Indent, 0),
		};

		// A real XAML Storyboard: the input frame pulses while the agent works.
		var pulse = new ColorAnimation { From = Dim, To = Orange, Duration = new Duration(TimeSpan.FromMilliseconds(700)), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EnableDependentAnimation = true };
		Storyboard.SetTarget(pulse, _inputBorder);
		Storyboard.SetTargetProperty(pulse, "Color");
		_pulse.Children.Add(pulse);

		var footer = new Grid { Margin = new Thickness(2 * Th.Indent, Th.IsTerminal ? 0 : Th.Gap, 2 * Th.Indent, Th.IsTerminal ? 0 : Th.Gap) };
		footer.Children.Add(T("/help commands   esc interrupt" + (Th.IsTerminal ? "   ctrl+c quit" : ""), Dim));
		var right = T("uno 7.0.65 · " + (Th.IsTerminal ? "unico console head" : "skia head"), Dim); right.HorizontalAlignment = HorizontalAlignment.Right; footer.Children.Add(right);

		_status.Margin = new Thickness(Th.Indent, Th.Gap, Th.Indent, Th.IsTerminal ? 0 : Th.Gap);
		_status.Children.Add(Th.Spinner(Orange, out _spin));
		_status.Children.Add(_statusText);

		var root = new Grid { Background = B(Bg) };
		_canvasHost.Child = _canvas;
		_caption.Margin = new Thickness(Th.Indent, Th.Gap, 0, 0);
		var stage = new Grid { Children = { _scroller, _canvasHost, _caption } };
		stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Grid.SetRowSpan(_scroller, 2); Grid.SetRow(_caption, 1);
		FrameworkElement[] rows = [header, stage, _status, inputBox, footer];
		for (var i = 0; i < rows.Length; i++)
		{
			root.RowDefinitions.Add(new RowDefinition { Height = i == 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
			Grid.SetRow(rows[i], i); root.Children.Add(rows[i]);
		}

		var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
		timer.Tick += (_, _) => Animate();
		timer.Start();

		Show(StartMode);
		_window = new Window { Content = root, Title = "Unico Agent" };
		_window.Activate();
	}

	/// <summary>Every 80 ms: title colour wave, spinner, status shimmer, blinking tool bullet, terminal resize.</summary>
	private void Animate()
	{
		_tick++;
		// A new brush per tick: changing the colour of a brush already on a Run does not repaint the text.
		for (var i = 0; i < _titleLetters.Length; i++)
			_titleLetters[i].Foreground = B(Mix(Orange, Violet, 0.5 + 0.5 * Math.Sin((i - _tick * 0.25) * 0.9)));

		if (_busy)
		{
			_tokens = _llm?.Tokens ?? _tokens + 7 + _tick % 23;
			_spin(_tick);
			var head = _tick % (_shimmer.Length + 8) - 4;
			for (var i = 0; i < _shimmer.Length; i++)
				_shimmer[i].Color = Mix(Orange, C(255, 235, 200), Math.Max(0, 1 - Math.Abs(i - head) / 3.0));
			if (_metaRun is { } m) m.Text = $"  ({(int)(DateTime.Now - _started).TotalSeconds}s · ↓ {_tokens / 1000.0:0.0}k tokens · esc to interrupt)";
			if (_runningBullet is { } b) b.Foreground = B(_tick / 4 % 2 == 0 ? Text : Dim);
		}

		if (_mode != Mode.Chat) Paint();

		if (Th.IsTerminal) Terminal.SyncSize(_window);
	}

	private void OnKey(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		if (e.Key == VirtualKey.Escape && _busy) { _cts.Cancel(); e.Handled = true; }
		if (e.Key != VirtualKey.Enter || _busy || _input.Text.Trim() is not { Length: > 0 } prompt) return;
		e.Handled = true;
		_input.Text = "";
		switch (prompt)
		{
			case "/clear": _transcript.Children.Clear(); _llm?.Reset(); break;
			case "/paint": Show(Mode.Sky); break;
			case "/places": Show(Mode.Places); break;
			case "/chat": Show(Mode.Chat); break;
			case "/exit": Terminal.Leave(); Environment.Exit(0); break;
			case "/help":
				AddUser(prompt);
				Add(T("  /paint  an animated night sky\n  /places postcards of El Salvador\n  /chat   back to the conversation\n  /clear  empty the transcript\n  /exit   quit\n  anything else goes to the agent", Dim));
				break;
			default: _ = _llm is null ? RunAgent(prompt) : RunLive(prompt, _llm); break;
		}
	}

	private void Show(Mode mode)
	{
		_mode = mode; _scene = -1; _paintStart = DateTime.Now;
		_scroller.Visibility = mode == Mode.Chat ? Visibility.Visible : Visibility.Collapsed;
		_canvasHost.Visibility = mode == Mode.Chat ? Visibility.Collapsed : Visibility.Visible;
		_caption.Visibility = mode == Mode.Places ? Visibility.Visible : Visibility.Collapsed;
	}

	private void Paint()
	{
		int w = (int)(_canvasHost.ActualWidth / Th.PaintScale), h = (int)(_canvasHost.ActualHeight / Th.PaintScale);
		if (w < 4 || h < 4) return;
		if (_bitmap is null || _bitmap.PixelWidth != w || _bitmap.PixelHeight != h)
		{
			_canvas.Source = _bitmap = new WriteableBitmap(w, h);
			_pixels = new byte[w * h * 4];
		}
		var t = (DateTime.Now - _paintStart).TotalSeconds;
		if (_mode == Mode.Sky) Painting.Render(_pixels, w, h, t);
		else
		{
			Places.Render(_pixels, w, h, t);
			if (Places.SceneAt(t) is var scene && scene != _scene)
			{
				// The place name is a plain TextBlock in the title font: block letters in the terminal, a typeface elsewhere.
				_scene = scene;
				Color[] folk = [C(226, 54, 50), C(248, 140, 20), C(253, 214, 50), C(70, 170, 70), C(0, 172, 180), C(214, 30, 100)];
				_caption.Children.Clear();
				_caption.Children.Add(Th.Title(Places.Scenes[scene].Name, Orange, out var letters));
				for (var i = 0; i < letters.Length; i++) letters[i].Foreground = B(folk[i % folk.Length]);
				_caption.Children.Add(T(Places.Scenes[scene].Where, Dim));
			}
		}
		using (var stream = _bitmap.PixelBuffer.AsStream()) stream.Write(_pixels, 0, _pixels.Length);
		_bitmap.Invalidate();
	}

	// ---- transcript building blocks ----

	private T Add<T>(T element) where T : FrameworkElement
	{
		_transcript.Children.Add(element);
		ScrollToEnd();
		return element;
	}

	private void ScrollToEnd()
	{
		_scroller.UpdateLayout();
		_scroller.ChangeView(null, _scroller.ScrollableHeight, null, true);
	}

	private void AddUser(string text)
		=> Add(new Border { Background = B(UserBg), Margin = new Thickness(0, Th.Gap, 0, Th.Gap), Padding = Th.BoxPadding, CornerRadius = Th.IsTerminal ? default : Th.Radius, Child = T("> " + text) });

	private void SetStatus(string verb)
	{
		_statusText.Inlines.Clear();
		_shimmer = (verb + "…").Select(_ => B(Orange)).ToArray();
		for (var i = 0; i < _shimmer.Length; i++) _statusText.Inlines.Add(new Run { Text = (verb + "…")[i].ToString(), Foreground = _shimmer[i] });
		_statusText.Inlines.Add(_metaRun = R("", Dim));
		_status.Visibility = Visibility.Visible;
	}

	/// <summary>A delay that resumes on the UI thread and honours Esc.</summary>
	private Task Delay(int ms)
	{
		var tcs = new TaskCompletionSource();
		var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
		t.Tick += (_, _) => { t.Stop(); if (_cts.IsCancellationRequested) tcs.SetCanceled(); else tcs.SetResult(); };
		t.Start();
		return tcs.Task;
	}

	private async Task Stream(string text)
	{
		var tb = Add(T("")); tb.Margin = Below;
		tb.Inlines.Add(R("● ", Text));
		var body = R("", Text); tb.Inlines.Add(body);
		foreach (var word in text.Split(' '))
		{
			body.Text += word + " ";
			ScrollToEnd();
			await Delay(45);
		}
	}

	private async Task<StackPanel> Tool(string name, string arg, int ms)
	{
		var block = Add(new StackPanel { Margin = Below });
		var line = T("");
		line.Inlines.Add(_runningBullet = R("● ", Text));
		line.Inlines.Add(R(name, Text)); line.Inlines.Add(R($"({arg})", Dim));
		block.Children.Add(line);
		ScrollToEnd();
		await Delay(ms);
		return block;
	}

	private void Done(StackPanel block, string result, bool ok = true)
	{
		if (_runningBullet is { } b) b.Foreground = B(ok ? Green : Red);
		_runningBullet = null;
		block.Children.Add(T("  ⎿ " + result, Dim));
		ScrollToEnd();
	}

	private async Task Diff(StackPanel block, params string[] lines)
	{
		var box = new StackPanel();
		block.Children.Add(new Border { BorderBrush = B(Dim), BorderThickness = Th.Frame, CornerRadius = Th.Radius, Margin = new Thickness(2 * Th.Indent, Th.IsTerminal ? 0 : 6, 0, Th.IsTerminal ? 0 : 6), Child = box });
		foreach (var l in lines)
		{
			var kind = l[4];
			box.Children.Add(new Grid { Background = kind == '+' ? B(AddBg) : kind == '-' ? B(DelBg) : null, Children = { T(" " + l + " ", kind == '+' ? Green : kind == '-' ? Red : Dim) } });
			ScrollToEnd();
			await Delay(110);
		}
	}

	private async Task Progress(StackPanel block, int total)
	{
		var bar = Th.Progress(total, Green, Dim, out var set);
		block.Children.Add(bar);
		for (var done = 0; done <= total; done += 3)
		{
			set(done);
			ScrollToEnd();
			await Delay(90);
		}
		block.Children.Remove(bar);
	}

	// ---- the real agent: ask the model, run the tools it asks for, repeat ----

	/// <summary>Runs work off the UI thread and comes back on it.</summary>
	private Task<T> OffUi<T>(Func<Task<T>> work)
	{
		var tcs = new TaskCompletionSource<T>();
		void Ui(Action a) => _window.DispatcherQueue.TryEnqueue(() => a());
		Task.Run(async () =>
		{
			try { var result = await work(); Ui(() => tcs.SetResult(result)); }
			catch (Exception e) { Ui(() => tcs.SetException(e)); }
		});
		return tcs.Task;
	}

	private async Task RunLive(string prompt, Llm llm)
	{
		_busy = true; _started = DateTime.Now; _cts = new();
		_pulse.Begin();
		AddUser(prompt);
		llm.AddUser(prompt);
		try
		{
			for (var round = 0; round < 8; round++)   // ponytail: a fixed cap on tool rounds, not a budget
			{
				SetStatus(round == 0 ? "Thinking" : "Working");
				var cancel = _cts.Token;
				var reply = await OffUi(() => llm.Complete(cancel));
				if (reply["tool_calls"] is System.Text.Json.Nodes.JsonArray { Count: > 0 } calls)
				{
					foreach (var call in calls)
					{
						var name = call!["function"]?["name"]?.GetValue<string>() == "read_file" ? "Read" : "List";
						var block = await Tool(name, Llm.Argument(call), 150);
						var (summary, ok) = llm.Run(call);
						Done(block, summary, ok);
					}
					continue;
				}
				await Stream(reply["content"]?.GetValue<string>()?.Trim() is { Length: > 0 } text ? text : "(no answer)");
				break;
			}
		}
		catch (OperationCanceledException) { Interrupted("Interrupted by user"); }
		catch (Exception e) when (e is HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or NullReferenceException) { Interrupted(e.Message); }
		_pulse.Stop(); _inputBorder.Color = Dim;
		_status.Visibility = Visibility.Collapsed;
		_busy = false;
	}

	private void Interrupted(string why)
	{
		if (_runningBullet is { } b) b.Foreground = B(Red);
		_runningBullet = null;
		Add(T("  ⎿ " + why, Red));
	}

	// ---- the canned agent ----

	private async Task RunAgent(string prompt)
	{
		_busy = true; _started = DateTime.Now; _tokens = 0; _cts = new();
		_pulse.Begin();
		AddUser(prompt);
		try
		{
			SetStatus("Thinking"); await Delay(1300);
			await Stream($"I'll find where the page is laid out, then make the change you asked for: \"{prompt}\".");

			SetStatus("Reading");
			Done(await Tool("Read", "src/MainPage.xaml", 800), "Read 64 lines");
			Done(await Tool("Search", "\"StackPanel\" in src/", 600), "Found 3 matches in 2 files");

			SetStatus("Editing");
			var edit = await Tool("Edit", "src/MainPage.xaml", 500);
			await Diff(edit,
				" 12    <Grid Background=\"{ThemeResource Surface}\">",
				" 13 -    <StackPanel Orientation=\"Vertical\">",
				" 14 -      <TextBlock Text=\"Hello\" />",
				" 13 +    <StackPanel Orientation=\"Vertical\" Spacing=\"16\">",
				" 14 +      <TextBlock Text=\"Hello, terminal\" />",
				" 15 +      <Button Content=\"Run\" Click=\"OnRun\" />",
				" 16      </StackPanel>");
			Done(edit, "Updated with 3 additions and 2 removals");

			SetStatus("Running tests");
			var test = await Tool("Bash", "dotnet test", 400);
			await Progress(test, 42);
			Done(test, "42 passed, 0 failed (2.1s)");

			SetStatus("Writing"); await Delay(500);
			await Stream("Done. The page now has spacing, the new text and a Run button, and all 42 tests pass. This whole screen is one WinUI visual tree; only the theme knows whether it lands on cells or pixels.");
		}
		catch (TaskCanceledException) { Interrupted("Interrupted by user"); }
		_pulse.Stop(); _inputBorder.Color = Dim;
		_status.Visibility = Visibility.Collapsed;
		_busy = false;
	}
}
