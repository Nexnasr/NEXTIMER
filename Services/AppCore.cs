using System.Runtime.InteropServices;
using System.Windows;
using NEXTimer.Helpers;
using NEXTimer.Models;
using NEXTimer.Views;

namespace NEXTimer.Services;

/// <summary>
/// Owns tray icon, flyout, taskbar countdown widget, the silent visual alerts, and the single
/// 1-second timer that keeps everything in sync with the system clock.
/// </summary>
public sealed class AppCore
{
    private readonly SettingsStore _store = new();
    private readonly System.Windows.Threading.DispatcherTimer _timer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private bool _ticking;
    private bool _started;

    public AppCore()
    {
        Settings = _store.Load();
        PrayerService = new PrayerService(_store, Settings);
        Scheduler = new PrayerScheduler(PrayerService);
        Scheduler.PrayerEntered += OnPrayerEntered;

        ThemeManager.Changed += (_, _) => Tray?.RefreshTheme();
    }

    public AppSettings Settings { get; private set; }
    public PrayerService PrayerService { get; }
    public PrayerScheduler Scheduler { get; }
    public SettingsStore Store => _store;
    public ViewModels.MainViewModel PanelModel { get; } = new();

    public TrayManager? Tray { get; private set; }
    public MainWindow? Panel { get; private set; }
    public TaskbarWidget? Widget { get; private set; }
    public AlertWindow? ActiveAlert { get; private set; }
    public CenterAlertWindow? CenterAlert { get; private set; }

    /// <summary>Raised after every scheduler tick so transient windows can refresh counters.</summary>
    public event EventHandler? Tick;

    public bool StartWithWindows
    {
        get => Settings.StartWithWindows;
        set
        {
            if (Settings.StartWithWindows == value) return;
            Settings.StartWithWindows = value;
            StartupManager.SetEnabled(value);
            _store.Save(Settings);
        }
    }

    public bool ShowTaskbarCountdown
    {
        get => Settings.ShowTaskbarCountdown;
        set
        {
            if (Settings.ShowTaskbarCountdown == value) return;
            Settings.ShowTaskbarCountdown = value;
            _store.Save(Settings);
            ApplyWidgetVisibility();
        }
    }

    public void Start()
    {
        if (_started) return;
        _started = true;

        StartupManager.Sync(Settings.StartWithWindows);

        Panel = new MainWindow(this);
        Widget = new TaskbarWidget(this);
        Tray = new TrayManager(this);

        ApplyWidgetVisibility();
        _timer.Tick += OnTimerTick;
        _timer.Start();

        _ = RefreshAsync();
        UpdateUi();
    }

    public async Task RefreshAsync(bool invalidate = true)
    {
        try
        {
            if (invalidate) PrayerService.Invalidate();
            await Scheduler.InitializeAsync();
            UpdateUi();
        }
        catch (Exception ex)
        {
            Diagnostics.Log("Refreshing the schedule failed", ex);
        }
    }

    public void TogglePanel()
    {
        if (Panel is null) return;

        if (Panel.IsVisible) Panel.Hide();
        else Panel.ShowAboveTray();
    }

    public void ShowPanel() => Panel?.ShowAboveTray();

    public void ApplySettings(AppSettings updated)
    {
        var startupChanged = updated.StartWithWindows != Settings.StartWithWindows;

        Settings = updated;
        _store.Save(Settings);
        PrayerService.Settings = Settings;

        if (startupChanged) StartupManager.SetEnabled(Settings.StartWithWindows);

        ThemeManager.Apply(Settings.Theme, Settings.AccentColor, Settings.PanelOpacity);

        // Position changes take effect immediately, even while the settings dialog is still open.
        Widget?.Reposition();
        Panel?.Reposition();

        ApplyWidgetVisibility();
        _ = RefreshAsync();
    }

    /// <summary>Cycles to the next interface style instantly across every open window.</summary>
    public void ToggleTheme()
    {
        var styles = ThemeManager.Styles;
        var index = Array.FindIndex(styles, style => style.Theme == Settings.Theme);
        SetTheme(styles[(index + 1) % styles.Length].Theme);
    }

    public void SetTheme(AppTheme theme)
    {
        if (Settings.Theme == theme) return;

        Settings.Theme = theme;
        _store.Save(Settings);
        ThemeManager.Apply(Settings.Theme, Settings.AccentColor, Settings.PanelOpacity);
        Diagnostics.Log($"Theme changed to {theme}.");
    }

    public void SetMode(AlertMode mode)
    {
        if (Settings.Mode == mode)
        {
            UpdateUi();
            return;
        }

        Settings.Mode = mode;
        _store.Save(Settings);
        UpdateUi();
        Diagnostics.Log($"Alert mode changed to {mode}.");
    }

