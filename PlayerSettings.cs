using System.IO;
using System.Text.Json;
using System.Windows.Input;

namespace Luma;

public class PositionRecord
{
    public string Path { get; set; } = "";
    public double Seconds { get; set; }
    public DateTime Saved { get; set; } = DateTime.Now;
}

public class PlayerSettings
{
    public string AccentColor { get; set; } = "#3B82F6";
    public double PanelOpacity { get; set; } = 0.90;
    public int AutoHideSeconds { get; set; } = 2;
    public int SeekStepSeconds { get; set; } = 5;
    public bool ShowSpeedControls { get; set; } = true;
    public bool ShowVolumeSlider { get; set; } = true;
    public bool ShowSeekButtons { get; set; } = true;
    public bool LoopVideo { get; set; } = false;
    public bool ShuffleAudio { get; set; } = false;
    public string Language { get; set; } = "uk";
    public bool AudioShowSpeedControls { get; set; } = true;
    public bool AudioShowVolumeSlider { get; set; } = true;
    public bool AudioShowSeekButtons { get; set; } = true;
    public bool PhotoShowZoomSlider { get; set; } = true;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set;}
    public double? WindowWidth { get; set;}
    public double? WindowHeight { get; set;}
    public bool WindowMaximized { get; set; } = false;
    public double LastVolume { get; set; } = 100;
    public bool RememberPosition { get; set; } = false;
    public List<PositionRecord> Positions { get; set; } = new();
    public Dictionary<string, string> Hotkeys { get; set; } = CreateDefaultHotkeys();

    public static Dictionary<string, string> CreateDefaultHotkeys() => new()
    {
        ["PlayPause"] = Key.Space.ToString(),
        ["Mute"] = Key.M.ToString(),
        ["Fullscreen"] = Key.F.ToString(),
        ["SeekBack"] = Key.Left.ToString(),
        ["SeekForward"] = Key.Right.ToString(),
        ["FrameBack"] = Key.OemComma.ToString(),
        ["FrameForward"] = Key.OemPeriod.ToString(),
        ["VolumeUp"] = Key.Up.ToString(),
        ["VolumeDown"] = Key.Down.ToString(),
        ["PrevFile"] = Key.PageUp.ToString(),
        ["NextFile"] = Key.PageDown.ToString(),
        ["SpeedDown"] = Key.OemOpenBrackets.ToString(),
        ["SpeedUp"] = Key.OemCloseBrackets.ToString(),
        ["SpeedReset"] = Key.Back.ToString(),
        ["Shuffle"] = Key.S.ToString(),
        ["Repeat"] = Key.R.ToString()
    };

    public Key GetKey(string action)
    {
        if (Hotkeys.TryGetValue(action, out string? name) && Enum.TryParse<Key>(name, out var parsed))
            return parsed;

        var defaults = CreateDefaultHotkeys();
        if (defaults.TryGetValue(action, out string? defName) && Enum.TryParse<Key>(defName, out var defKey))
        {
            Hotkeys[action] = defName;
            return defKey;
        }
        return Key.None;
    }

    public void SetKey(string action, Key key) => Hotkeys[action] = key.ToString();

    public void ResetHotkeys() => Hotkeys = CreateDefaultHotkeys();

    public PositionRecord? FindPosition(string path) =>
        Positions.FirstOrDefault(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase));

    // Зберігає позицію; якщо фільм ще не почато або вже майже закінчено — запис видаляється
    public void SetPosition(string path, double seconds, double duration)
    {
        Positions.RemoveAll(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase));
        if (seconds < 5 || duration - seconds < 10) return;
        Positions.Add(new PositionRecord { Path = path, Seconds = seconds, Saved = DateTime.Now });
        if (Positions.Count > 200)
            Positions.RemoveRange(0, Positions.Count - 200);
    }

    public void ClearPositions() => Positions.Clear();

    private static string FilePath =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

    public static PlayerSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize<PlayerSettings>(json) ?? new PlayerSettings();
                loaded.Hotkeys ??= CreateDefaultHotkeys();
                loaded.Positions ??= new();
                foreach (var kv in CreateDefaultHotkeys())
                {
                    if (!loaded.Hotkeys.ContainsKey(kv.Key))
                        loaded.Hotkeys[kv.Key] = kv.Value;
                }
                return loaded;
            }
        }
        catch { }
        return new PlayerSettings();
    }

    public void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch { }
    }
}
