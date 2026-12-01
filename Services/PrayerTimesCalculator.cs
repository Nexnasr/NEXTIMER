using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>
/// Offline prayer-time calculator (PrayTimes-style solar equations). Used only when neither the
/// Aladhan API nor the monthly cache is available, so the app never shows an empty schedule.
/// </summary>
public static class PrayerTimesCalculator
{
    private const double DegToRad = Math.PI / 180.0;
    private const double RiseSetAngle = 0.833; // sun altitude at sunrise/sunset (deg)

    public static Dictionary<PrayerKind, DateTime> Calculate(
        DateOnly date,
        double latitude,
        double longitude,
        CalculationMethod method)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var timezone = TimeZoneInfo.Local.GetUtcOffset(dayStart).TotalHours;
        var julianDay = JulianDay(date);

        double MidDay(double fraction)
        {
            var (_, equation) = SunPosition(julianDay + fraction);
            return FixHour(12.0 - equation);
        }

        double SunAngleTime(double angle, double fraction, bool beforeNoon)
        {
            var (declination, _) = SunPosition(julianDay + fraction);
            var noon = MidDay(fraction);

            var numerator = -Math.Sin(angle * DegToRad)
                            - Math.Sin(declination * DegToRad) * Math.Sin(latitude * DegToRad);
            var denominator = Math.Cos(declination * DegToRad) * Math.Cos(latitude * DegToRad);

            var ratio = denominator == 0 ? 1 : numerator / denominator;
            ratio = Math.Clamp(ratio, -1, 1);

            var offset = Math.Acos(ratio) / DegToRad / 15.0;
            return noon + (beforeNoon ? -offset : offset);
        }

        double AsrTime(double shadowFactor, double fraction)
        {
            var (declination, _) = SunPosition(julianDay + fraction);
            var angle = -Math.Atan(1.0 / (shadowFactor + Math.Tan(Math.Abs(latitude - declination) * DegToRad)))
                        / DegToRad;
            return SunAngleTime(angle, fraction, beforeNoon: false);
        }

        var fajr = SunAngleTime(method.FajrAngle, 5.0 / 24.0, beforeNoon: true);
        var sunrise = SunAngleTime(RiseSetAngle, 6.0 / 24.0, beforeNoon: true);
        var dhuhr = MidDay(12.0 / 24.0);
        var asr = AsrTime(1.0, 13.0 / 24.0);
        var sunset = SunAngleTime(RiseSetAngle, 18.0 / 24.0, beforeNoon: false);
        var maghrib = sunset + method.MaghribMinutes / 60.0;
        var isha = method.IshaMinutes > 0
            ? maghrib + method.IshaMinutes / 60.0
            : SunAngleTime(method.IshaAngle, 18.0 / 24.0, beforeNoon: false);

        var shift = timezone - longitude / 15.0;

        return new Dictionary<PrayerKind, DateTime>
        {
            [PrayerKind.Fajr] = ToClock(dayStart, fajr + shift),
            [PrayerKind.Sunrise] = ToClock(dayStart, sunrise + shift),
            [PrayerKind.Dhuhr] = ToClock(dayStart, dhuhr + shift),
            [PrayerKind.Asr] = ToClock(dayStart, asr + shift),
            [PrayerKind.Maghrib] = ToClock(dayStart, maghrib + shift),
            [PrayerKind.Isha] = ToClock(dayStart, isha + shift)
        };
    }

    private static DateTime ToClock(DateTime dayStart, double hours)
    {
        if (double.IsNaN(hours) || double.IsInfinity(hours)) hours = 12;

        var totalMinutes = (int)Math.Round(hours * 60.0);
        return dayStart.AddMinutes(totalMinutes);
    }

    private static (double Declination, double Equation) SunPosition(double julianDay)
    {
        var d = julianDay - 2451545.0;
        var g = FixAngle(357.529 + 0.98560028 * d);
        var q = FixAngle(280.459 + 0.98564736 * d);
        var l = FixAngle(q + 1.915 * Math.Sin(g * DegToRad) + 0.020 * Math.Sin(2 * g * DegToRad));
        var e = 23.439 - 0.00000036 * d;

        var rightAscension = FixHour(
            Math.Atan2(Math.Cos(e * DegToRad) * Math.Sin(l * DegToRad), Math.Cos(l * DegToRad))
            / DegToRad / 15.0);

        var declination = Math.Asin(Math.Sin(e * DegToRad) * Math.Sin(l * DegToRad)) / DegToRad;
        var equation = q / 15.0 - rightAscension;

        return (declination, equation);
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

    private static double Fix(double value, double range)
    {
        value -= range * Math.Floor(value / range);
        return value < 0 ? value + range : value;
    }

    private static double FixAngle(double value) => Fix(value, 360.0);
    private static double FixHour(double value) => Fix(value, 24.0);
}
