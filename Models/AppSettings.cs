using System.Windows;

namespace NEXTimer.Models;

/// <summary>Alert behaviour selected by the user (tray menu + settings).</summary>
public enum AlertMode
{
    /// <summary>Silent, topmost full-screen visual banner that bypasses Focus Assist.</summary>
    Visual = 0,

    /// <summary>No popup at all; only the live tray/taskbar countdown.</summary>
    Off = 1
}

/// <summary>Interface style (base palette). Values are persisted, so keep them stable.</summary>
public enum AppTheme
{
    /// <summary>Deep charcoal, bright text.</summary>
    Dark = 0,

    /// <summary>High-contrast bright surfaces, dark text.</summary>
    Light = 1,

    /// <summary>Dark blue-black with cool text tones.</summary>
    Midnight = 2,

    /// <summary>Warm off-white paper with dark brown text.</summary>
    Sepia = 3
}

/// <summary>Screen edge the flyout and tray menu open against.</summary>
public enum FlyoutAnchor
{
    /// <summary>Left edge — matches the mirrored (RTL) Arabic taskbar where the clock sits on the left.</summary>
    Left = 0,

    /// <summary>Right edge — classic LTR taskbar layout.</summary>
    Right = 1,

    /// <summary>Follow the taskbar: its own edge, or the notification area for a top/bottom taskbar.</summary>
    Auto = 2
}

/// <summary>How a prayer alert is presented (silent in both cases).</summary>
public enum AlertStyle
{
    /// <summary>High-contrast card in the middle of the primary monitor.</summary>
    Center = 0,

    /// <summary>Full-screen topmost banner.</summary>
    FullScreen = 1
}

/// <summary>Taskbar end the countdown pill is docked against.</summary>
public enum WidgetAnchor
{
    /// <summary>Left end of the taskbar, next to the clock of a mirrored RTL taskbar.</summary>
    Left = 0,

    /// <summary>Right end of the taskbar, next to the clock of a classic LTR taskbar.</summary>
    Right = 1
}

/// <summary>The six daily entries shown in the flyout (sunrise is informational, not a prayer).</summary>
public enum PrayerKind
{
    Fajr = 0,
    Sunrise = 1,
    Dhuhr = 2,
    Asr = 3,
    Maghrib = 4,
    Isha = 5
}

/// <summary>User settings, persisted as JSON in %LOCALAPPDATA%\NEXTimer\settings.json.</summary>
public sealed class AppSettings
{
    public string City { get; set; } = "Amman";
    public string Country { get; set; } = "Jordan";
    public double Latitude { get; set; } = 31.9461;
    public double Longitude { get; set; } = 35.9238;

    /// <summary>Aladhan calculation method id. 23 = Jordan, Ministry of Awqaf.</summary>
    public int MethodId { get; set; } = 23;

    /// <summary>Visual banner or tray-only. The app never plays audio.</summary>
    public AlertMode Mode { get; set; } = AlertMode.Visual;

    /// <summary>Dark (deep charcoal) or light (high-contrast bright) palette.</summary>
    public AppTheme Theme { get; set; } = AppTheme.Dark;

    /// <summary>Accent colour as #RRGGBB, used for the active prayer and highlights.</summary>
    public string AccentColor { get; set; } = "#E5C158";

    /// <summary>Panel brightness/opacity, 50-100 (%).</summary>
    public int PanelOpacity { get; set; } = 100;

    public bool StartWithWindows { get; set; }
    public bool ShowTaskbarCountdown { get; set; } = true;

    /// <summary>Which screen edge the flyout (and the tray menu) opens against.</summary>
    public FlyoutAnchor FlyoutAnchor { get; set; } = FlyoutAnchor.Left;

    /// <summary>Which taskbar end hosts the countdown pill.</summary>
    public WidgetAnchor WidgetAnchor { get; set; } = WidgetAnchor.Left;

    /// <summary>Extra horizontal nudge for the pill, in pixels (positive = right).</summary>
    public int WidgetOffset { get; set; }

    /// <summary>Centre card or full-screen banner when a prayer arrives.</summary>
    public AlertStyle AlertStyle { get; set; } = AlertStyle.Center;

    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}

/// <summary>One day of prayer times, resolved to local wall-clock <see cref="DateTime"/> values.</summary>
public sealed class PrayerDay
{
    public DateOnly Date { get; init; }
    public string WeekdayArabic { get; init; } = string.Empty;
    public string HijriText { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;

    public Dictionary<PrayerKind, DateTime> Times { get; init; } = new();

    /// <summary>True when the times came from the offline calculator instead of the API/cache.</summary>
    public bool IsLocallyCalculated { get; init; }
}

public sealed record GeoLocation(string City, string Country, double Latitude, double Longitude);
