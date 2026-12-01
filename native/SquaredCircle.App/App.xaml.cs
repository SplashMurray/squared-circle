using System.Windows;

namespace SquaredCircle.App;

public partial class App : Application
{
    static string logPath;
    public static void Log(string msg)
    {
        try { File.AppendAllText(logPath ??= Path.Combine(Path.GetTempPath(), "squared-circle.log"), $"{DateTime.Now:HH:mm:ss} {msg}{Environment.NewLine}"); } catch { }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        int i = Array.IndexOf(e.Args, "--shots");
        if (i >= 0)
        {
            string dir = i + 1 < e.Args.Length ? e.Args[i + 1] : "shots";
            Directory.CreateDirectory(dir); logPath = Path.Combine(dir, "log.txt");
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var w = new MainWindow { Width = 1440, Height = 900, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                try { w.Show(); } catch (Exception ex) { Log("show failed: " + ex.Message); }
                w.Shots(dir);
                Log("done");
                Shutdown(0);
            }
            catch (Exception ex) { Log("FAILED " + ex); Shutdown(1); }
            return;
        }
        DispatcherUnhandledException += (_, ev) =>
        {
            Log(ev.Exception.ToString());
            MessageBox.Show(ev.Exception.Message + "\n\nDetails were written to " + Path.Combine(Path.GetTempPath(), "squared-circle.log"), "The Squared Circle — error", MessageBoxButton.OK, MessageBoxImage.Error);
            ev.Handled = true;
        };
        new MainWindow().Show();
    }
}
