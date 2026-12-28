using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Uno.Media.Playback;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Unico;

/// <summary>
/// Video in the terminal. ffmpeg (on the PATH) decodes the file to raw frames exactly as large as the player's
/// cells, twelve a second, and each frame is shown as a picture: half blocks, two pixels to a cell. Sound comes
/// from ffplay when it is there and the app is not reached over SSH. Without ffmpeg the player reports a failure.
/// </summary>
// ponytail: one process for each play or seek, killed on pause. No playlists, no playback rate, no volume changes while playing.
internal sealed class ConsoleMediaPlayer(MediaPlayer player) : IMediaPlayerExtension
{
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MediaPlayer, ConsoleMediaPlayer> Players = new();
	public static ConsoleMediaPlayer? For(MediaPlayer? p) => p is not null && Players.TryGetValue(p, out var found) ? found : null;

	private const int Fps = 12;
	private string? _source;
	private Process? _video, _sound;
	private TimeSpan _at;                       // the position playing started from, or where it is paused
	private readonly Stopwatch _clock = new();
	private int _w, _h, _run;

	/// <summary>The presenter takes the frames: BGRA bytes, width, height.</summary>
	public Action<byte[], int, int>? Frame;
	public (uint w, uint h) Natural { get; private set; }

	public IMediaPlayerEventsExtension? Events { get; set; }
	public MediaPlayerState CurrentState { get; private set; } = MediaPlayerState.Closed;
	public TimeSpan NaturalDuration { get; private set; }
	public bool? IsVideo => Natural.w > 0;
	public bool CanPause => true;
	public bool CanSeek => true;
	public TimeSpan Position
	{
		get => _at + _clock.Elapsed;
		set { _at = value < TimeSpan.Zero ? TimeSpan.Zero : value; if (CurrentState == MediaPlayerState.Playing) Start(); else _clock.Reset(); Events?.RaiseSeekCompleted(); }
	}

	public static ConsoleMediaPlayer Create(MediaPlayer p) { var made = new ConsoleMediaPlayer(p); Players.AddOrUpdate(p, made); return made; }
	public void Initialize() { }

	public void InitializeSource()
	{
		Stop();
		var uri = player.Source switch { MediaSource s => s.Uri, MediaPlaybackItem i => i.Source.Uri, _ => null };
		_source = uri is null ? null : uri.Scheme == "ms-appx" ? Path.Join(AppContext.BaseDirectory, Uri.UnescapeDataString(uri.AbsolutePath)) : uri.IsFile ? uri.LocalPath : uri.ToString();
		if (_source is null) return;
		Natural = default; NaturalDuration = default; _at = default;
		try
		{
			// width, height and the length in seconds, one "key=value" a line
			using var probe = Run("ffprobe", ["-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height:format=duration", "-of", "default=nw=1", _source], true)!;
			var facts = probe.StandardOutput.ReadToEnd().Split('\n').Select(l => l.Trim().Split('=')).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
			probe.WaitForExit();
			Natural = (uint.Parse(facts["width"]), uint.Parse(facts["height"]));
			NaturalDuration = TimeSpan.FromSeconds(double.Parse(facts["duration"], CultureInfo.InvariantCulture));
		}
		catch (Exception e) when (e is System.ComponentModel.Win32Exception or KeyNotFoundException or FormatException)
		{
			Events?.RaiseMediaFailed(MediaPlayerError.SourceNotSupported, e is System.ComponentModel.Win32Exception ? "Video in the terminal needs ffmpeg and ffprobe on the PATH." : "ffprobe could not read " + _source, e);
			_source = null;
			return;
		}
		State(MediaPlayerState.Paused);
		// Afterwards, as a real player reports: the element that set the source is not listening yet.
		ConsoleKeyboard.Post(() =>
		{
			Events?.NaturalDurationChanged();
			Events?.RaiseNaturalVideoDimensionChanged();
			Events?.RaiseMediaOpened();
			// The element asks for autoplay when it is loaded, which may be before or after the source is known.
			if (player.AutoPlay && CurrentState != MediaPlayerState.Playing) player.Play();
		});
	}

	/// <summary>How many pixels a frame gets: the presenter's cells across, twice its rows down.</summary>
	public void SetFrameSize(int w, int h)
	{
		if (w == _w && h == _h) return;
		_w = w; _h = h;
		if (CurrentState == MediaPlayerState.Playing) { _at = Position; Start(); }
	}

	public void Play() { if (_source is null) return; if (Position >= NaturalDuration) _at = default; else _at = Position; Start(); State(MediaPlayerState.Playing); }
	public void Pause() { _at = Position; Kill(); State(MediaPlayerState.Paused); }
	public void Stop() { Kill(); _at = default; if (_source is not null) State(MediaPlayerState.Paused); }

