using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Luma;

public partial class HudWindow : Window
{
    private static readonly Geometry PlayGeo = Geometry.Parse("M 3,2 L 13,8 L 3,14 Z");
    private static readonly Geometry PauseGeo = Geometry.Parse("M 3,2 L 6.5,2 L 6.5,14 L 3,14 Z M 9.5,2 L 13,2 L 13,14 L 9.5,14 Z");
    private static readonly Geometry SoundOnGeo = Geometry.Parse("M 14.9,9.2 A 4.2,4.2 0 0 1 14.9,14.8 M 17.0,6.8 A 7.4,7.4 0 0 1 17.0,17.2 M 19.0,4.3 A 10.6,10.6 0 0 1 19.0,19.7");
    private static readonly Geometry SoundMutedGeo = Geometry.Parse("M 16.2,9.2 L 21.8,14.8 M 21.8,9.2 L 16.2,14.8");
    private static readonly Geometry MaximizeGeo = Geometry.Parse("M 0.5,0.5 L 9.5,0.5 L 9.5,9.5 L 0.5,9.5 Z");
    private static readonly Geometry RestoreGeo = Geometry.Parse("M 2.5,2.5 L 2.5,0.5 L 9.5,0.5 L 9.5,7.5 L 7.5,7.5 M 0.5,2.5 L 7.5,2.5 L 7.5,9.5 L 0.5,9.5 Z");
    private static readonly Geometry FullscreenEnterGeo = Geometry.Parse("M 1,6 L 1,1 L 6,1 L 6,2.6 L 2.6,2.6 L 2.6,6 Z M 10,1 L 15,1 L 15,6 L 13.4,6 L 13.4,2.6 L 10,2.6 Z M 1,10 L 2.6,10 L 2.6,13.4 L 6,13.4 L 6,15 L 1,15 Z M 13.4,10 L 15,10 L 15,15 L 10,15 L 10,13.4 L 13.4,13.4 Z");
    private static readonly Geometry FullscreenExitGeo = Geometry.Parse("M 4.4,1 L 6,1 L 6,6 L 1,6 L 1,4.4 L 4.4,4.4 Z M 10,1 L 11.6,1 L 11.6,4.4 L 15,4.4 L 15,6 L 10,6 Z M 1,10 L 6,10 L 6,15 L 4.4,15 L 4.4,11.6 L 1,11.6 Z M 10,10 L 15,10 L 15,11.6 L 11.6,11.6 L 11.6,15 L 10,15 Z");

    private static readonly (string Action, string Label)[] HotkeyItems =
    {
        ("PlayPause", "Пауза / Старт"),
        ("Mute", "Вимкнути звук (Mute)"),
        ("Fullscreen", "Повний екран"),
        ("SeekBack", "Перемотка назад"),
        ("SeekForward", "Перемотка вперед"),
        ("FrameBack", "Кадр назад"),
        ("FrameForward", "Кадр вперед"),
        ("VolumeUp", "Гучність +1%"),
        ("VolumeDown", "Гучність -1%"),
        ("PrevFile", "Попереднє відео"),
        ("NextFile", "Наступне відео"),
        ("SpeedDown", "Швидкість -0.1x"),
        ("SpeedUp", "Швидкість +0.1x"),
        ("SpeedReset", "Швидкість 1.0x"),
        ("Shuffle", "\u0412\u0438\u043f\u0430\u0434\u043a\u043e\u0432\u0438\u0439 \u043f\u043e\u0440\u044f\u0434\u043e\u043a"),
        ("Repeat", "\u041f\u043e\u0432\u0442\u043e\u0440")
    };

    private readonly MainWindow _main;
    private readonly Dictionary<string, System.Windows.Controls.Button> _hotkeyButtons = new();
    private string? _capturingAction;
    private bool _isReady;

    public bool IsDraggingTimeline { get; private set; }
    public bool IsSettingsOpen => SettingsDrawer.Visibility == Visibility.Visible;
    public bool IsCapturingHotkey => _capturingAction != null;

    public HudWindow(MainWindow main)
    {
        _main = main;
        InitializeComponent();
        BuildHotkeysUi();
    }

