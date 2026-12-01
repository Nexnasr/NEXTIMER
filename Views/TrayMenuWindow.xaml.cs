using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NEXTimer.Models;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Custom context menu for the tray icon (flyout, theme, mode, startup, widget, settings, exit).
/// A single instance is kept alive and only shown/hidden, so right-click never re-parses the XAML.
/// </summary>
public partial class TrayMenuWindow : Window
{
    private readonly AppCore _core;
    private bool _measured;

    public TrayMenuWindow(AppCore core)
    {
        _core = core;
        InitializeComponent();
        Reload();
    }

    /// <summary>Builds the templated visual tree ahead of time so the first right-click is instant.</summary>
    public void WarmUp()
    {
        try
        {
            ApplyTemplate();
            UpdateLayout();
        }
        catch (InvalidOperationException)
        {
            // Nothing to warm before the window exists on screen; showing it lays it out instead.
        }
    }

    public void ShowNearTray()
    {
        Reload();

        Left = PreferredLeft();
        if (!_measured) Opacity = 0; // no flash at the default corner on the very first open

        Show();
        UpdateLayout();
        Reposition();
        _measured = true;
        Opacity = 1;
        Activate();
    }

    public void HideMenu() => Hide();

    /// <summary>Docks the menu in the same corner as the flyout, next to the tray icon.</summary>
    private void Reposition()
    {
        var work = SystemParameters.WorkArea;
        var height = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

        Left = PreferredLeft();
        if (height > 0) Top = Math.Max(work.Top + 8, work.Bottom - height - 10);
    }

    private double PreferredLeft()
    {
        var work = SystemParameters.WorkArea;
        var width = ActualWidth > 0 ? ActualWidth : Width;

        return ScreenLayout.Resolve(_core.Settings.FlyoutAnchor) == FlyoutAnchor.Right
            ? Math.Max(work.Left + 8, work.Right - width - 12)
            : work.Left + 12;
    }

    private void Reload()
    {
        ThemeButton.Content = _core.Settings.Theme == AppTheme.Light ? "الوضع الداكن" : "الوضع الفاتح";
        VisualButton.Content = Label("تنبيه بصري", _core.Settings.Mode == AlertMode.Visual);
        OffButton.Content = Label("إيقاف", _core.Settings.Mode == AlertMode.Off);
        StartupButton.Content = Label("تشغيل مع ويندوز", _core.Settings.StartWithWindows);
        WidgetButton.Content = Label("عدّاد شريط المهام", _core.Settings.ShowTaskbarCountdown);
    }

    private static string Label(string text, bool isChecked) => (isChecked ? "✓  " : "     ") + text;

    private void Window_Deactivated(object sender, EventArgs e) => Hide();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;

        Hide();
        e.Handled = true;
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _core.ShowPanel();
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        _core.ToggleTheme();
        Reload();
    }

    private void Mode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse<AlertMode>(tag, out var mode)) return;

        _core.SetMode(mode);
        Reload();
    }

    private void Startup_Click(object sender, RoutedEventArgs e)
    {
        _core.StartWithWindows = !_core.StartWithWindows;
        Reload();
    }

    private void Widget_Click(object sender, RoutedEventArgs e)
    {
        _core.ShowTaskbarCountdown = !_core.ShowTaskbarCountdown;
        Reload();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        new SettingsWindow(_core).ShowDialog();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        Application.Current.Shutdown();
    }
}
