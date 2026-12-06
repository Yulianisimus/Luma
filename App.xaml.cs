using System.Windows;

namespace Luma;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(args.Exception.ToString(), "Помилка запуску Luma");
            args.Handled = true;
            Shutdown();
        };
        base.OnStartup(e);
    }
}
