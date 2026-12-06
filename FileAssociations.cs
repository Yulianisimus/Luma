using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Luma;

// Реєстрація Luma у Windows як програвача для всіх підтримуваних форматів.
// Пише лише в гілку поточного користувача (HKCU), права адміністратора не потрібні.
public static class FileAssociations
{
    private const string ProgId = "Luma.Media";
    private const string AppName = "Luma";

    private static readonly string[] Extensions =
    {
        ".mp4",
        ".mkv",
        ".avi",
        ".mov",
        ".webm",
        ".wmv",
        ".flv",
        ".m4v",
        ".ts",
        ".mp3",
        ".flac",
        ".wav",
        ".ogg",
        ".m4a",
        ".aac",
        ".opus",
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".bmp",
        ".gif",
        ".tif",
        ".tiff"
    };

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    public static bool Register()
    {
        try
        {
            string? exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return false;

            string openCommand = "\"" + exe + "\" \"%1\"";
            const string classes = @"Software\Classes";

            using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\{ProgId}"))
                k.SetValue("", "Luma Media File");
            using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\{ProgId}\DefaultIcon"))
                k.SetValue("", "\"" + exe + "\",0");
            using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\{ProgId}\shell\open\command"))
                k.SetValue("", openCommand);

            using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\Applications\Luma.exe"))
                k.SetValue("FriendlyAppName", AppName);
            using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\Applications\Luma.exe\shell\open\command"))
                k.SetValue("", openCommand);

            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Luma\Capabilities"))
            {
                k.SetValue("ApplicationName", AppName);
                k.SetValue("ApplicationDescription", "Lightweight media player");
            }

            foreach (string ext in Extensions)
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Luma\Capabilities\FileAssociations"))
                    k.SetValue(ext, ProgId);
                using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\{ext}\OpenWithProgids"))
                    k.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
                using (var k = Registry.CurrentUser.CreateSubKey($@"{classes}\Applications\Luma.exe\SupportedTypes"))
                    k.SetValue(ext, "");
            }

            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                k.SetValue(AppName, @"Software\Luma\Capabilities");

            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Відкриває сторінку Windows «Програми за замовчуванням», де в списках
    // Відеопрогравач / Музичний програвач / Засіб перегляду фотографій
    // Luma вже є серед програм на вибір.
    public static void OpenDefaultAppsPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=" + AppName) { UseShellExecute = true });
        }
        catch
        {
            try { Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true }); } catch { }
        }
    }
}
