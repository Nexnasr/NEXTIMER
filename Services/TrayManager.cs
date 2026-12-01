using NEXTimer.Models;
using NEXTimer.Views;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace NEXTimer.Services;

/// <summary>
/// System tray integration: the NEX Timers logo, live tooltip
/// ("<prayer> <time> • بعد HH:mm"), left click opens the flyout, right click opens the menu.
/// </summary>
public sealed class TrayManager : IDisposable
{
    private const string TrayIcon = "pack://application:,,,/NEXTimer;component/Assets/nex-timers-tray.ico";

    private readonly AppCore _core;
    private readonly WinForms.NotifyIcon _notifyIcon;

    private TrayMenuWindow? _menu;
    private string _lastTooltip = string.Empty;

    private string _prayer = "—";
    private string _time = "—";
    private string _countdown = "٠٠:٠٠";
    private AlertMode _mode = AlertMode.Visual;

    public TrayManager(AppCore core)
    {
        _core = core;

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = LoadBrandIcon(),
            Text = "NEX Timers",
            Visible = true
        };

        _notifyIcon.MouseUp += NotifyIcon_MouseUp;
        _notifyIcon.DoubleClick += (_, _) => _core.ShowPanel();

        // Build the menu once at startup: right-click then only shows an already laid-out window.
        _menu = new TrayMenuWindow(core);
        _menu.WarmUp();
    }

    /// <summary>True while the right-click menu is on screen.</summary>
    public bool IsMenuOpen => _menu?.IsVisible == true;

    /// <summary>Refreshes the tooltip.</summary>
    public void Update(string prayer, string time, string countdown, AlertMode mode)
    {
        _prayer = prayer;
        _time = time;
        _countdown = countdown;
        _mode = mode;

        var suffix = mode == AlertMode.Off ? " (إيقاف)" : string.Empty;
        var tooltip = $"{prayer} {time} • بعد {countdown}{suffix}";

        if (tooltip.Length > 63) tooltip = tooltip[..63];

        if (tooltip == _lastTooltip) return;

        _lastTooltip = tooltip;
        _notifyIcon.Text = tooltip;
    }

    /// <summary>Re-applies the tray tooltip after a theme or accent change.</summary>
    public void RefreshTheme()
    {
        _lastTooltip = string.Empty;
        Update(_prayer, _time, _countdown, _mode);
    }

    public void ShowMenu()
    {
        _menu ??= new TrayMenuWindow(_core);

        if (_menu.IsVisible)
        {
            _menu.HideMenu();
            return;
        }

        _menu.ShowNearTray();
    }

    private void NotifyIcon_MouseUp(object? sender, WinForms.MouseEventArgs e)
    {
        if (e.Button == WinForms.MouseButtons.Left) _core.TogglePanel();
        else if (e.Button == WinForms.MouseButtons.Right) ShowMenu();
    }

    /// <summary>
    /// Loads the brand logo at the tray's own icon size; Windows then scales it per monitor DPI.
    /// </summary>
    private static Drawing.Icon LoadBrandIcon()
    {
        var size = WinForms.SystemInformation.SmallIconSize;

        try
        {
            var resource = System.Windows.Application.GetResourceStream(new Uri(TrayIcon));
            if (resource is not null)
            {
                using var stream = resource.Stream;
                using var loaded = new Drawing.Icon(stream, size);
                return (Drawing.Icon)loaded.Clone();
            }
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Tray brand icon could not be loaded", ex);
        }

        return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Icon?.Dispose();
        _notifyIcon.Dispose();
    }
}