	private void Start()
	{
		Kill();
		_clock.Restart();
		if (_w < 2 || _h < 2 || _source is null) return;
		var from = _at.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
		var run = _run;
		int w = _w, h = _h;
		var video = _video = Run("ffmpeg", ["-loglevel", "quiet", "-re", "-ss", from, "-i", _source, "-an", "-vf", $"fps={Fps},scale={w}:{h}", "-f", "rawvideo", "-pix_fmt", "bgra", "-"], true);
		if (!player.IsMuted && Environment.GetEnvironmentVariable("SSH_CONNECTION") is null)
			try { _sound = Run("ffplay", ["-nodisp", "-autoexit", "-loglevel", "quiet", "-volume", ((int)(player.Volume * 100)).ToString(), "-ss", from, _source], false); }
			catch (System.ComponentModel.Win32Exception) { }   // no ffplay: a silent film
		new Thread(() =>
		{
			var stream = video!.StandardOutput.BaseStream;
			var shown = 0;
			while (run == _run)
			{
				var frame = new byte[w * h * 4];
				try { stream.ReadExactly(frame); } catch (Exception e) when (e is IOException or EndOfStreamException or ObjectDisposedException) { break; }
				Frame?.Invoke(frame, w, h);
				if (++shown % (Fps / 2) == 0) ConsoleKeyboard.Post(() => { if (run == _run) Events?.RaisePositionChanged(); });   // the progress bar, twice a second
			}
			if (run != _run) return;   // paused or moved: not the end
			ConsoleKeyboard.Post(() =>
			{
				if (run != _run) return;
				_at = NaturalDuration; _clock.Reset(); Kill();
				if (IsLoopingEnabled) Play(); else { State(MediaPlayerState.Paused); Events?.RaiseMediaEnded(); }
			});
		}) { IsBackground = true }.Start();
	}

	private void Kill()
	{
		_run++; _clock.Reset();
		foreach (var p in new[] { _video, _sound }) try { if (p is { HasExited: false }) p.Kill(); p?.Dispose(); } catch (InvalidOperationException) { }
		_video = _sound = null;
	}

	private static Process? Run(string file, string[] args, bool read)
	{
		var info = new ProcessStartInfo(file) { RedirectStandardOutput = read, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false };
		foreach (var a in args) info.ArgumentList.Add(a);
		var p = Process.Start(info)!;
		p.ErrorDataReceived += (_, _) => { }; p.BeginErrorReadLine();   // never let it write on the screen
		return p;
	}

	private void State(MediaPlayerState s) { CurrentState = s; Events?.RaiseCurrentStateChanged(); }

	public void Dispose() => Kill();
	public void ToggleMute() { if (CurrentState == MediaPlayerState.Playing) { _at = Position; Start(); } }

	// The rest of the contract has no meaning here.
	public double PlaybackRate { get; set; } = 1;
	public bool IsLoopingEnabled { get; set; }
	public bool IsLoopingAllEnabled { get; set; }
	public bool IsProtected => false;
	public double BufferingProgress => 1;
	public MediaPlayerAudioDeviceType AudioDeviceType { get; set; }
	public MediaPlayerAudioCategory AudioCategory { get; set; }
	public TimeSpan TimelineControllerPositionOffset { get; set; }
	public bool RealTimePlayback { get; set; }
	public double AudioBalance { get; set; }
	public void SetTransportControlsBounds(Rect bounds) { }
	public void SetUriSource(Uri value) { }
	public void SetFileSource(IStorageFile file) { }
	public void SetStreamSource(IRandomAccessStream stream) { }
	public void SetMediaSource(IMediaSource source) { }
	public void StepForwardOneFrame() => Position += TimeSpan.FromSeconds(1.0 / Fps);
	public void StepBackwardOneFrame() => Position -= TimeSpan.FromSeconds(1.0 / Fps);
	public void SetSurfaceSize(Size size) { }
	public void OnVolumeChanged() { }
	public void OnOptionChanged(string name, object value) { }
	public void PreviousTrack() { }
	public void NextTrack() { }
}

/// <summary>The place in the page where the video shows: a picture that gets a new frame twelve times a second.</summary>
internal sealed class ConsoleVideoPresenter : IMediaPlayerPresenterExtension
{
	private readonly MediaPlayerPresenter _presenter;
	private readonly Image _picture = new() { Stretch = Stretch.Fill };
	private ConsoleMediaPlayer? _player;
	private WriteableBitmap? _bitmap;
	private byte[]? _next;

	public ConsoleVideoPresenter(MediaPlayerPresenter presenter)
	{
		_presenter = presenter;
		presenter.Child = _picture;
		presenter.SizeChanged += (_, _) => Fit();
	}

	public void MediaPlayerChanged()
	{
		if (_player is not null) _player.Frame = null;
		_player = ConsoleMediaPlayer.For(_presenter.MediaPlayer);
		if (_player is null) return;
		Fit();
		_player.Frame = (frame, w, h) =>
		{
			// Only the newest frame is worth showing if the screen falls behind.
			if (Interlocked.Exchange(ref _next, frame) is not null) return;
			ConsoleKeyboard.Post(() =>
			{
				if (Interlocked.Exchange(ref _next, null) is not { } latest || latest.Length != w * h * 4) return;
				if (_bitmap is null || _bitmap.PixelWidth != w || _bitmap.PixelHeight != h) _picture.Source = _bitmap = new WriteableBitmap(w, h);
				using (var pixels = _bitmap.PixelBuffer.AsStream()) pixels.Write(latest);
				_bitmap.Invalidate();
			});
		};
	}

	// A frame has one pixel for each cell across and two for each row.
	private void Fit() => _player?.SetFrameSize((int)(_presenter.ActualWidth / CellGrid.CellW), (int)(_presenter.ActualHeight / CellGrid.CellH) * 2);

	public uint NaturalVideoWidth => _player?.Natural.w ?? 0;
	public uint NaturalVideoHeight => _player?.Natural.h ?? 0;
	public void StretchChanged() { }
	public void RequestFullScreen() { }
	public void ExitFullScreen() { }
	public void RequestCompactOverlay() { }
	public void ExitCompactOverlay() { }
}
