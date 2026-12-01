using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using NEXTimer.Helpers;
using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>
/// Owns prayer-time data: Aladhan API (calendarByCity), a month-sized JSON cache on disk, and an
/// offline calculator fallback. Every call is safe when offline - it degrades instead of throwing.
/// </summary>
public sealed class PrayerService
{
    private static readonly HttpClient Http = CreateClient();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    private readonly SettingsStore _store;
    private readonly Dictionary<string, MonthSchedule> _months = new(StringComparer.OrdinalIgnoreCase);

    public PrayerService(SettingsStore store, AppSettings settings)
    {
        _store = store;
        Settings = settings;
    }

    public AppSettings Settings { get; set; }

    /// <summary>Drops in-memory months (call after city/method changes or an explicit refresh).</summary>
    public void Invalidate() => _months.Clear();

    public async Task<PrayerDay?> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var month = await GetMonthAsync(date.Year, date.Month, cancellationToken).ConfigureAwait(false);
        var day = month?.Days.FirstOrDefault(d =>
            string.Equals(d.Date, date.ToString("yyyy-MM-dd"), StringComparison.Ordinal));

        if (day is null) return null;

        var times = new Dictionary<PrayerKind, DateTime>();
        var pairs = new (PrayerKind Kind, string Value)[]
        {
            (PrayerKind.Fajr, day.Fajr),
            (PrayerKind.Sunrise, day.Sunrise),
            (PrayerKind.Dhuhr, day.Dhuhr),
            (PrayerKind.Asr, day.Asr),
            (PrayerKind.Maghrib, day.Maghrib),
            (PrayerKind.Isha, day.Isha)
        };

        foreach (var (kind, value) in pairs)
        {
            if (TryParseClock(value, out var clock))
                times[kind] = date.ToDateTime(clock);
        }

        if (times.Count < 6) return null;