    public void SetWindowMode(bool isMaximized, bool isFullscreen)
    {
        bool expanded = isMaximized || isFullscreen;
        MaximizeIcon.Data = expanded ? RestoreGeo : MaximizeGeo;
        MaximizeBtn.ToolTip = expanded ? "Згорнути у вікно" : "Розгорнути";
        FullscreenIcon.Data = isFullscreen ? FullscreenExitGeo : FullscreenEnterGeo;
        FullscreenBtn.ToolTip = isFullscreen ? "Вийти з повного екрана (F / Esc)" : "Повний екран (F)";
        ResizeGrips.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ResizeGrip_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement el && int.TryParse(el.Tag?.ToString(), out int hitTest))
        {
            e.Handled = true;
            _main.BeginResize(hitTest);
        }
    }

    private void BuildHotkeysUi()
    {
        HotkeysList.Children.Clear();
        _hotkeyButtons.Clear();

        foreach (var (action, label) in HotkeyItems)
        {
            var row = new System.Windows.Controls.DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var btn = new System.Windows.Controls.Button
            {
                MinWidth = 74,
                Padding = new Thickness(8, 3, 8, 3),
                FontSize = 11,
                Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#24FFFFFF")),
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Focusable = false,
                Tag = action
            };
            btn.Click += HotkeyButton_Click;
            System.Windows.Controls.DockPanel.SetDock(btn, System.Windows.Controls.Dock.Right);

            var text = new System.Windows.Controls.TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#D1D5DB")),
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };

            row.Children.Add(btn);
            row.Children.Add(text);
            HotkeysList.Children.Add(row);
            _hotkeyButtons[action] = btn;
        }
    }

    private void RefreshHotkeyButtons()
    {
        foreach (var (action, btn) in _hotkeyButtons)
        {
            bool isCapturing = _capturingAction == action;
            btn.Content = isCapturing ? "Натисніть..." : FormatKeyName(_main.Settings.GetKey(action));
            btn.Background = isCapturing
                ? (System.Windows.Media.Brush)Resources["AccentBrush"]
                : new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#24FFFFFF"));
        }
    }

    private static string FormatKeyName(Key key) => key switch
    {
        Key.Space => "Пробіл",
        Key.Left => "←",
        Key.Right => "→",
        Key.Up => "↑",
        Key.Down => "↓",
        Key.OemComma => ", (б)",
        Key.OemPeriod => ". (ю)",
        Key.OemOpenBrackets => "[ (х)",
        Key.OemCloseBrackets => "] (ї)",
        Key.Back => "Backspace",
        Key.PageUp => "PgUp",
        Key.PageDown => "PgDn",
        _ => key.ToString()
    };

    private void HotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string action)
        {
            CommitAndClearSpeedFocus();
            _capturingAction = _capturingAction == action ? null : action;
            RefreshHotkeyButtons();
        }
    }

    private void CancelHotkeyCapture()
    {
        if (_capturingAction == null) return;
        _capturingAction = null;
        RefreshHotkeyButtons();
    }

    private void ResetHotkeys_Click(object sender, RoutedEventArgs e)
    {
        _capturingAction = null;
        _main.Settings.ResetHotkeys();
        _main.Settings.Save();
        RefreshHotkeyButtons();
    }

    private void SetDefaultPlayer_Click(object sender, RoutedEventArgs e)
    {
        bool isEn = _main.Settings.Language == "en";
        string message = isEn
            ? "Luma will be registered in Windows as a player for video, audio and photos. Then the Windows Default apps page will open: under Video player, Music player and Photo viewer, choose Luma from the list. Continue?"
            : "Luma \u0431\u0443\u0434\u0435 \u0437\u0430\u0440\u0435\u0454\u0441\u0442\u0440\u043e\u0432\u0430\u043d\u043e \u0443 Windows \u044f\u043a \u043f\u0440\u043e\u0433\u0440\u0430\u0432\u0430\u0447 \u0434\u043b\u044f \u0432\u0456\u0434\u0435\u043e, \u0430\u0443\u0434\u0456\u043e \u0442\u0430 \u0444\u043e\u0442\u043e. \u041f\u0456\u0441\u043b\u044f \u0446\u044c\u043e\u0433\u043e \u0432\u0456\u0434\u043a\u0440\u0438\u0454\u0442\u044c\u0441\u044f \u0441\u0442\u043e\u0440\u0456\u043d\u043a\u0430 Windows \u00ab\u041f\u0440\u043e\u0433\u0440\u0430\u043c\u0438 \u0437\u0430 \u0437\u0430\u043c\u043e\u0432\u0447\u0443\u0432\u0430\u043d\u043d\u044f\u043c\u00bb: \u0443 \u0440\u043e\u0437\u0434\u0456\u043b\u0430\u0445 \u00ab\u0412\u0456\u0434\u0435\u043e\u043f\u0440\u043e\u0433\u0440\u0430\u0432\u0430\u0447\u00bb, \u00ab\u041c\u0443\u0437\u0438\u0447\u043d\u0438\u0439 \u043f\u0440\u043e\u0433\u0440\u0430\u0432\u0430\u0447\u00bb \u0456 \u00ab\u0417\u0430\u0441\u0456\u0431 \u043f\u0435\u0440\u0435\u0433\u043b\u044f\u0434\u0443 \u0444\u043e\u0442\u043e\u0433\u0440\u0430\u0444\u0456\u0439\u00bb \u0432\u0438\u0431\u0435\u0440\u0456\u0442\u044c Luma \u0437\u0456 \u0441\u043f\u0438\u0441\u043a\u0443. \u041f\u0440\u043e\u0434\u043e\u0432\u0436\u0438\u0442\u0438?";

        var answer = System.Windows.MessageBox.Show(this, message, "Luma",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
        if (answer != System.Windows.MessageBoxResult.Yes) return;

        if (FileAssociations.Register())
        {
            FileAssociations.OpenDefaultAppsPage();
        }
        else
        {
            System.Windows.MessageBox.Show(this,
                isEn ? "Could not register Luma in Windows." : "\u041d\u0435 \u0432\u0434\u0430\u043b\u043e\u0441\u044f \u0437\u0430\u0440\u0435\u0454\u0441\u0442\u0440\u0443\u0432\u0430\u0442\u0438 Luma \u0443 Windows.",
                "Luma", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private void ApplyAccentColor(string hex)
    {
        _main.Settings.AccentColor = hex;
        Resources["AccentBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));
        RefreshAccentUi();
        RefreshHotkeyButtons();
    }

    public void ApplySettings(PlayerSettings s)
    {
        _isReady = false;
        Resources["AccentBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(s.AccentColor));
        RefreshAccentUi();
        OpacitySlider.Value = s.PanelOpacity;
        OpacityValText.Text = $"{(int)Math.Round(s.PanelOpacity * 100)}%";

        HideDelaySlider.Value = s.AutoHideSeconds;
        HideDelayValText.Text = $"{s.AutoHideSeconds} {Sec()}";

        SeekStepSlider.Value = s.SeekStepSeconds;
        SeekStepValText.Text = $"{s.SeekStepSeconds} {Sec()}";
        SeekBackBtn.Content = $"-{s.SeekStepSeconds}{Sec()}";
        SeekForwardBtn.Content = $"+{s.SeekStepSeconds}{Sec()}";

        ShowSpeedCheck.IsChecked = s.ShowSpeedControls;
        ShowVolumeCheck.IsChecked = s.ShowVolumeSlider;
        ShowSeekCheck.IsChecked = s.ShowSeekButtons;
        RememberPosCheck.IsChecked = s.RememberPosition;
        SetLoopUi(s.LoopVideo);
        SetShuffleUi(s.ShuffleAudio);
        Loaded += (_, _) => { ApplyLanguage(_main.Settings.Language); if (!_hasMedia) RefreshCleanTabsUi(); };

        VolumeSlider.Value = s.LastVolume;
        VolumeText.Text = $"{(int)Math.Round(s.LastVolume)}%";

        TopBar.Opacity = s.PanelOpacity;
        BottomBar.Opacity = s.PanelOpacity;
        SettingsDrawer.Opacity = s.PanelOpacity;
        SpeedPanel.Visibility = s.ShowSpeedControls ? Visibility.Visible : Visibility.Collapsed;
        VolumePanel.Visibility = s.ShowVolumeSlider ? Visibility.Visible : Visibility.Collapsed;
        SetSeekButtonsVisible(s.ShowSeekButtons);
        RefreshHotkeyButtons();
        _isReady = true;
    }

    public void SetBarsVisible(bool visible)
    {
        var vis = visible ? Visibility.Visible : Visibility.Collapsed;
        TopBar.Visibility = vis;
        BottomBar.Visibility = vis;
    }

    public void HideEmptyHint() => EmptyHint.Visibility = Visibility.Collapsed;
    public void SetTitle(string text) => TitleText.Text = text;
    public void SetPlayState(bool isPaused) => PlayPauseIcon.Data = isPaused ? PlayGeo : PauseGeo;

    public void SetMuteState(bool isMuted)
    {
        MuteIcon.Data = isMuted ? SoundMutedGeo : SoundOnGeo;
        VolumeText.Opacity = isMuted ? 0.45 : 1.0;
    }

    public void UpdateTimeline(double pos, double duration)
    {
        if (IsDraggingTimeline || duration <= 0) return;
        TimelineSlider.Maximum = duration;
        TimelineSlider.Value = Math.Clamp(pos, 0, duration);
        CurrentTimeText.Text = FormatTime(pos);
        TotalTimeText.Text = FormatTime(duration);
    }

    public void SyncSpeedUi(double speed)
    {
        _isReady = false;
        SpeedSlider.Value = speed;
        SpeedInput.Text = speed.ToString("0.0#", CultureInfo.InvariantCulture);
        _isReady = true;
    }

    public void SyncVolumeUi(int vol)
    {
        _isReady = false;
        VolumeSlider.Value = vol;
        VolumeText.Text = $"{vol}%";
        _isReady = true;
    }

    private static string FormatTime(double seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return ts.TotalHours >= 1 ? ts.ToString(@"hh\:mm\:ss") : ts.ToString(@"mm\:ss");
    }

    public void CommitAndClearSpeedFocus()
    {
        if (!SpeedInput.IsKeyboardFocusWithin) return;
        ApplySpeedInput();
        ClearInputFocus();
    }

    private void ClearInputFocus()
    {
        Keyboard.ClearFocus();
        FocusManager.SetFocusedElement(this, null);
    }

    private void Hud_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_capturingAction != null)
            CancelHotkeyCapture();

        if (SpeedInput.IsKeyboardFocusWithin && !SpeedInput.IsMouseOver)
            CommitAndClearSpeedFocus();
    }

    private void Hud_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_capturingAction == null) return;
        e.Handled = true;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            CancelHotkeyCapture();
            return;
        }
        if (key is Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
            return;

        _main.Settings.SetKey(_capturingAction, key);
        _main.Settings.Save();
        _capturingAction = null;
        RefreshHotkeyButtons();
    }

    private static void UpdateSliderFromMouse(System.Windows.Controls.Slider slider, System.Windows.Input.MouseEventArgs e)
    {
        if (slider.ActualWidth <= 0) return;
        double ratio = Math.Clamp(e.GetPosition(slider).X / slider.ActualWidth, 0.0, 1.0);
        double val = slider.Minimum + ratio * (slider.Maximum - slider.Minimum);
        if (slider.IsSnapToTickEnabled && slider.TickFrequency > 0)
            val = Math.Round(val / slider.TickFrequency) * slider.TickFrequency;
        slider.Value = Math.Clamp(val, slider.Minimum, slider.Maximum);
    }

    private void DragSlider_Down(object sender, MouseButtonEventArgs e)
    {
        if (sender is not System.Windows.Controls.Slider slider) return;
        slider.CaptureMouse();
        UpdateSliderFromMouse(slider, e);
        e.Handled = true;
    }

    private void DragSlider_Move(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is System.Windows.Controls.Slider slider && slider.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
            UpdateSliderFromMouse(slider, e);
    }

    private void DragSlider_Up(object sender, MouseButtonEventArgs e)
    {
        if (sender is System.Windows.Controls.Slider slider && slider.IsMouseCaptured)
            slider.ReleaseMouseCapture();
    }

    private void SpeedSlider_Up(object sender, MouseButtonEventArgs e)
    {
        DragSlider_Up(sender, e);
        _main.OnSpeedDragFinished();
    }

    private void Timeline_Down(object sender, MouseButtonEventArgs e)
    {
        IsDraggingTimeline = true;
        TimelineSlider.CaptureMouse();
        UpdateSliderFromMouse(TimelineSlider, e);
        CurrentTimeText.Text = FormatTime(TimelineSlider.Value);
        e.Handled = true;
    }

    private void Timeline_Move(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!IsDraggingTimeline || !TimelineSlider.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
        UpdateSliderFromMouse(TimelineSlider, e);
        CurrentTimeText.Text = FormatTime(TimelineSlider.Value);
    }

    private void Timeline_Up(object sender, MouseButtonEventArgs e)
    {
        if (!IsDraggingTimeline) return;
        if (TimelineSlider.IsMouseCaptured) TimelineSlider.ReleaseMouseCapture();
        double target = TimelineSlider.Value;
        IsDraggingTimeline = false;
        _main.SeekTo(target);
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) _main.ToggleMaximize();
        else _main.DragMoveSafe();
    }

    private void Hud_MouseMove(object sender, System.Windows.Input.MouseEventArgs e) => _main.HandleUserMouseMove();
    private void Hud_KeyDown(object sender, System.Windows.Input.KeyEventArgs e) => _main.HandleKeyDown(e);

    private void Hud_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) &&
            e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            _main.OpenMedia(files[0]);
        }
    }

    public void RefreshAccentUi() { SetLoopUi(_main.Settings.LoopVideo); }
    public void SetLoopUi(bool enabled)
    {
        LoopBtn.ClearValue(System.Windows.Controls.Control.BackgroundProperty);
        LoopBtn.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);

        var brush = enabled
            ? (System.Windows.Media.Brush)Resources["AccentBrush"]
            : new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E5E7EB"));

        LoopIcon.Stroke = brush;
    }

    public void SetSeekButtonsVisible(bool visible)
    {
        var vis = visible ? Visibility.Visible : Visibility.Collapsed;
        SeekBackBtn.Visibility = vis;
        SeekForwardBtn.Visibility = vis;
    }

    private void Loop_Click(object sender, RoutedEventArgs e) => _main.ToggleLoop();
    private void OpenFile_Click(object sender, RoutedEventArgs e) => _main.OpenFileDialog();
    private void PrevFile_Click(object sender, RoutedEventArgs e) => _main.PlayPrev();
    private void NextFile_Click(object sender, RoutedEventArgs e) => _main.PlayNext();
    private void PlayPause_Click(object sender, RoutedEventArgs e) => _main.TogglePlayPause();
    private void SeekBack_Click(object sender, RoutedEventArgs e) => _main.SeekRelativeStep(-1);
    private void SeekForward_Click(object sender, RoutedEventArgs e) => _main.SeekRelativeStep(1);
    private void Mute_Click(object sender, RoutedEventArgs e) => _main.ToggleMute();
    private void VolumeMinus_Click(object sender, RoutedEventArgs e) => _main.SetVolume((int)Math.Round(VolumeSlider.Value) - 1);
    private void VolumePlus_Click(object sender, RoutedEventArgs e) => _main.SetVolume((int)Math.Round(VolumeSlider.Value) + 1);
    private void Fullscreen_Click(object sender, RoutedEventArgs e) => _main.ToggleFullscreen();
    private void Minimize_Click(object sender, RoutedEventArgs e) => _main.WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => _main.ToggleMaximize();
    private void Close_Click(object sender, RoutedEventArgs e) => _main.Close();

    private void SpeedMinus_Click(object sender, RoutedEventArgs e)
    {
        ClearInputFocus();
        _main.SetSpeed(SpeedSlider.Value - 0.1, resyncIfNeeded: true);
    }

    private void SpeedPlus_Click(object sender, RoutedEventArgs e)
    {
        ClearInputFocus();
        _main.SetSpeed(SpeedSlider.Value + 0.1, resyncIfNeeded: true);
    }

    private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isReady) return;
        double val = Math.Round(e.NewValue, 1);
        SpeedInput.Text = val.ToString("0.0", CultureInfo.InvariantCulture);
        _main.SetSpeed(val, resyncIfNeeded: false);
    }

    private void SpeedPreset_Click(object sender, RoutedEventArgs e)
    {
        ClearInputFocus();
        if (sender is System.Windows.Controls.Button btn && double.TryParse(btn.Tag?.ToString(),
            CultureInfo.InvariantCulture, out double speed))
        {
            _main.SetSpeed(speed, resyncIfNeeded: true);
        }
    }

    private void ApplySpeedInput()
    {
        string raw = SpeedInput.Text.Trim().Replace(',', '.');
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
        {
            double clamped = Math.Round(Math.Clamp(parsed, 0.1, 32.0), 2);
            if (Math.Abs(clamped - _main.CurrentSpeed) > 0.001)
                _main.SetSpeed(clamped, resyncIfNeeded: true);
            else
                SpeedInput.Text = clamped.ToString("0.0#", CultureInfo.InvariantCulture);
        }
        else
        {
            SpeedInput.Text = _main.CurrentSpeed.ToString("0.0#", CultureInfo.InvariantCulture);
        }
    }

    private void SpeedInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplySpeedInput();
            ClearInputFocus();
            _main.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            SpeedInput.Text = _main.CurrentSpeed.ToString("0.0#", CultureInfo.InvariantCulture);
            ClearInputFocus();
            e.Handled = true;
        }
    }

    private void SpeedInput_LostFocus(object sender, RoutedEventArgs e) => ApplySpeedInput();

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isReady) return;
        int vol = (int)Math.Round(e.NewValue);
        VolumeText.Text = $"{vol}%";
        _main.SetVolume(vol, updateUi: false);
    }

    private void ToggleSettings_Click(object sender, RoutedEventArgs e)
    {
        CancelHotkeyCapture();
        SettingsDrawer.Visibility = SettingsDrawer.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        _main.ShowHudAndResetTimer();
    }

    private void AccentColor_Click(object sender, RoutedEventArgs e)
    {
        if (!_isReady) return;
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string hex)
            ApplyAccentColor(hex);
    }

    private void CustomColor_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.ColorDialog { FullOpen = true };
        try { dlg.Color = System.Drawing.ColorTranslator.FromHtml(_main.Settings.AccentColor); } catch { }
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            string hex = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}";
            ApplyAccentColor(hex);
        }
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isReady) return;
        _main.Settings.PanelOpacity = e.NewValue;
        TopBar.Opacity = e.NewValue;
        BottomBar.Opacity = e.NewValue;
        SettingsDrawer.Opacity = e.NewValue;
        OpacityValText.Text = $"{(int)Math.Round(e.NewValue * 100)}%";
    }

    private void HideDelaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isReady) return;
        int sec = (int)Math.Round(e.NewValue);
        _main.Settings.AutoHideSeconds = sec;
        HideDelayValText.Text = $"{sec} {Sec()}";
    }

    private void SeekStepSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isReady) return;
        int sec = (int)Math.Round(e.NewValue);
        _main.Settings.SeekStepSeconds = sec;
        SeekStepValText.Text = $"{sec} {Sec()}";
        SeekBackBtn.Content = $"-{sec}{Sec()}";
        SeekForwardBtn.Content = $"+{sec}{Sec()}";
    }

    private void VisibilityOption_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isReady) return;
        bool editPhoto = _hasMedia ? _isImageMode : _cleanTab == 2;
        bool editAudio = _hasMedia ? _isAudioMode : _cleanTab == 1;
        if (editPhoto)
        {
            _main.Settings.PhotoShowZoomSlider = ShowZoomCheck.IsChecked == true;
        }
        else if (editAudio)
        {
            _main.Settings.AudioShowSpeedControls = ShowSpeedCheck.IsChecked == true;
            _main.Settings.AudioShowVolumeSlider = ShowVolumeCheck.IsChecked == true;
            _main.Settings.AudioShowSeekButtons = ShowSeekCheck.IsChecked == true;
        }
        else
        {
            _main.Settings.ShowSpeedControls = ShowSpeedCheck.IsChecked == true;
            _main.Settings.ShowVolumeSlider = ShowVolumeCheck.IsChecked == true;
            _main.Settings.ShowSeekButtons = ShowSeekCheck.IsChecked == true;
        }
        _main.Settings.Save();
        UpdateCompactLayout();
    }

    public void SetImageMode(bool isImage)
    {
        _isImageMode = isImage;
        _hasMedia = true;
        var mediaVis = isImage ? Visibility.Collapsed : Visibility.Visible;
        CurrentTimeText.Visibility = mediaVis;
        TimelineSlider.Visibility = mediaVis;
        TotalTimeText.Visibility = mediaVis;
        PlayPauseBtn.Visibility = mediaVis;
        LoopBtn.Visibility = mediaVis;

        if (isImage)
        {
            SeekBackBtn.Visibility = Visibility.Collapsed;
            SeekForwardBtn.Visibility = Visibility.Collapsed;
            SpeedPanel.Visibility = Visibility.Collapsed;
            VolumePanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            var seekVis = ShowSeekCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            SeekBackBtn.Visibility = seekVis;
            SeekForwardBtn.Visibility = seekVis;
            SpeedPanel.Visibility = ShowSpeedCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            VolumePanel.Visibility = ShowVolumeCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }
        UpdateCompactLayout();
    }

    private void Hud_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (TracksPopup.IsOpen) return;
        if (_main.HandleMouseWheel(e.Delta))
            e.Handled = true;
    }

    private bool _isImageMode;
    private bool _hasMedia;
    private int _pinMode;

    private void Hud_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateCompactLayout();

    public void UpdateCompactLayout()
    {
        double w = ActualWidth > 0 ? ActualWidth : Width; bool compact = w < 430;
        TracksBtn.Visibility = (_hasMedia && !_isImageMode && !_isAudioMode && !compact) ? Visibility.Visible : Visibility.Collapsed;
        if (TracksBtn.Visibility != Visibility.Visible) TracksPopup.IsOpen = false;
        OpenFileBtn.Visibility = (compact || _hasMedia) ? Visibility.Collapsed : Visibility.Visible;
        FullscreenBtn.Visibility = (compact && !_isImageMode) ? Visibility.Collapsed : Visibility.Visible;
        ZoomPanel.Visibility = (_isImageMode && !compact && _main.Settings.PhotoShowZoomSlider) ? Visibility.Visible : Visibility.Collapsed;
        System.Windows.Controls.Grid.SetColumnSpan(PlaybackPanel, compact ? 3 : 1);
        PlaybackPanel.HorizontalAlignment = compact ? System.Windows.HorizontalAlignment.Center : System.Windows.HorizontalAlignment.Left;

        if (_isImageMode)
        {
            SeekBackBtn.Visibility = Visibility.Collapsed;
            SeekForwardBtn.Visibility = Visibility.Collapsed;
            SpeedPanel.Visibility = Visibility.Collapsed;
            VolumePanel.Visibility = Visibility.Collapsed;
        }
        else if (compact)
        {
            SeekBackBtn.Visibility = Visibility.Collapsed;
            SeekForwardBtn.Visibility = Visibility.Collapsed;
            SpeedPanel.Visibility = Visibility.Collapsed;
            VolumePanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            var seekVis = ShowSeekCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            SeekBackBtn.Visibility = seekVis;
            SeekForwardBtn.Visibility = seekVis;
            SpeedPanel.Visibility = ShowSpeedCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            VolumePanel.Visibility = ShowVolumeCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // ===== Субтитри та звукові доріжки =====
    private static readonly Dictionary<string, string> LangAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ger"] = "deu", ["fre"] = "fra", ["chi"] = "zho", ["cze"] = "ces", ["dut"] = "nld", ["gre"] = "ell",
        ["ice"] = "isl", ["per"] = "fas", ["rum"] = "ron", ["slo"] = "slk", ["wel"] = "cym", ["arm"] = "hye",
        ["baq"] = "eus", ["geo"] = "kat", ["mac"] = "mkd", ["may"] = "msa", ["bur"] = "mya", ["alb"] = "sqi"
    };

    private static string? LanguageName(string? code, bool en)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        string c = LangAlias.TryGetValue(code, out var alias) ? alias : code;
        try
        {
            foreach (var culture in CultureInfo.GetCultures(CultureTypes.NeutralCultures))
            {
                if (culture.Equals(CultureInfo.InvariantCulture)) continue;
                if (culture.ThreeLetterISOLanguageName.Equals(c, StringComparison.OrdinalIgnoreCase) ||
                    culture.TwoLetterISOLanguageName.Equals(c, StringComparison.OrdinalIgnoreCase))
                {
                    string name = en ? culture.EnglishName : culture.NativeName;
                    if (name.Length > 0) return char.ToUpperInvariant(name[0]) + name[1..];
                }
            }
        }
        catch { }
        return code;
    }

    private static string TrackLabel(MpvEngine.TrackInfo t, bool en)
    {
        var parts = new List<string>();
        string? lang = LanguageName(t.Lang, en);
        if (lang != null) parts.Add(lang);
        if (!string.IsNullOrWhiteSpace(t.Title) && !string.Equals(t.Title, lang, StringComparison.OrdinalIgnoreCase))
            parts.Add(t.Title!);

        string text = parts.Count > 0 ? string.Join(" \u2014 ", parts) : (en ? $"Track {t.Id}" : $"Доріжка {t.Id}");
        if (!string.IsNullOrWhiteSpace(t.Codec)) text += $" ({t.Codec!.ToUpperInvariant()})";
        if (t.External) text += en ? " [file]" : " [файл]";
        return text;
    }

    private bool? _subsActive;

    // Значок субтитрів: сірий, коли вони вимкнені, і кольору акценту, коли увімкнені
    public void SetSubtitlesActive(bool active)
    {
        if (_subsActive == active) return;
        _subsActive = active;
        if (active) TracksIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "AccentBrush");
        else TracksIcon.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE5, 0xE7, 0xEB));
    }

    private void TracksBtn_Click(object sender, RoutedEventArgs e)
    {
        if (TracksPopup.IsOpen) { TracksPopup.IsOpen = false; return; }
        BuildTracksMenu();
        TracksPopup.IsOpen = true;
    }

    private void BuildTracksMenu()
    {
        bool en = _main.Settings.Language == "en";
        TracksPanel.Children.Clear();

        var audio = _main.GetTracks("audio");
        var subs = _main.GetTracks("sub");

        AddTrackHeader(en ? "Audio track" : "Звукова доріжка", true);
        if (audio.Count == 0)
            AddTrackNote(en ? "No audio tracks" : "Немає звукових доріжок");
        foreach (var t in audio)
        {
            var track = t;
            AddTrackItem(TrackLabel(track, en), track.Selected, () => { _main.SelectTrack("audio", track.Id); TracksPopup.IsOpen = false; });
        }

        AddTrackHeader(en ? "Subtitles" : "Субтитри", false);
        AddTrackItem(en ? "Off" : "Вимкнено", !subs.Any(s => s.Selected), () => { _main.SelectTrack("sub", 0); SetSubtitlesActive(false); TracksPopup.IsOpen = false; });
        foreach (var s in subs)
        {
            var track = s;
            AddTrackItem(TrackLabel(track, en), track.Selected, () => { _main.SelectTrack("sub", track.Id); SetSubtitlesActive(true); TracksPopup.IsOpen = false; });
        }
        AddTrackItem(en ? "Add subtitle file..." : "Додати файл субтитрів...", false, () => { TracksPopup.IsOpen = false; _main.AddSubtitleFile(); }, accent: true);
    }

    private void AddTrackHeader(string text, bool first)
    {
        TracksPanel.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x9C, 0xA3, 0xAF)),
            Margin = new Thickness(8, first ? 4 : 10, 8, 2)
        });
    }

    private void AddTrackNote(string text)
    {
        TracksPanel.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 12,
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6B, 0x72, 0x80)),
            Margin = new Thickness(8, 4, 8, 4)
        });
    }

    private void AddTrackItem(string label, bool selected, Action onClick, bool accent = false)
    {
        var check = new TextBlock { Text = selected ? "\u2713" : "", Width = 16, VerticalAlignment = VerticalAlignment.Center };
        check.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");

        var text = new TextBlock
        {
            Text = label,
            Width = 238,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (selected || accent) text.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        else text.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF3, 0xF4, 0xF6));

        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Width = 256 };
        row.Children.Add(check);
        row.Children.Add(text);

        var btn = new System.Windows.Controls.Button
        {
            Style = (Style)FindResource("IconBtn"),
            Padding = new Thickness(8, 6, 8, 6),
            Content = row,
            ToolTip = label
        };
        btn.Click += (_, _) => onClick();
        TracksPanel.Children.Add(btn);
    }

    // ===== Пам'ять позиції: пропозиція продовжити =====
    private double _resumeSeconds;
    private System.Windows.Threading.DispatcherTimer? _resumeTimer;

    public void ShowResumePrompt(double seconds)
    {
        bool en = _main.Settings.Language == "en";
        _resumeSeconds = seconds;
        ResumeText.Text = (en ? "Continue from " : "Продовжити з ") + FormatTime(seconds) + "?";
        ResumeBanner.Visibility = Visibility.Visible;

        if (_resumeTimer == null)
        {
            _resumeTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
            _resumeTimer.Tick += (_, _) => CloseResumePrompt();
        }
        _resumeTimer.Stop();
        _resumeTimer.Start();
    }

    public void HideResumePrompt()
    {
        _resumeTimer?.Stop();
        ResumeBanner.Visibility = Visibility.Collapsed;
    }

    private void CloseResumePrompt()
    {
        HideResumePrompt();
        _main.ResumePromptClosed();
    }

    private void ResumeContinue_Click(object sender, RoutedEventArgs e)
    {
        double seconds = _resumeSeconds;
        HideResumePrompt();
        _main.ResumeAccepted(seconds);
    }

    private void ResumeDismiss_Click(object sender, RoutedEventArgs e) => CloseResumePrompt();

    private void RememberPos_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isReady) return;
        bool on = RememberPosCheck.IsChecked == true;
        _main.SetRememberPosition(on);
        if (!on) HideResumePrompt();
    }

    private void PinBtn_Click(object sender, RoutedEventArgs e) => PinPopup.IsOpen = !PinPopup.IsOpen;

    private void ApplyPinMode(int mode)
    {
        _pinMode = mode;
        PinPopup.IsOpen = false;
        _main.SetPinMode(mode);
        if (mode == 0)
            PinIcon.Fill = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E5E7EB"));
        else
            PinIcon.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "AccentBrush");
    }

    private void PinNormal_Click(object sender, RoutedEventArgs e) => ApplyPinMode(0);
    private void PinTop_Click(object sender, RoutedEventArgs e) => ApplyPinMode(1);
    private void PinBottom_Click(object sender, RoutedEventArgs e) => ApplyPinMode(2);

    private void SettingsBackdrop_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        SettingsDrawer.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }

    public bool IsPointerOverControls =>
        TopBar.IsMouseOver || BottomBar.IsMouseOver || PinPopup.IsOpen || TracksPopup.IsOpen ||
        System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed;

    private bool _hudPinHookAdded;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct HUD_WINDOWPOS
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x, y, cx, cy;
        public uint flags;
    }

    public void EnsurePinHook()
    {
        if (_hudPinHookAdded) return;
        var src = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        src?.AddHook(HudPinWndProc);
        _hudPinHookAdded = true;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    private IntPtr HudPinWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0046 && _pinMode == 2)
        {
            var wp = System.Runtime.InteropServices.Marshal.PtrToStructure<HUD_WINDOWPOS>(lParam);
            if ((wp.flags & 0x0004u) != 0) return IntPtr.Zero;
            var mainHwnd = new System.Windows.Interop.WindowInteropHelper(_main).Handle;
            if (mainHwnd != IntPtr.Zero)
            {
                var prev = GetWindow(mainHwnd, 3); // GW_HWNDPREV — вікно одразу над MainWindow
                if (prev == hwnd)
                {
                    wp.flags |= 0x0004u; // SWP_NOZORDER — вже на потрібному місці, не чіпаємо
                }
                else if (prev != IntPtr.Zero)
                {
                    wp.hwndInsertAfter = prev;
                    wp.flags &= ~0x0004u;
                }
                else
                {
                    wp.flags |= 0x0004u;
                }
                System.Runtime.InteropServices.Marshal.StructureToPtr(wp, lParam, true);
            }
        }
        return IntPtr.Zero;
    }

    private bool _updatingZoomUi;

    public void UpdateZoomUi(double percent)
    {
        _updatingZoomUi = true;
        ZoomSlider.Value = Math.Clamp(percent, 1.0, 500.0);
        ZoomText.Text = $"{Math.Round(percent)}%";
        _updatingZoomUi = false;
    }

    private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingZoomUi || !IsLoaded) return;
        _main.SetImageZoomPercent(e.NewValue);
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => _main.SetImageZoomPercent(ZoomSlider.Value - 1);
    private void ZoomIn_Click(object sender, RoutedEventArgs e) => _main.SetImageZoomPercent(ZoomSlider.Value + 1);
    private void ZoomReset_Click(object sender, RoutedEventArgs e) => _main.SetImageZoomPercent(100);

    private bool _draggingZoom;

    private void UpdateZoomFromMouse(System.Windows.Input.MouseEventArgs e)
    {
        double w = ZoomSlider.ActualWidth;
        if (w <= 0) return;
        double ratio = Math.Clamp(e.GetPosition(ZoomSlider).X / w, 0.0, 1.0);
        double val = ZoomSlider.Minimum + ratio * (ZoomSlider.Maximum - ZoomSlider.Minimum);
        _main.SetImageZoomPercent(val);
    }

    private void ZoomSlider_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _draggingZoom = true;
        ZoomSlider.CaptureMouse();
        UpdateZoomFromMouse(e);
        e.Handled = true;
    }

    private void ZoomSlider_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_draggingZoom && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            UpdateZoomFromMouse(e);
    }

    private void ZoomSlider_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_draggingZoom)
        {
            _draggingZoom = false;
            ZoomSlider.ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    private bool _isAudioMode;

    public void ResetTimeline() { TimelineSlider.Value = 0; }
    public bool IsAtTrackEnd() => System.Windows.Input.Mouse.LeftButton != System.Windows.Input.MouseButtonState.Pressed && TimelineSlider.Maximum > 0.5 && TimelineSlider.Value >= TimelineSlider.Maximum - 0.15;

    public void SetMediaMode(bool isImage, bool isAudio)
    {
        PlaybackSection.Visibility = isImage ? Visibility.Collapsed : Visibility.Visible;
        MediaTypeTabs.Visibility = Visibility.Collapsed;
        _isAudioMode = isAudio;
        ShuffleBtn.Visibility = (isAudio && !isImage) ? Visibility.Visible : Visibility.Collapsed;
        var mediaChecksVis = isImage ? Visibility.Collapsed : Visibility.Visible;
        ShowSpeedCheck.Visibility = mediaChecksVis;
        ShowVolumeCheck.Visibility = mediaChecksVis;
        ShowSeekCheck.Visibility = mediaChecksVis;
        ShowZoomCheck.Visibility = isImage ? Visibility.Visible : Visibility.Collapsed;

        bool prevReady = _isReady;
        _isReady = false;
        if (isImage)
        {
            ShowZoomCheck.IsChecked = _main.Settings.PhotoShowZoomSlider;
        }
        else if (isAudio)
        {
            ShowSpeedCheck.IsChecked = _main.Settings.AudioShowSpeedControls;
            ShowVolumeCheck.IsChecked = _main.Settings.AudioShowVolumeSlider;
            ShowSeekCheck.IsChecked = _main.Settings.AudioShowSeekButtons;
        }
        else
        {
            ShowSpeedCheck.IsChecked = _main.Settings.ShowSpeedControls;
            ShowVolumeCheck.IsChecked = _main.Settings.ShowVolumeSlider;
            ShowSeekCheck.IsChecked = _main.Settings.ShowSeekButtons;
        }
        _isReady = prevReady;

        SetImageMode(isImage);
    }

    public void SetShuffleUi(bool enabled)
    {
        if (enabled)
            ShuffleIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "AccentBrush");
        else
            ShuffleIcon.Stroke = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E5E7EB"));
    }

    private void Shuffle_Click(object sender, RoutedEventArgs e) => _main.ToggleShuffle();

    private static readonly (string Uk, string En)[] _translations = new[]
    {
        ("В\u0456дкрити", "Open"),
        ("Налаштування", "Settings"),
        ("Акцентний кол\u0456р", "Accent color"),
        ("Обрати св\u0456й кол\u0456р...", "Choose custom color..."),
        ("Прозор\u0456сть панелей", "Panel opacity"),
        ("Автоприховування", "Auto-hide"),
        ("Крок перемотування", "Seek step"),
        ("Показувати кнопки перемотки", "Show seek buttons"),
        ("Показувати блок швидкост\u0456", "Show speed controls"),
        ("Показувати повзунок гучност\u0456", "Show volume slider"),
        ("Показувати шкалу зуму", "Show zoom slider"),
        ("Гаряч\u0456 клав\u0456ш\u0456", "Hotkeys"),
        ("Скинути", "Reset"),
        ("В\u0456део", "Video"),
        ("Ауд\u0456о", "Audio"),
        ("Фото", "Photo"),
        ("Пауза / Старт", "Play / Pause"),
        ("Вимкнути звук (Mute)", "Mute"),
        ("Повний екран", "Fullscreen"),
        ("Проб\u0456л", "Space"),
        ("Попередн\u0456й файл", "Previous file"),
        ("Наступний файл", "Next file"),
        ("Попередн\u0454 в\u0456део", "Previous video"),
        ("Наступне в\u0456део", "Next video"),
        ("Перемотка назад", "Seek backward"),
        ("Перемотка вперед", "Seek forward"),
        ("Кадр назад", "Frame backward"),
        ("Кадр вперед", "Frame forward"),
        ("Гучн\u0456сть +1%", "Volume +1%"),
        ("Гучн\u0456сть -1%", "Volume -1%"),
        ("Швидк\u0456сть -0.1x", "Speed -0.1x"),
        ("Швидк\u0456сть +0.1x", "Speed +0.1x"),
        ("Швидк\u0456сть 1.0x", "Speed 1.0x"),
        ("Зб\u0456льшити гучн\u0456сть", "Volume up"),
        ("Зменшити гучн\u0456сть", "Volume down"),
        ("Звичайний режим", "Normal mode"),
        ("Поверх ус\u0456х в\u0456кон", "Always on top"),
        ("Знизу вс\u0456х в\u0456кон", "Always on bottom"),
        ("Випадковий порядок", "Shuffle"),
        ("Субтитри та аудіодоріжки", "Subtitles & audio tracks"),
        ("Продовжити", "Continue"),
        ("Спочатку", "From start"),
        ("Відтворення", "Playback"),
        ("Запам'ятовувати позицію відтворення", "Remember playback position"),
        ("Luma запропонує продовжити з місця, де ви зупинилися", "Luma will offer to resume where you stopped"),
        ("\u0417\u0440\u043e\u0431\u0438\u0442\u0438 \u043f\u0440\u043e\u0433\u0440\u0430\u043c\u043e\u044e \u0437\u0430 \u0437\u0430\u043c\u043e\u0432\u0447\u0443\u0432\u0430\u043d\u043d\u044f\u043c", "Set as default player"),
        ("\u041f\u0440\u043e\u0433\u0440\u0430\u043c\u0430 \u0437\u0430 \u0437\u0430\u043c\u043e\u0432\u0447\u0443\u0432\u0430\u043d\u043d\u044f\u043c", "Default player"),
        ("\u0420\u0435\u0454\u0441\u0442\u0440\u0443\u0454 Luma \u0443 Windows \u0456 \u0432\u0456\u0434\u043a\u0440\u0438\u0432\u0430\u0454 \u0432\u0438\u0431\u0456\u0440 \u043f\u0440\u043e\u0433\u0440\u0430\u043c \u0437\u0430 \u0437\u0430\u043c\u043e\u0432\u0447\u0443\u0432\u0430\u043d\u043d\u044f\u043c", "Registers Luma in Windows and opens the default apps page"),
        ("\u041f\u043e\u0432\u0442\u043e\u0440", "Repeat"),
        ("\u041f\u043e\u0432\u0442\u043e\u0440 \u0432\u0456\u0434\u0435\u043e \u043f\u043e \u043a\u043e\u043b\u0443", "Repeat (loop)"),
        ("Скинути масштаб (100%)", "Reset zoom (100%)"),
        ("Зменшити масштаб", "Zoom out"),
        ("Зб\u0456льшити масштаб", "Zoom in"),
        ("Перетягн\u0456ть в\u0456део сюди або натисн\u0456ть \u00abВ\u0456дкрити\u00bb", "Drag media here or click \"Open\""),
        ("Кл\u0456к \u2014 Пауза \u2022 F \u2014 Повний екран \u2022 , / . (\u0431 / \u044e) \u2014 Покадрово \u2022 M \u2014 Mute", "Click \u2014 Pause \u2022 F \u2014 Fullscreen \u2022 , / . \u2014 Frame step \u2022 M \u2014 Mute")
    };

    private System.Windows.Threading.DispatcherTimer? _langFlagTimer;
    private static System.Windows.Media.ImageSource? _cachedLumaIcon;

    private static System.Windows.Media.ImageSource? GetLumaIconSource()
    {
        if (_cachedLumaIcon != null) return _cachedLumaIcon;
        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe) && System.IO.File.Exists(exe))
            {
                using var ico = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (ico != null)
                {
                    _cachedLumaIcon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                        ico.Handle,
                        Int32Rect.Empty,
                        System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    _cachedLumaIcon.Freeze();
                }
            }
        }
        catch { }
        return _cachedLumaIcon;
    }

    private string Sec() => _main.Settings.Language == "en" ? "s" : "\u0441";

        private int _cleanTab = 0;

    private void MediaTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && int.TryParse(btn.Tag?.ToString(), out int tab))
        {
            _cleanTab = tab;
            RefreshCleanTabsUi();
        }
    }

    private void RefreshCleanTabsUi()
    {
        static System.Windows.Media.SolidColorBrush Hex(string h) =>
            new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(h));

        var activeBg = Hex("#2D313B");
        var inactiveBg = Hex("#1F222A");
        var activeFg = Hex("#F9FAFB");
        var inactiveFg = Hex("#9CA3AF");

        TabVideoBtn.Background = _cleanTab == 0 ? activeBg : inactiveBg;
        TabVideoBtn.Foreground = _cleanTab == 0 ? activeFg : inactiveFg;
        TabAudioBtn.Background = _cleanTab == 1 ? activeBg : inactiveBg;
        TabAudioBtn.Foreground = _cleanTab == 1 ? activeFg : inactiveFg;
        TabPhotoBtn.Background = _cleanTab == 2 ? activeBg : inactiveBg;
        TabPhotoBtn.Foreground = _cleanTab == 2 ? activeFg : inactiveFg;

        SetMediaMode(_cleanTab == 2, _cleanTab == 1);
        MediaTypeTabs.Visibility = Visibility.Visible;

        bool isPhoto = _cleanTab == 2;
        var mediaVis = isPhoto ? Visibility.Collapsed : Visibility.Visible;
        ShowSeekCheck.Visibility = mediaVis;
        ShowSpeedCheck.Visibility = mediaVis;
        ShowVolumeCheck.Visibility = mediaVis;
        ShowZoomCheck.Visibility = isPhoto ? Visibility.Visible : Visibility.Collapsed;

        bool prevReady = _isReady;
        _isReady = false;
        if (_cleanTab == 2)
        {
            ShowZoomCheck.IsChecked = _main.Settings.PhotoShowZoomSlider;
        }
        else if (_cleanTab == 1)
        {
            ShowSpeedCheck.IsChecked = _main.Settings.AudioShowSpeedControls;
            ShowVolumeCheck.IsChecked = _main.Settings.AudioShowVolumeSlider;
            ShowSeekCheck.IsChecked = _main.Settings.AudioShowSeekButtons;
        }
        else
        {
            ShowSpeedCheck.IsChecked = _main.Settings.ShowSpeedControls;
            ShowVolumeCheck.IsChecked = _main.Settings.ShowVolumeSlider;
            ShowSeekCheck.IsChecked = _main.Settings.ShowSeekButtons;
        }
        _isReady = prevReady;
    }
    private void LangBtn_Click(object sender, RoutedEventArgs e)
    {
        _main.Settings.Language = _main.Settings.Language == "en" ? "uk" : "en";
        _main.Settings.Save();
        ApplyLanguage(_main.Settings.Language);
        ShowLangFlag(_main.Settings.Language);
    }

    private void ShowLangFlag(string lang)
    {
        bool isEn = lang == "en";
        FlagUa.Visibility = isEn ? Visibility.Collapsed : Visibility.Visible;
        FlagEn.Visibility = isEn ? Visibility.Visible : Visibility.Collapsed;
        LangFlagBadge.Visibility = Visibility.Visible;

        if (_langFlagTimer == null)
        {
            _langFlagTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _langFlagTimer.Tick += (_, _) =>
            {
                _langFlagTimer.Stop();
                LangFlagBadge.Visibility = Visibility.Collapsed;
            };
        }
        _langFlagTimer.Stop();
        _langFlagTimer.Start();
    }

    public void ApplyLanguage(string lang)
    {
        if (AboutBtnIcon.Source == null) AboutBtnIcon.Source = GetLumaIconSource();

        bool toEn = lang == "en";
        var map = new Dictionary<string, string>();
        foreach (var (uk, en) in _translations)
        {
            map[toEn ? uk : en] = toEn ? en : uk;
        }
        TranslateVisualTree(this, map);
        if (_main != null) TranslateVisualTree(_main, map);
    }

    private static void TranslateVisualTree(DependencyObject root, Dictionary<string, string> map, HashSet<DependencyObject>? visited = null)
    {
        if (root == null) return;
        visited ??= new HashSet<DependencyObject>();
        if (!visited.Add(root)) return;

        static string Tr(string txt, Dictionary<string, string> m)
        {
            if (m.TryGetValue(txt, out var mapped)) return mapped;
            bool toEn = m.ContainsKey("Налаштування");
            if (toEn && System.Text.RegularExpressions.Regex.IsMatch(txt, @"^[+-]?\d+\s?\u0441$"))
                return txt[..^1] + "s";
            if (!toEn && System.Text.RegularExpressions.Regex.IsMatch(txt, @"^[+-]?\d+\s?s$"))
                return txt[..^1] + "\u0441";
            return txt;
        }
        if (root is TextBlock tb && !string.IsNullOrEmpty(tb.Text))
            tb.Text = Tr(tb.Text, map);
        else if (root is ContentControl cc && cc.Content is string s)
            cc.Content = Tr(s, map);

        if (root is FrameworkElement fe)
        {
            if (fe.ToolTip is string tip && map.TryGetValue(tip, out var newTip))
                fe.ToolTip = newTip;
            if (fe.ContextMenu != null)
                TranslateVisualTree(fe.ContextMenu, map, visited);
        }

        if (root is System.Windows.Controls.Primitives.Popup pop && pop.Child != null)
            TranslateVisualTree(pop.Child, map, visited);

        foreach (var child in System.Windows.LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dob)
                TranslateVisualTree(dob, map, visited);
        }

        if (root is System.Windows.Media.Visual || root is System.Windows.Media.Media3D.Visual3D)
        {
            int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
                TranslateVisualTree(System.Windows.Media.VisualTreeHelper.GetChild(root, i), map, visited);
        }
    }

    private void AboutBtn_Click(object sender, RoutedEventArgs e)
    {
        bool isEn = _main.Settings.Language == "en";

        static System.Windows.Media.SolidColorBrush Hex(string hex) =>
            new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));

        var win = new Window
        {
            Title = "Luma",
            Width = 370,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };

        var card = new Border
        {
            Background = Hex("#181A1F"),
            BorderBrush = Hex("#2E323C"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(20)
        };
        card.MouseLeftButtonDown += (_, _) => { try { win.DragMove(); } catch { } };

        var root = new StackPanel();

        var titleRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        var iconImg = new System.Windows.Controls.Image
        {
            Source = GetLumaIconSource(),
            Width = 30,
            Height = 30,
            Margin = new Thickness(0, 0, 10, 0)
        };
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(iconImg, System.Windows.Media.BitmapScalingMode.HighQuality);
        titleRow.Children.Add(iconImg);
        titleRow.Children.Add(new TextBlock
        {
            Text = "Luma Media Player",
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = System.Windows.Media.Brushes.White,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        root.Children.Add(titleRow);

        TextBlock MakeHeader(string text) => new TextBlock
        {
            Text = text,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = Hex("#9CA3AF"),
            Margin = new Thickness(0, 6, 0, 4)
        };

        TextBlock MakeItem(string text) => new TextBlock
        {
            Text = text,
            FontSize = 13,
            Foreground = Hex("#E5E7EB"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4)
        };

        root.Children.Add(MakeHeader(isEn ? "AUTHORS" : "\u0410\u0412\u0422\u041e\u0420\u0418"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 Yulianisimus \u2014 Concept, QA & Product Direction"
            : "\u2022 Yulianisimus \u2014 \u0406\u0434\u0435\u044f, \u0442\u0435\u0441\u0442\u0443\u0432\u0430\u043d\u043d\u044f \u0442\u0430 \u043a\u043e\u043d\u0442\u0440\u043e\u043b\u044c \u044f\u043a\u043e\u0441\u0442\u0456"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 Gemini \u2014 Development & Architecture"
            : "\u2022 Gemini \u2014 \u0420\u043e\u0437\u0440\u043e\u0431\u043a\u0430 \u0442\u0430 \u0430\u0440\u0445\u0456\u0442\u0435\u043a\u0442\u0443\u0440\u0430"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 Claude (Anthropic) \u2014 Development & Updates"
            : "\u2022 Claude (Anthropic) \u2014 \u0420\u043e\u0437\u0440\u043e\u0431\u043a\u0430 \u0442\u0430 \u043e\u043d\u043e\u0432\u043b\u0435\u043d\u043d\u044f"));

        root.Children.Add(new Border
        {
            Height = 1,
            Background = Hex("#2A2E37"),
            Margin = new Thickness(0, 10, 0, 8)
        });

        root.Children.Add(MakeHeader(isEn ? "RESOURCES & TECHNOLOGIES" : "\u0412\u0418\u041a\u041e\u0420\u0418\u0421\u0422\u0410\u041d\u0406 \u0420\u0415\u0421\u0423\u0420\u0421\u0418 \u0422\u0410 \u0422\u0415\u0425\u041d\u041e\u041b\u041e\u0413\u0406\u0407"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 libmpv (mpv.io) \u2014 Media playback engine"
            : "\u2022 libmpv (mpv.io) \u2014 \u041c\u0435\u0434\u0456\u0430-\u0434\u0432\u0438\u0436\u043e\u043a \u0432\u0456\u0434\u0442\u0432\u043e\u0440\u0435\u043d\u043d\u044f"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 .NET & WPF (Microsoft) \u2014 Desktop UI framework"
            : "\u2022 .NET & WPF (Microsoft) \u2014 \u041f\u043b\u0430\u0442\u0444\u043e\u0440\u043c\u0430 \u0442\u0430 \u0456\u043d\u0442\u0435\u0440\u0444\u0435\u0439\u0441"));
        root.Children.Add(MakeItem(isEn
            ? "\u2022 Windows Shell & Win32 API \u2014 Explorer sort sync & HUD"
            : "\u2022 Windows Shell & Win32 API \u2014 \u041f\u043e\u0440\u044f\u0434\u043e\u043a \u0444\u0430\u0439\u043b\u0456\u0432 \u0456 HUD"));

        var closeBtn = new System.Windows.Controls.Button
        {
            Content = isEn ? "Close" : "\u0417\u0430\u043a\u0440\u0438\u0442\u0438",
            Width = 96,
            Height = 30,
            Margin = new Thickness(0, 14, 0, 0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Background = Hex("#2D313B"),
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        closeBtn.Click += (_, _) => win.Close();
        root.Children.Add(closeBtn);

        card.Child = root;
        win.Content = card;
        win.KeyDown += (_, ke) => { if (ke.Key == System.Windows.Input.Key.Escape) win.Close(); };
        win.ShowDialog();
    }
}
