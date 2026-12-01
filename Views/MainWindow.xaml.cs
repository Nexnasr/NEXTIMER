using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NEXTimer.Models;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Borderless flyout shown above the taskbar on the edge chosen in settings (left for a mirrored
/// RTL taskbar); hides as soon as it loses focus.
/// </summary>
public partial class MainWindow : Window
{
    private readonly AppCore _core;
    private bool _measured;

    public MainWindow(AppCore core)
    {
        _core = core;
        InitializeComponent();
        DataContext = core.PanelModel;

        ThemeManager.Changed += OnThemeChanged;
        UpdateThemeIcon();
    }

    /// <summary>Positions the panel on the configured edge and shows it.</summary>
    public void ShowAboveTray()
    {
        Left = PreferredLeft();
        if (!_measured) Opacity = 0; // never flash at the default corner before the height is known

        Show();
        UpdateLayout();
        Reposition();
        _measured = true;
        Opacity = 1;
        Activate();
    }

    /// <summary>Re-anchors the panel after the position setting changed.</summary>
    public void Reposition()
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

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateThemeIcon();

    private void UpdateThemeIcon()
    {
        if (SunIcon is null || MoonIcon is null) return;

        // Dark theme shows the sun (switch to day), light theme shows the moon.
        SunIcon.Visibility = ThemeManager.IsLight ? Visibility.Collapsed : Visibility.Visible;
        MoonIcon.Visibility = ThemeManager.IsLight ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Window_Deactivated(object sender, EventArgs e) => Hide();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;

        Hide();
        e.Handled = true;
    }

    private void Theme_Click(object sender, RoutedEventArgs e) => _core.ToggleTheme();

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        new SettingsWindow(_core).ShowDialog();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => _ = _core.RefreshAsync();
}
