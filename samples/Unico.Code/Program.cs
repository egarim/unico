using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Unico;
using Windows.System;
using Windows.UI;

// A small code editor in the terminal: a file tree, tabs, syntax colours, a status bar.
// Click a file to open it, click in the text to move the caret, use the wheel to scroll, type to edit.
// Ctrl+S saves, Ctrl+W closes the tab, Ctrl+C twice quits.   dotnet run --project samples/Unico.Code -- --dir some/folder
var dir = Array.IndexOf(args, "--dir") is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : Directory.GetCurrentDirectory();
await UnicoHost.RunAsync(() => new CodeApp(Path.GetFullPath(dir)), args);

sealed class Doc(string path)
{
	public string Path = path;
	public List<string> Lines = File.ReadAllLines(path).Select(l => l.Replace("\t", "    ")).DefaultIfEmpty("").ToList();
	public int Row, Col, Top, Left;
	public bool Dirty;
}

sealed class CodeApp(string root) : Application
{
	const int W = 8, H = 16, Gutter = 6, Side = 28;
	static SolidColorBrush B(uint rgb, byte a = 255) => new(Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
	static readonly Brush Bg = B(0x15151C), Panel = B(0x1B1B25), Bar = B(0x23232F), Line = B(0x1D1D28), Accent = B(0x966EFF), Hot = B(0xE87D3E),
		Text = B(0xD8D8E2), Dim = B(0x6C6C80), Sel = B(0x30304A), Keyword = B(0xC49BFF), Str = B(0xE8A16B), Comment = B(0x5E7A64), Number = B(0x7FC8D8), Type = B(0x8FB7FF);

	readonly StackPanel _tree = new(), _tabs = new() { Orientation = Orientation.Horizontal }, _lines = new();
	readonly TextBlock _status = new() { Foreground = B(0xFFFFFF) }, _hint = new() { Foreground = B(0xFFFFFF), HorizontalAlignment = HorizontalAlignment.Right };
	readonly Border _caret = new() { Width = W, Height = H, Background = B(0xE87D3E, 170), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
	readonly Grid _editor = new() { Background = Bg };
	readonly Border _explorer = new() { Background = Panel };
	readonly HashSet<string> _open = new();
	readonly List<Doc> _docs = new();
	Doc? _doc;
	int _treeTop;
	UserControl _root = null!;

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		var title = new Grid { Background = Bar, Height = H };
		title.Children.Add(new TextBlock { Inlines = { new Run { Text = " ◆ UNICO CODE", Foreground = Accent, FontWeight = Microsoft.UI.Text.FontWeights.Bold }, new Run { Text = "   " + Short(root), Foreground = Dim } } });

		_explorer.Child = _tree;
		_explorer.PointerWheelChanged += (_, e) => { _treeTop = Math.Max(0, _treeTop - Math.Sign(e.GetCurrentPoint(_explorer).Properties.MouseWheelDelta) * 3); DrawTree(); };

		_editor.Children.Add(_lines);
		_editor.Children.Add(_caret);
		_editor.PointerPressed += (_, e) =>
		{
			if (_doc is null) return;
			var p = e.GetCurrentPoint(_editor).Position;
			_doc.Row = Math.Clamp(_doc.Top + (int)(p.Y / H), 0, _doc.Lines.Count - 1);
			_doc.Col = Math.Clamp(_doc.Left + (int)(p.X / W) - Gutter, 0, _doc.Lines[_doc.Row].Length);
			Draw();
		};
		_editor.PointerWheelChanged += (_, e) =>
		{
			if (_doc is null) return;
			_doc.Top = Math.Clamp(_doc.Top - Math.Sign(e.GetCurrentPoint(_editor).Properties.MouseWheelDelta) * 3, 0, Math.Max(0, _doc.Lines.Count - 1));
			_doc.Row = Math.Clamp(_doc.Row, _doc.Top, _doc.Top + Rows - 1);   // the caret stays on screen
			Draw();
		};
		_editor.SizeChanged += (_, _) => Draw();
		_explorer.SizeChanged += (_, _) => DrawTree();

		var right = new Grid { RowDefinitions = { new RowDefinition { Height = new GridLength(H) }, new RowDefinition() } };
		right.Children.Add(new Border { Background = Bar, Child = _tabs });
		Grid.SetRow(_editor, 1); right.Children.Add(_editor);

		var middle = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(Side * W) }, new ColumnDefinition() } };
		middle.Children.Add(_explorer);
		Grid.SetColumn(right, 1); middle.Children.Add(right);

		var status = new Grid { Background = Accent, Height = H, Children = { _status, _hint } };
		_hint.Text = "ctrl+s save  ctrl+w close  ctrl+c quit ";

		var page = new Grid { RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition(), new RowDefinition { Height = GridLength.Auto } } };
		page.Children.Add(title);
		Grid.SetRow(middle, 1); page.Children.Add(middle);
		Grid.SetRow(status, 2); page.Children.Add(status);

		_root = new UserControl { Content = page, IsTabStop = true, UseSystemFocusVisuals = false };
		_root.KeyDown += OnKey;
		_root.CharacterReceived += (_, e) => OnChar(e.Character);
		_root.Loaded += (_, _) => _root.Focus(FocusState.Programmatic);
		// A click on plain panels would take the keyboard away; hand it straight back to the editor.
		page.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => _root.DispatcherQueue.TryEnqueue(() => _root.Focus(FocusState.Programmatic))), true);
		_root.LostFocus += (_, _) => _root.DispatcherQueue.TryEnqueue(() => _root.Focus(FocusState.Programmatic));

		var first = new[] { "README.md", "Program.cs" }.Select(n => Path.Combine(root, n)).FirstOrDefault(File.Exists);
		if (first is not null) Open(first);
		DrawTree(); Draw();
		new Window { Content = _root }.Activate();
	}

	/// <summary>The folder as people write it: ~/dev/app, not /Users/someone/dev/app.</summary>
	static string Short(string path) => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is { Length: > 1 } home && path.StartsWith(home) ? "~" + path[home.Length..] : path;

	int Rows => Math.Max(1, (int)(_editor.ActualHeight / H));
	int Cols => Math.Max(10, (int)(_editor.ActualWidth / W) - Gutter);

	// ---- explorer

	static bool Hidden(string path) => Path.GetFileName(path) is var n && (n.StartsWith('.') || n is "bin" or "obj" or "node_modules" or "artifacts");

	IEnumerable<(string path, int depth, bool dir)> Walk(string folder, int depth)
	{
		IEnumerable<string> Safe(Func<string, IEnumerable<string>> list) { try { return list(folder).Where(p => !Hidden(p)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList(); } catch (Exception) { return []; } }
		foreach (var d in Safe(Directory.EnumerateDirectories))
		{
			yield return (d, depth, true);
			if (_open.Contains(d)) foreach (var child in Walk(d, depth + 1)) yield return child;
		}
		foreach (var f in Safe(Directory.EnumerateFiles)) yield return (f, depth, false);
	}

	void DrawTree()
	{
		_tree.Children.Clear();
		_tree.Children.Add(new TextBlock { Text = " EXPLORER", Foreground = Dim });
		_tree.Children.Add(new TextBlock { Text = " " + Path.GetFileName(root).ToUpperInvariant(), Foreground = Text, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
		var rows = Math.Max(1, (int)(_explorer.ActualHeight / H) - 2);
		var all = Walk(root, 0).ToList();
		_treeTop = Math.Clamp(_treeTop, 0, Math.Max(0, all.Count - rows));
		foreach (var (path, depth, dir) in all.Skip(_treeTop).Take(rows))
		{
			var label = new string(' ', 1 + depth * 2) + (dir ? (_open.Contains(path) ? "▾ " : "▸ ") : "  ") + Path.GetFileName(path);
			var row = new Border
			{
				Background = path == _doc?.Path ? Sel : Panel, Height = H,
				Child = new TextBlock { Text = label.Length > Side - 1 ? label[..(Side - 2)] + "…" : label, Foreground = dir ? Text : FileColor(path) },
			};
			row.PointerPressed += (_, _) =>
			{
				if (!dir) Open(path); else if (!_open.Remove(path)) _open.Add(path);
				DrawTree(); Draw();
			};
			_tree.Children.Add(row);
		}
	}

	static Brush FileColor(string path) => Path.GetExtension(path) switch { ".cs" => Type, ".md" => Str, ".json" or ".yml" or ".yaml" => Number, ".csproj" or ".props" or ".xml" or ".xaml" => Keyword, _ => Text };

	// ---- documents and tabs

	void Open(string path)
	{
		try { _doc = _docs.FirstOrDefault(d => d.Path == path) ?? Add(new Doc(path)); }
		catch (Exception e) { _status.Text = " cannot open: " + e.Message; }
		Doc Add(Doc d) { _docs.Add(d); return d; }
	}

	void Close(Doc d)
	{
		var at = _docs.IndexOf(d);
		_docs.Remove(d);
		if (_doc == d) _doc = _docs.Count == 0 ? null : _docs[Math.Min(at, _docs.Count - 1)];
	}

	void DrawTabs()
	{
		_tabs.Children.Clear();
		foreach (var d in _docs)
		{
			var active = d == _doc;
			var name = new Border { Background = active ? Bg : Bar, Child = new TextBlock { Text = " " + Path.GetFileName(d.Path) + (d.Dirty ? " ●" : "") + " ", Foreground = active ? Text : Dim } };
			var close = new Border { Background = active ? Bg : Bar, Child = new TextBlock { Text = "× ", Foreground = active ? Hot : Dim } };
			name.PointerPressed += (_, _) => { _doc = d; DrawTree(); Draw(); };
			close.PointerPressed += (_, _) => { Close(d); DrawTree(); Draw(); };
			_tabs.Children.Add(name); _tabs.Children.Add(close);
			_tabs.Children.Add(new Border { Width = W, Background = Bar });
		}
	}

	// ---- editor

	void Draw()
	{
		DrawTabs();
		_lines.Children.Clear();
		if (_doc is not { } d)
		{
			_caret.Visibility = Visibility.Collapsed;
			_lines.Children.Add(new TextBlock { Text = "\n\n      Click a file in the explorer to open it.", Foreground = Dim });
			_status.Text = " no file";
			return;
		}
		d.Top = Math.Clamp(d.Top, Math.Max(0, d.Row - Rows + 1), d.Row);
		d.Left = d.Col < Cols ? 0 : Math.Clamp(d.Left, d.Col - Cols + 1, d.Col);   // scroll sideways only for a long line
		var ext = Path.GetExtension(d.Path);
		for (var r = d.Top; r < Math.Min(d.Lines.Count, d.Top + Rows); r++)
		{
			var text = d.Lines[r].Length > d.Left ? d.Lines[r][d.Left..] : "";
			if (text.Length > Cols) text = text[..Cols];
			var block = new TextBlock { Inlines = { new Run { Text = (r + 1).ToString().PadLeft(Gutter - 2) + "  ", Foreground = r == d.Row ? Text : Dim } } };
			foreach (var run in Colour(text, ext)) block.Inlines.Add(run);
			_lines.Children.Add(new Border { Background = r == d.Row ? Line : Bg, Height = H, Child = block });
		}
		_caret.Visibility = Visibility.Visible;
		_caret.Margin = new Thickness((Gutter + d.Col - d.Left) * W, (d.Row - d.Top) * H, 0, 0);
		_status.Text = $" {Path.GetFileName(d.Path)}{(d.Dirty ? " ●" : "")}   Ln {d.Row + 1}, Col {d.Col + 1}   {d.Lines.Count} lines   {Language(ext)}";
	}

	static string Language(string ext) => ext switch { ".cs" => "C#", ".md" => "Markdown", ".json" => "JSON", ".yml" or ".yaml" => "YAML", ".py" => "Python", ".sh" => "Shell", ".csproj" or ".props" or ".xml" or ".xaml" => "XML", _ => "Plain text" };

	static readonly Regex Code = new("""(?<c>//.*$)|(?<s>"(\\.|[^"\\])*"?|'(\\.|[^'\\])')|(?<n>\b\d[\w.]*)|(?<k>\b(using|namespace|class|struct|record|interface|enum|public|private|internal|protected|static|readonly|const|sealed|override|virtual|async|await|return|if|else|for|foreach|while|switch|case|break|continue|new|var|void|int|string|bool|double|float|byte|char|true|false|null|this|in|is|not|and|or|out|ref|try|catch|throw|function|let|def|import|from)\b)|(?<t>\b[A-Z]\w+)""", RegexOptions.Compiled);
	static readonly Regex Hash = new("""(?<c>#.*$)|(?<s>"[^"]*"?|'[^']*'?)|(?<n>\b\d[\w.]*)|(?<k>^\s*[\w.-]+(?=:))""", RegexOptions.Compiled);
	static readonly Regex Markup = new("""(?<c><!--.*?(-->|$))|(?<s>"[^"]*"?)|(?<k></?[\w:.]+|/?>)""", RegexOptions.Compiled);
	static readonly Regex Markdown = new("""(?<k>^#+ .*$)|(?<s>`[^`]*`)|(?<t>\*\*[^*]+\*\*)|(?<n>\[[^\]]*\]\([^)]*\))|(?<c>^\s*([-*]|\d+\.) )""", RegexOptions.Compiled);

	/// <summary>One line as coloured runs. Line by line, so a comment or string that spans lines is not followed.</summary>
	static IEnumerable<Run> Colour(string text, string ext)
	{
		var rules = ext switch { ".md" => Markdown, ".yml" or ".yaml" or ".py" or ".sh" or ".gitignore" => Hash, ".csproj" or ".props" or ".targets" or ".xml" or ".xaml" or ".html" => Markup, ".txt" or "" => null, _ => Code };
		var at = 0;
		foreach (Match m in rules?.Matches(text) ?? (IEnumerable<Match>)[])
		{
			if (m.Length == 0) continue;
			if (m.Index > at) yield return new Run { Text = text[at..m.Index], Foreground = Text };
			yield return new Run { Text = m.Value, Foreground = m.Groups["c"].Success ? Comment : m.Groups["s"].Success ? Str : m.Groups["n"].Success ? Number : m.Groups["k"].Success ? Keyword : Type };
			at = m.Index + m.Length;
		}
		if (at < text.Length) yield return new Run { Text = text[at..], Foreground = Text };
	}

	void OnKey(object sender, KeyRoutedEventArgs e)
	{
		if (_doc is not { } d) return;
		var line = d.Lines[d.Row];
		e.Handled = true;
		switch (e.Key)
		{
			case VirtualKey.Left: if (d.Col > 0) d.Col--; else if (d.Row > 0) d.Col = d.Lines[--d.Row].Length; break;
			case VirtualKey.Right: if (d.Col < line.Length) d.Col++; else if (d.Row < d.Lines.Count - 1) { d.Row++; d.Col = 0; } break;
			case VirtualKey.Up: d.Row = Math.Max(0, d.Row - 1); break;
			case VirtualKey.Down: d.Row = Math.Min(d.Lines.Count - 1, d.Row + 1); break;
			case VirtualKey.PageUp: d.Row = Math.Max(0, d.Row - Rows); break;
			case VirtualKey.PageDown: d.Row = Math.Min(d.Lines.Count - 1, d.Row + Rows); break;
			case VirtualKey.Home: d.Col = 0; break;
			case VirtualKey.End: d.Col = line.Length; break;
			case VirtualKey.Enter:
				var indent = line[..Math.Min(d.Col, line.Length - line.TrimStart().Length)];
				d.Lines[d.Row] = line[..d.Col]; d.Lines.Insert(++d.Row, indent + line[d.Col..]); d.Col = indent.Length; d.Dirty = true; break;
			case VirtualKey.Back:
				if (d.Col > 0) { d.Lines[d.Row] = line.Remove(--d.Col, 1); d.Dirty = true; }
				else if (d.Row > 0) { d.Col = d.Lines[d.Row - 1].Length; d.Lines[d.Row - 1] += line; d.Lines.RemoveAt(d.Row--); d.Dirty = true; }
				break;
			case VirtualKey.Delete:
				if (d.Col < line.Length) { d.Lines[d.Row] = line.Remove(d.Col, 1); d.Dirty = true; }
				else if (d.Row < d.Lines.Count - 1) { d.Lines[d.Row] += d.Lines[d.Row + 1]; d.Lines.RemoveAt(d.Row + 1); d.Dirty = true; }
				break;
			case VirtualKey.Tab: d.Lines[d.Row] = line.Insert(d.Col, "    "); d.Col += 4; d.Dirty = true; break;
			default: e.Handled = false; return;   // a character: OnChar gets it
		}
		d.Col = Math.Min(d.Col, d.Lines[d.Row].Length);
		Draw();
	}

	void OnChar(char c)
	{
		if (_doc is not { } d) return;
		if (c == 0x13) { File.WriteAllLines(d.Path, d.Lines); d.Dirty = false; }   // Ctrl+S
		else if (c == 0x17) { Close(d); DrawTree(); }                              // Ctrl+W
		else if (c >= ' ' && c != 127) { d.Lines[d.Row] = d.Lines[d.Row].Insert(d.Col++, c.ToString()); d.Dirty = true; }
		else return;
		Draw();
	}
}
