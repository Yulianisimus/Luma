using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace Luma;

public partial class App : System.Windows.Application
{
    private const string MutexName = @"Local\Luma_SingleInstance";
    private static readonly string PipeName = "Luma_Pipe_" + Environment.UserName;
    private static Mutex? _mutex;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int dwProcessId);

    // Файл, який надійшов від другого запуску, поки головне вікно ще завантажувалось
    public static string? PendingOpenPath { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(args.Exception.ToString(), "Помилка запуску Luma");
            args.Handled = true;
            Shutdown();
        };

        // Єдине вікно: якщо Luma вже запущена — передаємо їй файл і виходимо
        _mutex = new Mutex(true, MutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            string? path = e.Args.FirstOrDefault(a => File.Exists(a));
            SendToRunningInstance(path);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        _ = ListenForOtherInstancesAsync();
    }

    private static void SendToRunningInstance(string? path)
    {
        try
        {
            AllowSetForegroundWindow(-1);
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(3000);
            using var writer = new StreamWriter(client, new UTF8Encoding(false)) { AutoFlush = true };
            writer.WriteLine(path ?? "");
        }
        catch { }
    }

    private async Task ListenForOtherInstancesAsync()
    {
        while (true)
        {
            try
            {
                using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync();
                using var reader = new StreamReader(server, Encoding.UTF8);
                string? line = await reader.ReadLineAsync();
                _ = Dispatcher.InvokeAsync(() => HandleOtherInstance(line));
            }
            catch
            {
                await Task.Delay(500);
            }
        }
    }

    private void HandleOtherInstance(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && !File.Exists(path)) path = null;

        if (Current.MainWindow is Luma.MainWindow mw && mw.IsReady)
            mw.ActivateFromOtherInstance(path);
        else if (!string.IsNullOrWhiteSpace(path))
            PendingOpenPath = path;
    }
}