    public void CycleMode() =>
        SetMode(Settings.Mode == AlertMode.Visual ? AlertMode.Off : AlertMode.Visual);

    public void AlertClosed(AlertWindow window)
    {
        if (ReferenceEquals(ActiveAlert, window)) ActiveAlert = null;
    }

    public void AlertClosed(CenterAlertWindow window)
    {
        if (ReferenceEquals(CenterAlert, window)) CenterAlert = null;
    }

    /// <summary>
    /// Nudges the countdown pill while the offset slider is being dragged; the saved settings are
    /// untouched until the dialog is confirmed.
    /// </summary>
    public void PreviewWidgetOffset(int offset) => Widget?.Reposition(offset);

    public void Shutdown()
    {
        _timer.Stop();
        ActiveAlert?.Close();
        CenterAlert?.Close();
        Tray?.Dispose();
    }

    private void ApplyWidgetVisibility()
    {
        if (Widget is null) return;

        if (Settings.ShowTaskbarCountdown)
        {
            if (!Widget.IsVisible) Widget.ShowNoActivate();
        }
        else if (Widget.IsVisible)
        {
            Widget.Hide();
        }
    }

    private async void OnTimerTick(object? sender, EventArgs e)
    {
        if (_ticking) return;
        _ticking = true;

        try
        {
            await Scheduler.TickAsync();
            UpdateUi();
            Tick?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Diagnostics.Log("Timer tick failed", ex);
        }
        finally
        {
            _ticking = false;
            AlignTimerToSecond();
        }
    }

    /// <summary>
    /// Re-aims the single 1 s timer at the next wall-clock second boundary so the countdown and
    /// the prayer trigger stay sub-second accurate instead of drifting with the UI thread.
    /// </summary>
    private void AlignTimerToSecond()
    {
        var untilNextSecond = 1000 - DateTime.Now.Millisecond;
        _timer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(untilNextSecond, 50, 1000));
    }

    private void UpdateUi()
    {
        var next = Scheduler.NextKind;
        var remaining = Scheduler.Remaining;

        PanelModel.Update(Scheduler.Today, next, remaining, Scheduler.IsApproximate);

        var nextName = next is { } kind ? ArabicText.PrayerName(kind) : "—";
        var nextTime = Scheduler.NextTime is { } time ? ArabicText.FormatTime(time) : "—";
        var countdown = ArabicText.FormatCountdown(remaining);

        Widget?.UpdateContent(nextName, nextTime, countdown);
        Tray?.Update(nextName, nextTime, countdown, Settings.Mode);

        // The pill overlaps the taskbar, so it has to out-rank Explorer's own topmost taskbar window.
        // Skipped while one of our panels is open, so those stay in front of the pill.
        if (Settings.ShowTaskbarCountdown && Panel?.IsVisible != true &&
            ActiveAlert is null && CenterAlert is null && Tray?.IsMenuOpen != true)
        {
            Widget?.KeepOnTop();
        }
    }

    private void OnPrayerEntered(object? sender, PrayerKind kind)
    {
        if (Settings.Mode == AlertMode.Off) return;

        var time = Scheduler.Today is { } today && today.Times.TryGetValue(kind, out var value)
            ? value
            : DateTime.Now;

        ShowAlert(ArabicText.PrayerName(kind), ArabicText.FormatTime(time), time, Settings.AlertStyle);
    }

    /// <summary>
    /// Shows the alert immediately with the style chosen in the settings, so the user can confirm
    /// it appears in front of every window. Nothing is persisted and no schedule is touched.
    /// </summary>
    public void PreviewAlert(AlertStyle style)
    {
        var now = DateTime.Now;
        ShowAlert("تنبيه تجريبي", ArabicText.FormatTime(now), now, style);
    }

    private void ShowAlert(string name, string timeText, DateTime time, AlertStyle style)
    {
        try
        {
            // Only one alert is ever alive, so a new one reuses nothing and leaks nothing.
            ActiveAlert?.Close();
            CenterAlert?.Close();

            if (style == AlertStyle.FullScreen)
            {
                ActiveAlert = new AlertWindow(this, name, timeText, time);
                ActiveAlert.Show();
                ActiveAlert.Activate();
                ActiveAlert.Focus();

                SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(ActiveAlert).Handle);
                return;
            }

            CenterAlert = new CenterAlertWindow(this, name, timeText, time);
            CenterAlert.ShowCentered();
            SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(CenterAlert).Handle);
        }
        catch (Exception ex)
        {
            Diagnostics.Log("The prayer alert could not be shown", ex);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);
}
