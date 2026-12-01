using System.Text;
using NEXTimer.Models;

namespace NEXTimer.Helpers;

/// <summary>Arabic text/number formatting shared by the flyout, the taskbar widget and the tray tooltip.</summary>
public static class ArabicText
{
    private static readonly char[] ArabicDigits = "٠١٢٣٤٥٦٧٨٩".ToCharArray();

    /// <summary>Quran 4:103 - shown in the flyout footer.</summary>
    public const string Ayah = "إِنَّ الصَّلَاةَ كَانَتْ عَلَى الْمُؤْمِنِينَ كِتَابًا مَّوْقُوتًا";

    public static string ToArabicDigits(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var builder = new StringBuilder(input.Length);
        foreach (var character in input)
        {
            builder.Append(character is >= '0' and <= '9'
                ? ArabicDigits[character - '0']
                : character);
        }

        return builder.ToString();
    }

    /// <summary>Formats a time as 12-hour Arabic, e.g. 0:35 -> "١٢:٣٥ ص".</summary>
    public static string FormatTime(DateTime time)
    {
        var hour = time.Hour % 12;
        if (hour == 0) hour = 12;

        var suffix = time.Hour < 12 ? "ص" : "م";
        return ToArabicDigits($"{hour}:{time.Minute:00}") + " " + suffix;
    }

    /// <summary>Formats a remaining duration as HH:mm in Arabic digits, e.g. "٠٧:٥٦".</summary>
    public static string FormatCountdown(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;

        var hours = (int)remaining.TotalHours;
        return ToArabicDigits($"{hours:00}:{remaining.Minutes:00}");
    }

    public static string FormatGregorianDate(DateTime date) =>
        ToArabicDigits($"{date.Day}/{date.Month}/{date.Year}");

    public static string FormatHijriDate(int day, string monthName, int year) =>
        $"{ToArabicDigits(day.ToString())} {monthName} {ToArabicDigits(year.ToString())}";

    public static string PrayerName(PrayerKind kind) => kind switch
    {
        PrayerKind.Fajr => "الفجر",
        PrayerKind.Sunrise => "الشروق",
        PrayerKind.Dhuhr => "الظهر",
        PrayerKind.Asr => "العصر",
        PrayerKind.Maghrib => "المغرب",
        PrayerKind.Isha => "العشاء",
        _ => string.Empty
    };

    public static string ModeName(AlertMode mode) => mode switch
    {
        AlertMode.Visual => "تنبيه بصري",
        _ => "وضع الإيقاف"
    };

    /// <summary>Elapsed time since the prayer started, e.g. "٠٢:٤١".</summary>
    public static string FormatElapsed(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;

        var minutes = (int)elapsed.TotalMinutes;
        return ToArabicDigits($"{minutes:00}:{elapsed.Seconds:00}");
    }

    /// <summary>Weekday names starting with Sunday (the Arabic week starts on Sunday).</summary>
    public static readonly string[] Weekdays =
    {
        "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"
    };

    public static string WeekdayArabic(DayOfWeek day) => Weekdays[(int)day];

    /// <summary>Removes Arabic diacritics so API strings like "جُمادى الآخرة" read like the reference.</summary>
    public static string StripTashkeel(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is >= '\u064B' and <= '\u0652') continue; // harakat
            if (character is >= '\u0670' and <= '\u0670') continue; // superscript alef
            if (character is >= '\u06D6' and <= '\u06ED') continue; // Quranic marks
            builder.Append(character);
        }

        return builder.ToString().Trim();
    }
}
