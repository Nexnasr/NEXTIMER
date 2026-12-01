using System.Windows;

namespace NEXTimer;

public partial class App : Application
{
    private const string MutexName = "NEXTimer.SingleInstance.7A1E92F4";

    private Mutex? _mutex;
    private Services.AppCore? _core;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Single instance: a second copy just exits (the tray icon stays unique).
        _mutex = new Mutex(true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            Helpers.Diagnostics.Log("Unhandled UI exception", args.Exception);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Helpers.Diagnostics.Log("Unhandled exception", args.ExceptionObject as Exception);

        _core = new Services.AppCore();

        // Palette must exist before the first window is created; afterwards every change is live.
        Services.ThemeManager.Apply(_core.Settings.Theme, _core.Settings.AccentColor, _core.Settings.PanelOpacity);

        _core.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _core?.Shutdown();
        _core = null;

        try
        {
            _mutex?.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Mutex was not owned by this thread; nothing to release.
        }

        _mutex?.Dispose();
        _mutex = null;

        base.OnExit(e);
    }
}
