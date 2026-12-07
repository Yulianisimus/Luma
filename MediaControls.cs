using Windows.Media;

namespace Luma;

public enum MediaKey { Play, Pause, Stop, Next, Previous }

// Інтеграція із системною панеллю Windows (медіаклавіші та віджет гучності)
public sealed class MediaControls : IDisposable
{
    private readonly MainWindow _main;
    private SystemMediaTransportControls? _smtc;
    private MediaPlaybackStatus _status = MediaPlaybackStatus.Closed;

    public MediaControls(MainWindow main) => _main = main;

    public bool Initialize(IntPtr hwnd)
    {
        try
        {
            _smtc = SystemMediaTransportControlsInterop.GetForWindow(hwnd);
            _smtc.IsEnabled = true;
            _smtc.IsPlayEnabled = true;
            _smtc.IsPauseEnabled = true;
            _smtc.IsStopEnabled = true;
            _smtc.IsNextEnabled = true;
            _smtc.IsPreviousEnabled = true;
            _smtc.PlaybackStatus = MediaPlaybackStatus.Closed;
            _smtc.ButtonPressed += OnButtonPressed;
            return true;
        }
        catch
        {
            _smtc = null;
            return false;
        }
    }

    private void OnButtonPressed(SystemMediaTransportControls sender, SystemMediaTransportControlsButtonPressedEventArgs args)
    {
        MediaKey? key = args.Button switch
        {
            SystemMediaTransportControlsButton.Play => MediaKey.Play,
            SystemMediaTransportControlsButton.Pause => MediaKey.Pause,
            SystemMediaTransportControlsButton.Stop => MediaKey.Stop,
            SystemMediaTransportControlsButton.Next => MediaKey.Next,
            SystemMediaTransportControlsButton.Previous => MediaKey.Previous,
            _ => null
        };
        if (key == null) return;
        _main.Dispatcher.BeginInvoke(() => _main.HandleMediaKey(key.Value));
    }

    public void SetMedia(string title, bool isAudio, bool isImage)
    {
        if (_smtc == null) return;
        try
        {
            var updater = _smtc.DisplayUpdater;
            updater.ClearAll();
            if (isImage)
            {
                updater.Type = MediaPlaybackType.Image;
                updater.ImageProperties.Title = title;
            }
            else if (isAudio)
            {
                updater.Type = MediaPlaybackType.Music;
                updater.MusicProperties.Title = title;
            }
            else
            {
                updater.Type = MediaPlaybackType.Video;
                updater.VideoProperties.Title = title;
            }
            updater.Update();
        }
        catch { }
    }

    public void SetStatus(MediaPlaybackStatus status)
    {
        if (_smtc == null || status == _status) return;
        _status = status;
        try { _smtc.PlaybackStatus = status; } catch { }
    }

    public void Dispose()
    {
        if (_smtc == null) return;
        try
        {
            _smtc.ButtonPressed -= OnButtonPressed;
            _smtc.IsEnabled = false;
        }
        catch { }
        _smtc = null;
    }
}
