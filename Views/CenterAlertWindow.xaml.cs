using System.Windows;
using System.Windows.Input;
using NEXTimer.Helpers;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Silent topmost prayer card centred on the primary monitor: prayer name, its time, the date and a
/// live "time since the prayer started" counter. Stays until dismissed (button, Esc or Enter).
/// </summary>
public partial class CenterAlertWindow : Window
{
    private readonly AppCore _core;
    private readonly DateTime _prayerTime;

    public CenterAlertWindow(AppCore core, string prayerName, string timeText, DateTime prayerTime)
    {
        _core = core;
        _prayerTime = prayerTime;

        InitializeComponent();

        PrayerNameText.Text = prayerName;
        PrayerTimeText.Text = timeText;
        DateText.Text = $"{ArabicText.WeekdayArabic(DateTime.Now.DayOfWeek)} — " +
                        ArabicText.FormatGregorianDate(DateTime.Now);

        UpdateElapsed();

        _core.Tick += OnTick;
    }

    /// <summary>Shows the card exactly in the middle of the primary monitor.</summary>
    public void ShowCentered()
    {
        // Estimated first position so the window is never created at the top-left corner.
        Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - Width) / 2);
        Top = Math.Max(0, (SystemParameters.PrimaryScreenHeight - Height) / 2);
        Opacity = 0;

        Show();
        UpdateLayout();

        Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2);
        Top = Math.Max(0, (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2);

        Opacity = 1;
        Activate();
    }

    private void OnTick(object? sender, EventArgs e) => UpdateElapsed();

    private void UpdateElapsed() =>
        ElapsedText.Text = ArabicText.FormatElapsed(DateTime.Now - _prayerTime);

    private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Escape or Key.Enter or Key.Space)) return;

        Close();
        e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        // Detach from the single shared timer so a dismissed alert leaves nothing behind.
        _core.Tick -= OnTick;
        _core.AlertClosed(this);
        base.OnClosed(e);
    }
}
