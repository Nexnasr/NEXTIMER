using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using NEXTimer.Helpers;
using NEXTimer.Models;

namespace NEXTimer.ViewModels;

/// <summary>One row in the prayer list (name on the right, time on the left).</summary>
public sealed class PrayerRow : INotifyPropertyChanged
{
    private bool _isNext;

    public PrayerRow(PrayerKind kind, string name, string timeText)
    {
        Kind = kind;
        Name = name;
        TimeText = timeText;
    }

    public PrayerKind Kind { get; }
    public string Name { get; }
    public string TimeText { get; }

    /// <summary>True for the upcoming prayer (highlighted and marked with an arrow).</summary>
    public bool IsNext
    {
        get => _isNext;
        set
        {
            if (_isNext == value) return;
            _isNext = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>State shown in the flyout.</summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private string _weekday = "—";
    private string _hijriText = "—";
    private string _location = "—";
    private string _countdownText = "٠٠:٠٠";
    private string _nextLabel = "—";
    private bool _isApproximate;
    private DateOnly? _loadedDate;

    public ObservableCollection<PrayerRow> Prayers { get; } = new();

    public string Ayah => ArabicText.Ayah;

    public string ApproximateNote => "أوقات تقديرية محسوبة محليًا — تعذر الاتصال بالخادم";

    public string Weekday
    {
        get => _weekday;
        private set => Set(ref _weekday, value);
    }

    public string HijriText
    {
        get => _hijriText;
        private set => Set(ref _hijriText, value);
    }

    public string Location
    {
        get => _location;
        private set => Set(ref _location, value);
    }

    public string CountdownText
    {
        get => _countdownText;
        private set => Set(ref _countdownText, value);
    }

    public string NextLabel
    {
        get => _nextLabel;
        private set => Set(ref _nextLabel, value);
    }

    public bool IsApproximate
    {
        get => _isApproximate;
        private set => Set(ref _isApproximate, value);
    }

    public void Update(PrayerDay? day, PrayerKind? next, TimeSpan remaining, bool approximate)
    {
        if (day is not null && (_loadedDate != day.Date || Prayers.Count == 0))
        {
            Prayers.Clear();
            foreach (var kind in Enum.GetValues<PrayerKind>())
            {
                if (day.Times.TryGetValue(kind, out var time))
                    Prayers.Add(new PrayerRow(kind, ArabicText.PrayerName(kind), ArabicText.FormatTime(time)));
            }

            Weekday = day.WeekdayArabic;
            HijriText = day.HijriText;
            Location = $"{day.City} - {day.Country}";
            _loadedDate = day.Date;
        }

        foreach (var row in Prayers) row.IsNext = next == row.Kind;

        CountdownText = ArabicText.FormatCountdown(remaining);
        NextLabel = next is { } kindName ? ArabicText.PrayerName(kindName) : "—";
        IsApproximate = approximate;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
