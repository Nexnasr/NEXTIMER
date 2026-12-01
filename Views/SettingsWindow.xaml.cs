using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using Microsoft.Win32;
using NEXTimer.Helpers;
using NEXTimer.Models;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Settings dialog: theme, accent colour, panel brightness, location, calculation method,
/// alert mode, startup and taskbar widget. Visual changes preview instantly and revert on cancel.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly AppCore _core;
    private readonly AppSettings _draft;

    private readonly AppTheme _originalTheme;
    private readonly string _originalAccent;
    private readonly int _originalBrightness;
    private readonly int _originalWidgetOffset;

    private bool _loading = true;
    private bool _saved;

    public SettingsWindow(AppCore core)
    {
        _core = core;
        _draft = core.Settings.Clone();

        _originalTheme = _draft.Theme;
        _originalAccent = _draft.AccentColor;
        _originalBrightness = _draft.PanelOpacity;
        _originalWidgetOffset = _draft.WidgetOffset;

        InitializeComponent();
        BuildStyleChips();
        BuildAccentChips();
        BuildMethodChips();
        LoadDraft();

        VersionText.Text = $"الإصدار {ArabicText.ToArabicDigits(AppVersion())}";

        _loading = false;
    }

    /// <summary>One chip per interface style (dark, light, midnight, sepia).</summary>
    private void BuildStyleChips()
    {
        foreach (var (theme, name) in ThemeManager.Styles)
        {
            var chip = new RadioButton
            {
                Style = (Style)FindResource("ChipRadio"),
                Content = name,
                GroupName = "Theme",
                Tag = theme
            };

            chip.Checked += Theme_Checked;
            StylePanel.Children.Add(chip);
        }
    }

    private static string AppVersion()
    {
        var version = typeof(SettingsWindow).Assembly.GetName().Version ?? new Version(1, 0, 0);
        return $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";
    }

    private void BuildAccentChips()
    {
        foreach (var preset in ThemeManager.Presets)
        {
            if (!ThemeManager.TryParseColor(preset.Hex, out var color)) continue;

            var chip = new RadioButton
            {
                Style = (Style)FindResource("AccentChip"),
                GroupName = "Accent",
                Tag = preset.Hex,
                ToolTip = preset.Name,
                Background = new SolidColorBrush(color)
            };

            chip.Checked += Accent_Checked;
            AccentPanel.Children.Add(chip);
        }
    }

    private void BuildMethodChips()
    {
        foreach (var method in CalculationMethod.All)
        {
            var chip = new RadioButton
            {
                Style = (Style)FindResource("ChipRadio"),
                Content = method.NameArabic,
                GroupName = "Method",
                Tag = method.Id,
                Margin = new Thickness(0, 0, 8, 8)
            };

            chip.Checked += (_, _) => _draft.MethodId = method.Id;
            MethodPanel.Children.Add(chip);
        }
    }

    private void LoadDraft()
    {
        CityBox.Text = _draft.City;
        CountryBox.Text = _draft.Country;
        StartupCheck.IsChecked = _draft.StartWithWindows;
        WidgetCheck.IsChecked = _draft.ShowTaskbarCountdown;
        AccentHexBox.Text = _draft.AccentColor;
        BrightnessSlider.Value = _draft.PanelOpacity;
        BrightnessValue.Text = ArabicText.ToArabicDigits($"{_draft.PanelOpacity}%");

        foreach (var chip in StylePanel.Children.OfType<RadioButton>())
        {
            if (chip.Tag is AppTheme theme && theme == _draft.Theme) chip.IsChecked = true;
        }

        foreach (var chip in AccentPanel.Children.OfType<RadioButton>())
        {
            if (string.Equals(chip.Tag as string, _draft.AccentColor, StringComparison.OrdinalIgnoreCase))
                chip.IsChecked = true;
        }

        foreach (var chip in MethodPanel.Children.OfType<RadioButton>())
        {
            if (chip.Tag is int id && id == _draft.MethodId) chip.IsChecked = true;
        }

        if (_draft.Mode == AlertMode.Off) ModeOff.IsChecked = true;
        else ModeVisual.IsChecked = true;

        switch (_draft.FlyoutAnchor)
        {
            case FlyoutAnchor.Right:
                FlyoutRight.IsChecked = true;
                break;
            case FlyoutAnchor.Auto:
                FlyoutAuto.IsChecked = true;
                break;
            default:
                FlyoutLeft.IsChecked = true;
                break;
        }

        if (_draft.WidgetAnchor == WidgetAnchor.Right) WidgetRight.IsChecked = true;
        else WidgetLeft.IsChecked = true;

        OffsetSlider.Value = _draft.WidgetOffset;
        OffsetValue.Text = FormatOffset(_draft.WidgetOffset);

        if (_draft.AlertStyle == AlertStyle.FullScreen) AlertFull.IsChecked = true;
        else AlertCenter.IsChecked = true;
    }

    private void Preview() =>
        ThemeManager.Apply(_draft.Theme, _draft.AccentColor, _draft.PanelOpacity);

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not RadioButton { Tag: AppTheme theme }) return;

        _draft.Theme = theme;
        Preview();
    }

    private void Accent_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not RadioButton { Tag: string hex }) return;

        _draft.AccentColor = hex;

        _loading = true;
        AccentHexBox.Text = hex;
        _loading = false;

        Preview();
    }

    private void AccentHex_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;

        var text = AccentHexBox.Text.Trim();
        if (!ThemeManager.TryParseColor(text, out var color)) return;

        _draft.AccentColor = $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        _loading = true;
        foreach (var chip in AccentPanel.Children.OfType<RadioButton>())
            chip.IsChecked = string.Equals(chip.Tag as string, _draft.AccentColor,
                StringComparison.OrdinalIgnoreCase);
        _loading = false;

        Preview();
    }

    private void Brightness_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _draft.PanelOpacity = (int)Math.Round(e.NewValue);
        BrightnessValue.Text = ArabicText.ToArabicDigits($"{_draft.PanelOpacity}%");
        Preview();
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _draft.Mode = string.Equals((sender as RadioButton)?.Tag as string, "Off",
            StringComparison.OrdinalIgnoreCase)
            ? AlertMode.Off
            : AlertMode.Visual;
    }

    private void Flyout_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        var tag = (sender as RadioButton)?.Tag as string;

        _draft.FlyoutAnchor = tag switch
        {
            "Right" => FlyoutAnchor.Right,
            "Auto" => FlyoutAnchor.Auto,
            _ => FlyoutAnchor.Left
        };
    }

    private void AlertStyle_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _draft.AlertStyle = string.Equals((sender as RadioButton)?.Tag as string, "FullScreen",
            StringComparison.OrdinalIgnoreCase)
            ? AlertStyle.FullScreen
            : AlertStyle.Center;
    }

    private void Offset_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _draft.WidgetOffset = (int)Math.Round(e.NewValue);
        OffsetValue.Text = FormatOffset(_draft.WidgetOffset);

        // Live preview: the pill moves while the slider is dragged, without touching settings.json.
        _core.PreviewWidgetOffset(_draft.WidgetOffset);
    }

    private static string FormatOffset(int offset) =>
        ArabicText.ToArabicDigits(offset > 0 ? $"+{offset}" : offset.ToString()) + " بكسل";

    private void WidgetAnchor_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _draft.WidgetAnchor = string.Equals((sender as RadioButton)?.Tag as string, "Right",
            StringComparison.OrdinalIgnoreCase)
            ? WidgetAnchor.Right
            : WidgetAnchor.Left;
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    /// <summary>Shows the real alert right now with the style currently selected in the draft.</summary>
    private void TestAlert_Click(object sender, RoutedEventArgs e)
    {
        var style = AlertFull.IsChecked == true ? AlertStyle.FullScreen : AlertStyle.Center;

        _core.PreviewAlert(style);

        TestAlertStatus.Foreground = (Brush)FindResource("AccentTextBrush");
        TestAlertStatus.Text = "تم العرض — يُغلق بـ Esc أو زر الإغلاق داخل التنبيه.";
    }

    private void Github_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Diagnostics.Log("Could not open the GitHub repository", ex);
        }

        e.Handled = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _draft.City = string.IsNullOrWhiteSpace(CityBox.Text) ? "Amman" : CityBox.Text.Trim();
        _draft.Country = string.IsNullOrWhiteSpace(CountryBox.Text) ? "Jordan" : CountryBox.Text.Trim();
        _draft.StartWithWindows = StartupCheck.IsChecked == true;
        _draft.ShowTaskbarCountdown = WidgetCheck.IsChecked == true;
        _draft.FlyoutAnchor = FlyoutRight.IsChecked == true
            ? FlyoutAnchor.Right
            : FlyoutAuto.IsChecked == true
                ? FlyoutAnchor.Auto
                : FlyoutAnchor.Left;
        _draft.WidgetAnchor = WidgetRight.IsChecked == true ? WidgetAnchor.Right : WidgetAnchor.Left;
        _draft.WidgetOffset = (int)Math.Round(OffsetSlider.Value);
        _draft.AlertStyle = AlertFull.IsChecked == true ? AlertStyle.FullScreen : AlertStyle.Center;

        _saved = true;
        _core.ApplySettings(_draft);
        Close();
    }

    private async void Detect_Click(object sender, RoutedEventArgs e)
    {
        DetectButton.IsEnabled = false;
        DetectStatus.Foreground = (Brush)FindResource("TextMutedBrush");
        DetectStatus.Text = "جارٍ تحديد الموقع...";

        var location = await PrayerService.DetectLocationAsync();

        if (location is null)
        {
            DetectStatus.Foreground = new SolidColorBrush(Color.FromRgb(217, 141, 141));
            DetectStatus.Text = "تعذر تحديد الموقع — تحقق من الاتصال";
        }
        else
        {
            _draft.City = location.City;
            _draft.Country = location.Country;
            _draft.Latitude = location.Latitude;
            _draft.Longitude = location.Longitude;

            CityBox.Text = location.City;
            CountryBox.Text = location.Country;

            DetectStatus.Foreground = (Brush)FindResource("AccentTextBrush");
            DetectStatus.Text = $"تم: {location.City} — {location.Country}";
        }

        DetectButton.IsEnabled = true;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;

        Close();
        e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        // Unsaved previews must not leak into the running app.
        if (!_saved)
        {
            ThemeManager.Apply(_originalTheme, _originalAccent, _originalBrightness);
            _core.PreviewWidgetOffset(_originalWidgetOffset);
        }

        base.OnClosed(e);
    }
}
