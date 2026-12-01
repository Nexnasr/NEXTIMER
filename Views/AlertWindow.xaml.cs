using System.Windows;
using System.Windows.Input;
using NEXTimer.Helpers;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Topmost, full-screen silent prayer banner. Being a real topmost window (not a shell toast) it is
/// not suppressed by Focus Assist / Do Not Disturb, it stays on screen until dismissed, and it keeps
/// counting the time elapsed since the prayer started.
/// </summary>
public partial class AlertWindow : Window
{
    private readonly AppCore _core;
    private readonly DateTime _prayerTime;

    public AlertWindow(AppCore core, string prayerName, string timeText, DateTime prayerTime)
    {
        _core = core;
        _prayerTime = prayerTime;

        InitializeComponent();

        PrayerNameText.Text = prayerName;
        PrayerTimeText.Text = timeText;
        DateText.Text = $"{ArabicText.WeekdayArabic(DateTime.Now.DayOfWeek)} — " +
                        ArabicText.FormatGregorianDate(DateTime.Now);

        UpdateElapsed();

        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;

        _core.Tick += OnTick;
        Loaded += (_, _) => Activate();
    }

    private void OnTick(object? sender, EventArgs e) => UpdateElapsed();

    private void UpdateElapsed() =>
        ElapsedText.Text = ArabicText.FormatElapsed(DateTime.Now - _prayerTime);

    private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();

    private void Backdrop_MouseDown(object sender, MouseButtonEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Escape or Key.Enter or Key.Space)) return;

        Close();
        e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        _core.Tick -= OnTick;
        _core.AlertClosed(this);
        base.OnClosed(e);
    }
}
