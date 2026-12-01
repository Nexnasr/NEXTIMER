using NEXTimer.Helpers;

namespace NEXTimer.Services;

/// <summary>Tabular (Kuwaiti algorithm) Gregorian -> Hijri conversion used when the API is unreachable.</summary>
public static class HijriDate
{
    public static readonly string[] MonthNames =
    {
        "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
        "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"
    };

    public static (int Year, int Month, int Day) FromGregorian(DateOnly date)
    {
        var julianDay = JulianDay(date);

        var l = julianDay - 1948440 + 10632;
        var n = (l - 1) / 10631;
        l -= 10631 * n + 354;

        var j = (10985 - l) / 5316 * ((50 * l) / 17719)
                + l / 5670 * ((43 * l) / 15238);

        l = l - (30 - j) / 15 * ((17719 * j) / 50)
              - j / 16 * ((15238 * j) / 43)
              + 29;

        var month = (24 * l) / 709;
        var day = l - (709 * month) / 24;
        var year = 30 * n + j - 30;

        // Clamp just in case of boundary rounding.
        if (month is < 1 or > 12) month = 1;
        if (day is < 1 or > 30) day = 1;

        return ((int)year, (int)month, (int)day);
    }

    public static string Text(DateOnly date)
    {
        var (year, month, day) = FromGregorian(date);
        return ArabicText.FormatHijriDate(day, MonthNames[month - 1], year);
    }

    private static long JulianDay(DateOnly date)
    {
        var a = (14 - date.Month) / 12;
        var y = date.Year + 4800 - a;
        var m = date.Month + 12 * a - 3;

        return date.Day
               + (153L * m + 2) / 5
               + 365L * y
               + y / 4
               - y / 100
               + y / 400
               - 32045;
    }
}
