using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>
/// Tracks the current/next prayer for today and tomorrow, refreshed by a 1-second tick.
/// Raises <see cref="PrayerEntered"/> once per prayer, within ~30s of its exact time.
/// </summary>
public sealed class PrayerScheduler
{
    private static readonly TimeSpan AlertWindow = TimeSpan.FromSeconds(30);

    private readonly PrayerService _service;
    private readonly HashSet<string> _fired = new(StringComparer.Ordinal);

    public PrayerScheduler(PrayerService service) => _service = service;

    public PrayerDay? Today { get; private set; }
    public PrayerDay? Tomorrow { get; private set; }

    public PrayerKind? NextKind { get; private set; }
    public DateTime? NextTime { get; private set; }

    /// <summary>The prayer whose window we are currently in (Isha after Isha, Fajr before sunrise).</summary>
    public PrayerKind? ActiveKind { get; private set; }

    public TimeSpan Remaining => NextTime is { } time ? time - DateTime.Now : TimeSpan.Zero;

    public bool IsApproximate => Today?.IsLocallyCalculated ?? false;

    public event EventHandler<PrayerKind>? PrayerEntered;
    public event EventHandler? ScheduleChanged;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadDayAsync(DateOnly.FromDateTime(DateTime.Now), cancellationToken).ConfigureAwait(true);
        UpdateNext(DateTime.Now);
        ScheduleChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Called once per second by the app timer; cheap (no I/O unless the date changed).</summary>
    public async Task TickAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;

        if (Today is null || Today.Date != DateOnly.FromDateTime(now))
            await LoadDayAsync(DateOnly.FromDateTime(now), cancellationToken).ConfigureAwait(true);

        UpdateNext(now);
        RaiseDue(now);
    }

    private async Task LoadDayAsync(DateOnly date, CancellationToken cancellationToken)
    {
        Today = await _service.GetDayAsync(date, cancellationToken).ConfigureAwait(true);
        Tomorrow = null;

        try
        {
            Tomorrow = await _service.GetDayAsync(date.AddDays(1), cancellationToken).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Tomorrow's schedule could not be loaded", ex);
        }

        ScheduleChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateNext(DateTime now)
    {
        if (Today is null)
        {
            NextKind = null;
            NextTime = null;
            return;
        }

        var ordered = Today.Times.OrderBy(pair => pair.Value).ToList();
        var upcoming = ordered.FirstOrDefault(pair => pair.Value > now);

        if (upcoming.Value != default)
        {
            NextKind = upcoming.Key;
            NextTime = upcoming.Value;
        }
        else if (Tomorrow is not null && Tomorrow.Times.TryGetValue(PrayerKind.Fajr, out var tomorrowFajr))
        {
            NextKind = PrayerKind.Fajr;
            NextTime = tomorrowFajr;
        }
        else if (Today.Times.TryGetValue(PrayerKind.Fajr, out var fajr))
        {
            NextKind = PrayerKind.Fajr;
            NextTime = fajr.AddDays(1);
        }

        var current = ordered.LastOrDefault(pair => pair.Value <= now);
        ActiveKind = current.Value != default ? current.Key : PrayerKind.Isha;
    }

    private void RaiseDue(DateTime now)
    {
        if (Today is null) return;

        foreach (var (kind, time) in Today.Times)
        {
            if (kind == PrayerKind.Sunrise) continue; // informational entry, no alert

            var delta = now - time;
            if (delta < TimeSpan.Zero || delta > AlertWindow) continue;

            var key = $"{Today.Date:yyyyMMdd}:{kind}";
            if (_fired.Add(key)) PrayerEntered?.Invoke(this, kind);
        }
    }
}