        return new PrayerDay
        {
            Date = date,
            WeekdayArabic = string.IsNullOrWhiteSpace(day.WeekdayArabic)
                ? ArabicText.WeekdayArabic(date.DayOfWeek)
                : day.WeekdayArabic,
            HijriText = BuildHijriText(day, date),
            City = Settings.City,
            Country = Settings.Country,
            Times = times,
            IsLocallyCalculated = string.Equals(month!.Source, "local", StringComparison.OrdinalIgnoreCase)
        };
    }

    public async Task<MonthSchedule?> GetMonthAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var inMemoryKey = $"{year:0000}-{month:00}";
        if (_months.TryGetValue(inMemoryKey, out var cached)) return cached;

        var cachedOnDisk = ReadMonthCache(year, month);
        if (cachedOnDisk is not null)
        {
            _months[inMemoryKey] = cachedOnDisk;
            return cachedOnDisk;
        }

        MonthSchedule? fetched = null;
        try
        {
            fetched = await FetchMonthAsync(year, month, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Diagnostics.Log($"Aladhan sync failed for {year}-{month:00}; using local data", ex);
        }

        if (fetched is not null)
        {
            _months[inMemoryKey] = fetched;
            WriteMonthCache(year, month, fetched);
            return fetched;
        }

        var local = BuildLocalMonth(year, month);
        _months[inMemoryKey] = local;
        return local;
    }

    /// <summary>Best-effort IP geolocation for the settings dialog. Returns null when offline.</summary>
    public static async Task<GeoLocation?> DetectLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await Http
                .GetAsync("http://ip-api.com/json/?fields=status,country,city,lat,lon", cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var payload = await JsonSerializer
                .DeserializeAsync<IpApiResponse>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);

            if (payload?.Status != "success" || string.IsNullOrWhiteSpace(payload.City)) return null;

            return new GeoLocation(payload.City!, payload.Country ?? string.Empty, payload.Lat, payload.Lon);
        }
        catch (Exception ex)
        {
            Diagnostics.Log("IP location detection failed", ex);
            return null;
        }
    }

    private async Task<MonthSchedule?> FetchMonthAsync(int year, int month, CancellationToken cancellationToken)
    {
        var city = Uri.EscapeDataString(Settings.City ?? string.Empty);
        var country = Uri.EscapeDataString(Settings.Country ?? string.Empty);
        var url = $"https://api.aladhan.com/v1/calendarByCity/{year}/{month}?city={city}&country={country}&method={Settings.MethodId}";

        using var response = await Http.GetAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var payload = await JsonSerializer
            .DeserializeAsync<AladhanCalendarResponse>(stream, JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        if (payload?.Data is null || payload.Data.Count == 0) return null;

        var schedule = new MonthSchedule
        {
            Year = year,
            Month = month,
            City = Settings.City ?? string.Empty,
            Country = Settings.Country ?? string.Empty,
            MethodId = Settings.MethodId,
            Source = "api",
            UpdatedUtc = DateTime.UtcNow
        };

        foreach (var item in payload.Data)
        {
            if (item.Timings is null || item.Date is null) continue;

            var gregorian = item.Date.Gregorian?.Date;
            if (!DateTime.TryParseExact(gregorian, "dd-MM-yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var parsedDate))
            {
                continue;
            }

            schedule.Days.Add(new DaySchedule
            {
                Date = parsedDate.ToString("yyyy-MM-dd"),
                Fajr = ClockOf(item.Timings, "Fajr"),
                Sunrise = ClockOf(item.Timings, "Sunrise"),
                Dhuhr = ClockOf(item.Timings, "Dhuhr"),
                Asr = ClockOf(item.Timings, "Asr"),
                Maghrib = ClockOf(item.Timings, "Maghrib"),
                Isha = ClockOf(item.Timings, "Isha"),
                HijriDay = item.Date.Hijri?.Day ?? string.Empty,
                HijriMonth = ArabicText.StripTashkeel(item.Date.Hijri?.Month?.Arabic),
                HijriYear = item.Date.Hijri?.Year ?? string.Empty,
                WeekdayArabic = ArabicText.StripTashkeel(item.Date.Hijri?.Weekday?.Arabic)
            });
        }

        if (schedule.Days.Count == 0) return null;

        schedule.Days.Sort((a, b) => string.CompareOrdinal(a.Date, b.Date));
        return schedule;
    }

    private MonthSchedule BuildLocalMonth(int year, int month)
    {
        var method = CalculationMethod.ById(Settings.MethodId);
        var schedule = new MonthSchedule
        {
            Year = year,
            Month = month,
            City = Settings.City,
            Country = Settings.Country,
            MethodId = Settings.MethodId,
            Source = "local",
            UpdatedUtc = DateTime.UtcNow
        };

        var daysInMonth = DateTime.DaysInMonth(year, month);
        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateOnly(year, month, day);
            var times = PrayerTimesCalculator.Calculate(
                date, Settings.Latitude, Settings.Longitude, method);
            var hijri = HijriDate.FromGregorian(date);

            schedule.Days.Add(new DaySchedule
            {
                Date = date.ToString("yyyy-MM-dd"),
                Fajr = ClockText(times[PrayerKind.Fajr]),
                Sunrise = ClockText(times[PrayerKind.Sunrise]),
                Dhuhr = ClockText(times[PrayerKind.Dhuhr]),
                Asr = ClockText(times[PrayerKind.Asr]),
                Maghrib = ClockText(times[PrayerKind.Maghrib]),
                Isha = ClockText(times[PrayerKind.Isha]),
                HijriDay = hijri.Day.ToString(),
                HijriMonth = HijriDate.MonthNames[hijri.Month - 1],
                HijriYear = hijri.Year.ToString(),
                WeekdayArabic = ArabicText.WeekdayArabic(date.DayOfWeek)
            });
        }

        return schedule;
    }

    private string CachePath(int year, int month) =>
        Path.Combine(_store.CacheDirectory,
            $"{Slug(Settings.City)}-{Slug(Settings.Country)}-{Settings.MethodId}-{year:0000}-{month:00}.json");

    private MonthSchedule? ReadMonthCache(int year, int month)
    {
        try
        {
            var path = CachePath(year, month);
            if (!File.Exists(path)) return null;

            var schedule = JsonSerializer.Deserialize<MonthSchedule>(File.ReadAllText(path), JsonOptions);
            return schedule?.Days.Count > 0 ? schedule : null;
        }
        catch (Exception ex)
        {
            Diagnostics.Log("Monthly cache could not be read", ex);
            return null;
        }
    }

    private void WriteMonthCache(int year, int month, MonthSchedule schedule)
    {
        try
        {
            File.WriteAllText(CachePath(year, month), JsonSerializer.Serialize(schedule, JsonOptions));
        }
        catch (Exception ex)
        {
            Diagnostics.Log("Monthly cache could not be written", ex);
        }
    }

    private static string BuildHijriText(DaySchedule day, DateOnly date)
    {
        if (int.TryParse(day.HijriDay, out var hijriDay) && int.TryParse(day.HijriYear, out var hijriYear)
            && !string.IsNullOrWhiteSpace(day.HijriMonth))
        {
            return ArabicText.FormatHijriDate(hijriDay, day.HijriMonth, hijriYear);
        }

        return HijriDate.Text(date);
    }

    private static string ClockOf(Dictionary<string, string> timings, string key) =>
        timings.TryGetValue(key, out var raw) ? raw.Split(' ')[0].Trim() : string.Empty;

    private static string ClockText(DateTime time) => $"{time:HH:mm}";

    private static bool TryParseClock(string? value, out TimeOnly clock)
    {
        clock = default;
        return !string.IsNullOrWhiteSpace(value)
               && TimeOnly.TryParseExact(value.Trim(), "H:mm",
                   System.Globalization.CultureInfo.InvariantCulture,
                   System.Globalization.DateTimeStyles.None, out clock);
    }

    private static string Slug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "default";
        var cleaned = value.Trim().Replace(' ', '-');
        foreach (var invalid in Path.GetInvalidFileNameChars())
            cleaned = cleaned.Replace(invalid, '-');
        return cleaned.ToLowerInvariant();
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NEXTimer/1.0 (+WPF prayer times)");
        return client;
    }

    // ---- Aladhan payload -------------------------------------------------

    private sealed class AladhanCalendarResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("data")] public List<AladhanDay>? Data { get; set; }
    }

    private sealed class AladhanDay
    {
        [JsonPropertyName("timings")] public Dictionary<string, string>? Timings { get; set; }
        [JsonPropertyName("date")] public AladhanDate? Date { get; set; }
    }

    private sealed class AladhanDate
    {
        [JsonPropertyName("gregorian")] public AladhanGregorian? Gregorian { get; set; }
        [JsonPropertyName("hijri")] public AladhanHijri? Hijri { get; set; }
    }

    private sealed class AladhanGregorian
    {
        [JsonPropertyName("date")] public string? Date { get; set; }
    }

    private sealed class AladhanHijri
    {
        [JsonPropertyName("day")] public string? Day { get; set; }
        [JsonPropertyName("year")] public string? Year { get; set; }
        [JsonPropertyName("month")] public AladhanMonth? Month { get; set; }
        [JsonPropertyName("weekday")] public AladhanWeekday? Weekday { get; set; }
    }

    private sealed class AladhanMonth
    {
        [JsonPropertyName("number")] public int Number { get; set; }
        [JsonPropertyName("ar")] public string? Arabic { get; set; }
    }

    private sealed class AladhanWeekday
    {
        [JsonPropertyName("ar")] public string? Arabic { get; set; }
    }

    private sealed class IpApiResponse
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("country")] public string? Country { get; set; }
        [JsonPropertyName("city")] public string? City { get; set; }
        [JsonPropertyName("lat")] public double Lat { get; set; }
        [JsonPropertyName("lon")] public double Lon { get; set; }
    }
}

/// <summary>Persisted month of prayer times (one JSON file per month, city and method).</summary>
public sealed class MonthSchedule
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public int MethodId { get; set; }

    /// <summary>"api" for server data, "local" for the offline calculator (never written to disk).</summary>
    public string Source { get; set; } = "api";

    public DateTime UpdatedUtc { get; set; }
    public List<DaySchedule> Days { get; set; } = new();
}

public sealed class DaySchedule
{
    public string Date { get; set; } = string.Empty;
    public string Fajr { get; set; } = string.Empty;
    public string Sunrise { get; set; } = string.Empty;
    public string Dhuhr { get; set; } = string.Empty;
    public string Asr { get; set; } = string.Empty;
    public string Maghrib { get; set; } = string.Empty;
    public string Isha { get; set; } = string.Empty;
    public string HijriDay { get; set; } = string.Empty;
    public string HijriMonth { get; set; } = string.Empty;
    public string HijriYear { get; set; } = string.Empty;
    public string WeekdayArabic { get; set; } = string.Empty;
}
