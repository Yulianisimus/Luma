using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Luma;

public partial class MainWindow : Window
{
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int StrCmpLogicalW(string x, string y);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private const int WmNclButtonDown = 0x00A1;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private static readonly HashSet<string> MediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi", ".mov", ".webm", ".wmv", ".flv", ".m4v", ".ts",
        ".mp3", ".flac", ".wav", ".ogg", ".m4a", ".aac", ".opus", ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif", ".tif", ".tiff"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif", ".tif", ".tiff"
    };
    private bool _isImageMode;
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".flac", ".wav", ".ogg", ".m4a", ".aac", ".opus"
    };
    private bool _isAudioMode;
    private DateTime _lastAutoNext = DateTime.MinValue;
    private double _imageZoom = 100.0;
    public PlayerSettings Settings { get; }
    public double CurrentSpeed => _currentSpeed;
    private MpvEngine? _mpv;
    private HudWindow? _hud;
    private WindowChrome? _savedChrome;
    private readonly DispatcherTimer _uiTimer;
    private readonly DispatcherTimer _idleTimer;
    private readonly DispatcherTimer _restoreHudTimer;
    private List<string> _playlist = new();
    private int _currentIndex = -1;
    private double _currentSpeed = 1.0;
    private DateTime _ignoreTimelineUntil = DateTime.MinValue;
    private System.Drawing.Point _lastScreenCursor;
    private bool _cursorHidden;
    private bool _wasMinimized;
    private bool _isFullscreen;
    private WindowState _prevWindowState;
    private string? _currentPath;
    private DateTime _lastPosSave = DateTime.UtcNow;
    private DateTime _lastSubCheck = DateTime.MinValue;
    private bool _resumePending;
    private MediaControls? _media;
    public bool IsReady { get; private set; }

    public MainWindow()
    {
        Settings = PlayerSettings.Load();
        InitializeComponent();
        RestoreWindowState();
        RestoreWindowState();

        VideoPanel.AllowDrop = true;
        VideoPanel.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop) == true)
                e.Effect = System.Windows.Forms.DragDropEffects.Copy;
        };
        VideoPanel.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(System.Windows.Forms.DataFormats.FileDrop) is string[] files && files.Length > 0)
                Dispatcher.Invoke(() => OpenMedia(files[0]));
        };
        VideoPanel.MouseDown += VideoPanel_MouseDown;
        VideoPanel.MouseMove += (_, _) => Dispatcher.Invoke(HandleUserMouseMove);
        VideoPanel.MouseWheel += (_, e) => Dispatcher.Invoke(() => HandleMouseWheel(e.Delta));

        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _uiTimer.Tick += UiTimer_Tick;
        _uiTimer.Tick += (_, _) => CheckAudioAutoNext();

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Settings.AutoHideSeconds) };
        _idleTimer.Tick += (_, _) => HideHud();

        _restoreHudTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
        _restoreHudTimer.Tick += (_, _) =>
        {
            _restoreHudTimer.Stop();
            if (WindowState != WindowState.Minimized && _hud != null)
            {
                SyncHudBounds();
                _hud.Show();
            }
        };

        ContentRendered += MainWindow_ContentRendered;
    }

    private void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        int disableAnim = 1; DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 3, ref disableAnim, sizeof(int));
        _hud = new HudWindow(this) { Owner = this };
        _hud.ApplySettings(Settings);
        _hud.SetWindowMode(WindowState == WindowState.Maximized, _isFullscreen);
        SyncHudBounds();
        _hud.Show();
        _uiTimer.Start();

        _media = new MediaControls(this);
        _media.Initialize(new WindowInteropHelper(this).Handle);

        string[] args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1]))
            OpenMedia(args[1]);
        else if (!string.IsNullOrEmpty(App.PendingOpenPath) && File.Exists(App.PendingOpenPath))
            OpenMedia(App.PendingOpenPath);
        App.PendingOpenPath = null;

        IsReady = true;
    }

    // Виклик з другого запуску Luma: показати вікно і (за потреби) відкрити файл
    public void ActivateFromOtherInstance(string? path)
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        if (_pinMode != 2)
        {
            bool wasTop = Topmost;
            Topmost = true;
            Topmost = wasTop;
            Activate();
        }

        if (!string.IsNullOrEmpty(path) && File.Exists(path))
            OpenMedia(path);
    }

    public void BeginResize(int hitTestCode)
    {
        if (_isFullscreen || WindowState != WindowState.Normal) return;
        ReleaseCapture();
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        SendMessage(hwnd, WmNclButtonDown, new IntPtr(hitTestCode), IntPtr.Zero);
    }

    private void SyncHudBounds()
    {
        if (_hud == null || WindowState == WindowState.Minimized) return;
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget == null || RootGrid.ActualWidth <= 0 || RootGrid.ActualHeight <= 0) return;

        var transform = source.CompositionTarget.TransformFromDevice;
        var tl = transform.Transform(RootGrid.PointToScreen(new System.Windows.Point(0, 0)));
        var br = transform.Transform(RootGrid.PointToScreen(new System.Windows.Point(RootGrid.ActualWidth, RootGrid.ActualHeight)));

        _hud.Left = tl.X;
        _hud.Top = tl.Y;
        _hud.Width = Math.Max(0, br.X - tl.X);
        _hud.Height = Math.Max(0, br.Y - tl.Y);
    }

    private void Window_BoundsChanged(object? sender, EventArgs e) => SyncHudBounds();

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (_hud == null) return;
        if (WindowState == WindowState.Minimized)
        {
            _wasMinimized = true;
            _restoreHudTimer.Stop();
            _hud.Hide();
        }
        else
        {
            _hud.SetWindowMode(WindowState == WindowState.Maximized, _isFullscreen);
            if (_wasMinimized)
            {
                _wasMinimized = false;
                _restoreHudTimer.Stop();
                _restoreHudTimer.Start();
            }
            else
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    SyncHudBounds();
                    if (!_hud.IsVisible) _hud.Show();
                });
            }
        }
    }

    public void DragMoveSafe()
    {
        if (_isFullscreen) return;
        if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
        try { DragMove(); } catch { }
    }

    private void EnsureEngine()
    {
        if (_mpv != null) return;
        _hud?.HideEmptyHint();
        VideoHost.Visibility = Visibility.Visible;
        VideoHost.UpdateLayout();
        _mpv = new MpvEngine(VideoPanel.Handle);
        _mpv.Volume = Settings.LastVolume;
        _mpv.LoopEnabled = Settings.LoopVideo;
        _mpv.Speed = _currentSpeed;
    }

    private void BuildFolderPlaylist(string filePath)
    {
        string? dir = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

        var files = TryGetExplorerOrder(dir);
        if (files == null || !files.Any(f => string.Equals(f, filePath, StringComparison.OrdinalIgnoreCase)))
        {
            files = Directory.EnumerateFiles(dir)
                .Where(f => MediaExtensions.Contains(Path.GetExtension(f)))
                .ToList();
            files.Sort(StrCmpLogicalW);
        }

        _playlist = files;
        _currentIndex = _playlist.FindIndex(f => string.Equals(f, filePath, StringComparison.OrdinalIgnoreCase));
    }

    public void OpenMedia(string path, bool rebuildPlaylist = true)
    {
        if (!File.Exists(path)) return;
        if (rebuildPlaylist) BuildFolderPlaylist(path);

        EnsureEngine();
        SaveCurrentPosition();
        _isImageMode = ImageExtensions.Contains(Path.GetExtension(path));
        _imageZoom = 100.0;
        _hud?.UpdateZoomUi(100.0);
        _mpv?.SetOption("video-zoom", "0");
        _mpv?.LoadFile(path);
        _isAudioMode = AudioExtensions.Contains(Path.GetExtension(path));
        _hud?.SetMediaMode(_isImageMode, _isAudioMode);

        string name = Path.GetFileName(path);
        _hud?.SetTitle(_playlist.Count > 1 && _currentIndex >= 0
            ? $"[{_currentIndex + 1}/{_playlist.Count}] {name}"
            : name);
        _hud?.SetPlayState(false);
        _currentPath = path;
        _media?.SetMedia(Path.GetFileNameWithoutExtension(path), _isAudioMode, _isImageMode);
        _hud?.HideResumePrompt();
        TryOfferResume(path);
        ShowHudAndResetTimer();
    }

    // ===== Пам'ять позиції відтворення =====
    private const double MinTrackedDuration = 60;

    private void SaveCurrentPosition(bool flush = true)
    {
        if (!Settings.RememberPosition || _mpv == null || _currentPath == null || _isImageMode || _resumePending) return;
        double duration = _mpv.Duration;
        double position = _mpv.Position;
        if (duration < MinTrackedDuration || position < 5) return;
        Settings.SetPosition(_currentPath, position, duration);
        if (flush) Settings.Save();
    }

    private void TryOfferResume(string path)
    {
        _resumePending = false;
        if (!Settings.RememberPosition || _isImageMode) return;
        var record = Settings.FindPosition(path);
        if (record == null || record.Seconds < 5) return;
        _resumePending = true;
        _hud?.ShowResumePrompt(record.Seconds);
    }

    public void ResumeAccepted(double seconds)
    {
        _resumePending = false;
        SeekTo(seconds);
    }

    public void ResumePromptClosed() => _resumePending = false;

    public void SetRememberPosition(bool enabled)
    {
        Settings.RememberPosition = enabled;
        if (!enabled)
        {
            Settings.ClearPositions();
            _resumePending = false;
        }
        _lastPosSave = DateTime.UtcNow;
        Settings.Save();
    }

    // ===== Субтитри та звукові доріжки =====
    public List<MpvEngine.TrackInfo> GetTracks(string type) => _mpv?.GetTracks(type) ?? new List<MpvEngine.TrackInfo>();

    public void SelectTrack(string type, int id) => _mpv?.SetTrack(type, id);

    public void AddSubtitleFile()
    {
        if (_mpv == null) return;
        bool en = Settings.Language == "en";
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = (en ? "Subtitles" : "Субтитри") + "|*.srt;*.ass;*.ssa;*.vtt;*.sub;*.sup|" + (en ? "All files" : "Усі файли") + "|*.*"
        };
        if (dlg.ShowDialog() == true)
            _mpv.AddSubtitle(dlg.FileName);
    }

    // ===== Медіаклавіші Windows =====
    public void HandleMediaKey(MediaKey key)
    {
        switch (key)
        {
            case MediaKey.Play:
                if (_mpv != null && !_isImageMode && _mpv.IsPaused) TogglePlayPause();
                break;
            case MediaKey.Pause:
                if (_mpv != null && !_isImageMode && !_mpv.IsPaused) TogglePlayPause();
                break;
            case MediaKey.Stop:
                if (_mpv != null && !_isImageMode)
                {
                    if (!_mpv.IsPaused) TogglePlayPause();
                    SeekTo(0);
                }
                break;
            case MediaKey.Next:
                PlayNext();
                break;
            case MediaKey.Previous:
                PlayPrev();
                break;
        }
    }

    public void OpenFileDialog()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Усі медіафайли|*.mp4;*.mkv;*.avi;*.mov;*.webm;*.wmv;*.flv;*.m4v;*.ts;*.mp3;*.flac;*.wav;*.ogg;*.m4a;*.aac;*.opus;*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif|Відео|*.mp4;*.mkv;*.avi;*.mov;*.webm;*.wmv;*.flv;*.m4v;*.ts|Фото|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif;*.tif;*.tiff|Аудіо|*.mp3;*.flac;*.wav;*.ogg;*.m4a;*.aac;*.opus|Усі файли|*.*" };
        if (dlg.ShowDialog() == true) OpenMedia(dlg.FileName);
    }

    public void PlayPrev()
    {
        if (_playlist.Count < 2 || _currentIndex <= 0) return;
        _currentIndex--;
        OpenMedia(_playlist[_currentIndex], rebuildPlaylist: false);
    }

    public void PlayNext()
    {
        if (_playlist.Count < 2 || _currentIndex < 0) return;
        if (_isAudioMode && Settings.ShuffleAudio)
        {
            int next = Random.Shared.Next(_playlist.Count - 1);
            if (next >= _currentIndex) next++;
            _currentIndex = next;
            OpenMedia(_playlist[_currentIndex], rebuildPlaylist: false);
            return;
        }
        if (_currentIndex >= _playlist.Count - 1) return;
        _currentIndex++;
        OpenMedia(_playlist[_currentIndex], rebuildPlaylist: false);
    }

    public void ToggleShuffle()
    {
        Settings.ShuffleAudio = !Settings.ShuffleAudio;
        Settings.Save();
        _hud?.SetShuffleUi(Settings.ShuffleAudio);
    }

    private void CheckAudioAutoNext()
    {
        if (!_isAudioMode || Settings.LoopVideo || _playlist.Count < 2) return;
        if ((DateTime.UtcNow - _lastAutoNext).TotalSeconds < 2.5) return;
        if (_mpv != null && _mpv.IsPaused && _hud?.IsAtTrackEnd() == true)
        {
            _lastAutoNext = DateTime.UtcNow;
            _hud.ResetTimeline();
            PlayNext();
            if (_mpv.IsPaused) _mpv.TogglePause();
        }
    }

    private void VideoPanel_MouseDown(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (e.Button != System.Windows.Forms.MouseButtons.Left) return;
        Dispatcher.Invoke(() =>
        {
            _hud?.CommitAndClearSpeedFocus();
            Keyboard.ClearFocus();
            Focus();
            TogglePlayPause();
            ShowHudAndResetTimer();
        });
    }

    public void TogglePlayPause()
    {
        if (_mpv == null) return;
        _mpv.TogglePause();
        _hud?.SetPlayState(_mpv.IsPaused);
        if (_mpv.IsPaused) ShowHudAndResetTimer();
    }

    public void ToggleLoop() { Settings.LoopVideo = !Settings.LoopVideo; if (_mpv != null) _mpv.LoopEnabled = Settings.LoopVideo; _hud?.SetLoopUi(Settings.LoopVideo); }
    public void ToggleMute()
    {
        if (_mpv == null) return;
        _mpv.ToggleMute();
        _hud?.SetMuteState(_mpv.IsMuted);
    }

    public void SeekTo(double seconds)
    {
        if (_mpv == null) return;
        _ignoreTimelineUntil = DateTime.UtcNow.AddMilliseconds(300);
        _mpv.Position = seconds;
    }

    public void SeekRelativeStep(int direction) =>
        _mpv?.SeekRelative(direction * Settings.SeekStepSeconds);

    public void SetSpeed(double val, bool resyncIfNeeded = true)
    {
        double oldSpeed = _currentSpeed;
        double clamped = Math.Round(Math.Clamp(val, 0.1, 32.0), 2);
        _currentSpeed = clamped;

        if (_mpv != null)
        {
            _mpv.Speed = clamped;
            if (resyncIfNeeded && ShouldResync(oldSpeed, clamped))
                _mpv.ResyncAudioVideo();
        }
        _hud?.SyncSpeedUi(clamped);
    }

    public void OnSpeedDragFinished()
    {
        if (_mpv != null && _currentSpeed <= 4.0)
            _mpv.ResyncAudioVideo();
    }

    private static bool ShouldResync(double oldSpeed, double newSpeed) =>
        (oldSpeed > 2.0 && newSpeed < oldSpeed) || (oldSpeed < 0.3 && newSpeed >= 0.3);

    public void SetVolume(int vol, bool updateUi = true)
    {
        int clamped = Math.Clamp(vol, 0, 500);
        Settings.LastVolume = clamped;
        if (_mpv != null)
        {
            _mpv.Volume = clamped;
            if (clamped > 0 && _mpv.IsMuted)
            {
                _mpv.IsMuted = false;
                _hud?.SetMuteState(false);
            }
        }
        if (updateUi) _hud?.SyncVolumeUi(clamped);
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (_mpv == null || _hud == null) return;
        if (!_hud.IsDraggingTimeline && DateTime.UtcNow >= _ignoreTimelineUntil)
            _hud.UpdateTimeline(_mpv.Position, _mpv.Duration);
        _hud.SetPlayState(_mpv.IsPaused);

        _media?.SetStatus(_currentPath == null
            ? global::Windows.Media.MediaPlaybackStatus.Closed
            : (_isImageMode || _mpv.IsPaused ? global::Windows.Media.MediaPlaybackStatus.Paused : global::Windows.Media.MediaPlaybackStatus.Playing));

        if (!_isImageMode && !_isAudioMode && (DateTime.UtcNow - _lastSubCheck).TotalSeconds >= 1)
        {
            _lastSubCheck = DateTime.UtcNow;
            _hud.SetSubtitlesActive(_mpv.SubtitlesActive);
        }

        if (Settings.RememberPosition && !_mpv.IsPaused && (DateTime.UtcNow - _lastPosSave).TotalSeconds >= 30)
        {
            _lastPosSave = DateTime.UtcNow;
            SaveCurrentPosition();
        }
    }

    public void HandleUserMouseMove()
    {
        var current = System.Windows.Forms.Cursor.Position;
        if (Math.Abs(current.X - _lastScreenCursor.X) < 6 && Math.Abs(current.Y - _lastScreenCursor.Y) < 6)
            return;

        _lastScreenCursor = current;
        ShowHudAndResetTimer();
    }

    public void ShowHudAndResetTimer()
    {
        ShowCursorIfHidden();
        _hud?.SetBarsVisible(true);

        _idleTimer.Stop();
        _idleTimer.Interval = TimeSpan.FromSeconds(Settings.AutoHideSeconds);
        if (_mpv != null && !_mpv.IsPaused && _hud?.IsSettingsOpen != true)
            _idleTimer.Start();
    }

    private void HideHud()
    {
        _idleTimer.Stop();
        if (_mpv == null || _mpv.IsPaused || _hud?.IsSettingsOpen == true) return;
        if (_hud?.IsPointerOverControls == true) { _idleTimer.Start(); return; }

        _lastScreenCursor = System.Windows.Forms.Cursor.Position;
        _hud?.SetBarsVisible(false);
        HideCursorIfVisible();
    }

    private void HideCursorIfVisible()
    {
        if (_cursorHidden) return;
        System.Windows.Forms.Cursor.Hide();
        _cursorHidden = true;
    }

    private void ShowCursorIfHidden()
    {
        if (!_cursorHidden) return;
        System.Windows.Forms.Cursor.Show();
        _cursorHidden = false;
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e) => HandleUserMouseMove();

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) &&
            e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            OpenMedia(files[0]);
        }
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e) => HandleKeyDown(e);

    public void HandleKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (_hud?.IsCapturingHotkey == true || Keyboard.FocusedElement is System.Windows.Controls.TextBox)
            return;

        Key key = e.Key;

        if (key == Key.Escape && _isFullscreen) { ToggleFullscreen(); e.Handled = true; }
        else if (key == Settings.GetKey("PlayPause")) { TogglePlayPause(); e.Handled = true; }
        else if (key == Settings.GetKey("Mute")) { ToggleMute(); e.Handled = true; }
        else if (key == Settings.GetKey("Fullscreen")) { ToggleFullscreen(); e.Handled = true; }
        else if (key == Settings.GetKey("SeekBack")) { SeekRelativeStep(-1); e.Handled = true; }
        else if (key == Settings.GetKey("SeekForward")) { SeekRelativeStep(1); e.Handled = true; }
        else if (key == Settings.GetKey("FrameBack")) { _mpv?.FrameBackStep(); e.Handled = true; }
        else if (key == Settings.GetKey("FrameForward")) { _mpv?.FrameStep(); e.Handled = true; }
        else if (key == Settings.GetKey("VolumeUp")) { SetVolume((int)Math.Round(Settings.LastVolume) + 1); e.Handled = true; }
        else if (key == Settings.GetKey("VolumeDown")) { SetVolume((int)Math.Round(Settings.LastVolume) - 1); e.Handled = true; }
        else if (key == Settings.GetKey("PrevFile")) { PlayPrev(); e.Handled = true; }
        else if (key == Settings.GetKey("NextFile")) { PlayNext(); e.Handled = true; }
        else if (key == Settings.GetKey("SpeedDown")) { SetSpeed(_currentSpeed - 0.1, resyncIfNeeded: true); e.Handled = true; }
        else if (key == Settings.GetKey("SpeedUp")) { SetSpeed(_currentSpeed + 0.1, resyncIfNeeded: true); e.Handled = true; }
        else if (key == Settings.GetKey("SpeedReset")) { SetSpeed(1.0, resyncIfNeeded: true); e.Handled = true; }
        else if (key == Settings.GetKey("Shuffle")) { if (_isAudioMode) ToggleShuffle(); e.Handled = true; }
        else if (key == Settings.GetKey("Repeat")) { if (_mpv != null && !_isImageMode) ToggleLoop(); e.Handled = true; }

        ShowHudAndResetTimer();
    }

    public void ToggleMaximize()
    {
        if (_isFullscreen) { ToggleFullscreen(); return; }
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    public void ToggleFullscreen()
    {
        if (!_isFullscreen)
        {
            _prevWindowState = WindowState;
            _savedChrome ??= WindowChrome.GetWindowChrome(this);
            _isFullscreen = true;

            WindowState = WindowState.Normal;
            WindowChrome.SetWindowChrome(this, null);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;

            _hud?.SetWindowMode(true, true);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, SyncHudBounds);
            ShowHudAndResetTimer();
        }
        else
        {
            _isFullscreen = false;

            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            if (_savedChrome != null)
                WindowChrome.SetWindowChrome(this, _savedChrome);
            WindowState = _prevWindowState;

            _hud?.SetWindowMode(WindowState == WindowState.Maximized, false);
            ShowCursorIfHidden();
            _hud?.SetBarsVisible(true);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, SyncHudBounds);
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        ShowCursorIfHidden();
        SaveCurrentPosition(false);
        SaveWindowState();
        SaveWindowState();
        Settings.Save();
        _uiTimer.Stop();
        _restoreHudTimer.Stop();
        _media?.Dispose();
        _mpv?.Dispose();
    }

    private void RestoreWindowState()
    {
        if (Settings.WindowWidth.HasValue && Settings.WindowWidth.Value >= 200)
            Width = Settings.WindowWidth.Value;
        if (Settings.WindowHeight.HasValue && Settings.WindowHeight.Value >= 200)
            Height = Settings.WindowHeight.Value;

        if (Settings.WindowLeft.HasValue && Settings.WindowTop.HasValue)
        {
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            double l = Math.Max(vLeft, Math.Min(Settings.WindowLeft.Value, vRight - Math.Min(Width, 300)));
            double t = Math.Max(vTop, Math.Min(Settings.WindowTop.Value, vBottom - Math.Min(Height, 200)));
            Left = l;
            Top = t;
        }

        if (Settings.WindowMaximized)
            WindowState = WindowState.Maximized;
    }

    private void SaveWindowState()
    {
        if (_isFullscreen) return;

        Settings.WindowMaximized = (WindowState == WindowState.Maximized);
        if (WindowState == WindowState.Normal)
        {
            Settings.WindowLeft = Left;
            Settings.WindowTop = Top;
            Settings.WindowWidth = Width;
            Settings.WindowHeight = Height;
        }
        else if (RestoreBounds.Width >= 200 && RestoreBounds.Height >= 200)
        {
            Settings.WindowLeft = RestoreBounds.Left;
            Settings.WindowTop = RestoreBounds.Top;
            Settings.WindowWidth = RestoreBounds.Width;
            Settings.WindowHeight = RestoreBounds.Height;
        }
    }

    public void SetImageZoomPercent(double percent)
    {
        if (!_isImageMode) return;
        _imageZoom = Math.Clamp(Math.Round(percent), 1.0, 500.0);
        double mpvZoom = Math.Log2(_imageZoom / 100.0);
        _mpv?.SetOption("video-zoom", mpvZoom.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _hud?.UpdateZoomUi(_imageZoom);
    }

    public void AdjustImageZoom(int delta)
    {
        if (!_isImageMode || _hud?.IsSettingsOpen == true) return;
        double step = _imageZoom < 25 ? 5.0 : 10.0;
        SetImageZoomPercent(_imageZoom + (delta > 0 ? step : -step));
    }

    private void Window_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (HandleMouseWheel(e.Delta))
            e.Handled = true;
    }

    // Колесо миші: у фото — масштаб, у відео/аудіо — гучність (крок 5%)
    private const int WheelVolumeStep = 5;

    public bool HandleMouseWheel(int delta)
    {
        if (delta == 0 || _hud?.IsSettingsOpen == true) return false;

        if (_isImageMode)
        {
            AdjustImageZoom(delta);
            return true;
        }

        if (_mpv == null) return false;

        int current = (int)Math.Round(Settings.LastVolume);
        SetVolume(current + (delta > 0 ? WheelVolumeStep : -WheelVolumeStep));
        ShowHudAndResetTimer();
        return true;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    private static readonly IntPtr HWND_BOTTOM = new(1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private int _pinMode;
    private bool _pinHookAdded;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct WINDOWPOS
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x, y, cx, cy;
        public uint flags;
    }

    private IntPtr PinWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
                if (msg == 0x0047 && _hud != null && WindowState == WindowState.Normal)
        {
            var wp = System.Runtime.InteropServices.Marshal.PtrToStructure<WINDOWPOS>(lParam);
            var hudHwnd = new System.Windows.Interop.WindowInteropHelper(_hud).Handle;
            if (hudHwnd != IntPtr.Zero && wp.cx >= 200 && wp.cy >= 200)
                SetWindowPos(hudHwnd, IntPtr.Zero, wp.x, wp.y, wp.cx, wp.cy, 0x0004 | 0x0010);
        }
        if (msg == 0x0046 && _pinMode == 2)
        {
            var wp = System.Runtime.InteropServices.Marshal.PtrToStructure<WINDOWPOS>(lParam);
            if ((wp.flags & 0x0004u) == 0)
            {
                wp.hwndInsertAfter = HWND_BOTTOM;
                System.Runtime.InteropServices.Marshal.StructureToPtr(wp, lParam, true);
            }
        }
        return IntPtr.Zero;
    }

    public void SetPinMode(int mode)
    {
        _pinMode = mode;
        if (!_pinHookAdded)
        {
            var src = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            src?.AddHook(PinWndProc);
            _pinHookAdded = true;
        }
        if (mode == 1)
        {
            Topmost = true;
            if (_hud != null) _hud.Topmost = true;
        }
        else if (mode == 2)
        {
            Topmost = false;
            if (_hud != null) _hud.Topmost = false;
            _hud?.EnsurePinHook();
            var hudHwnd = _hud != null ? new System.Windows.Interop.WindowInteropHelper(_hud).Handle : IntPtr.Zero;
            if (hudHwnd != IntPtr.Zero)
                SetWindowPos(hudHwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
                SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        else
        {
            Topmost = false;
            if (_hud != null) _hud.Topmost = false;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (!_pinHookAdded)
        {
            var src = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            src?.AddHook(PinWndProc);
            _pinHookAdded = true;
        }
    }

    private List<string>? TryGetExplorerOrder(string dir)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType == null) return null;
            dynamic? shell = Activator.CreateInstance(shellType);
            if (shell == null) return null;

            string targetDir = Path.GetFullPath(dir).TrimEnd('\\');
            foreach (dynamic win in shell.Windows())
            {
                try
                {
                    string? folderPath = win?.Document?.Folder?.Self?.Path as string;
                    if (string.IsNullOrEmpty(folderPath)) continue;
                    if (!string.Equals(Path.GetFullPath(folderPath).TrimEnd('\\'), targetDir, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var ordered = new List<string>();
                    foreach (dynamic item in win.Document.Folder.Items())
                    {
                        string? itemPath = item?.Path as string;
                        if (!string.IsNullOrEmpty(itemPath) &&
                            File.Exists(itemPath) &&
                            MediaExtensions.Contains(Path.GetExtension(itemPath)))
                        {
                            ordered.Add(itemPath);
                        }
                    }
                    if (ordered.Count > 0) return ordered;
                }
                catch { }
            }
        }
        catch { }
        return null;
    }
}
