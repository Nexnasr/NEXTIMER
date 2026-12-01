using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>
/// Central palette engine. Every colour used by the UI lives in <see cref="Application.Resources"/>
/// under a fixed key and is referenced from XAML with <c>DynamicResource</c>, so swapping the whole
/// palette (style, accent, brightness) repaints every open window instantly - no restart.
/// </summary>
public static class ThemeManager
{
    public const string DefaultAccent = "#E5C158";

    /// <summary>Ready-made accent colours offered in the settings.</summary>
    public static readonly (string Name, string Hex)[] Presets =
    {
        ("ذهبي", "#E5C158"),
        ("عنبري", "#F5A524"),
        ("برتقالي", "#FB7185"),
        ("ياقوتي", "#F87171"),
        ("وردي", "#F472B6"),
        ("فوشيا", "#E879F9"),
        ("بنفسجي", "#A78BFA"),
        ("نيلي", "#818CF8"),
        ("سماوي", "#38BDF8"),
        ("فيروزي", "#2DD4BF"),
        ("زمردي", "#34D399"),
        ("ليموني", "#A3E635"),
        ("فضي", "#CBD5E1")
    };

    /// <summary>Interface styles offered in the settings.</summary>
    public static readonly (AppTheme Theme, string Name)[] Styles =
    {
        (AppTheme.Dark, "داكن"),
        (AppTheme.Light, "فاتح"),
        (AppTheme.Midnight, "منتصف الليل"),
        (AppTheme.Sepia, "رملي")
    };

    public static AppTheme Theme { get; private set; } = AppTheme.Dark;
    public static bool IsLight => For(Theme).Light;
    public static Color Accent { get; private set; } = Color.FromRgb(0xE5, 0xC1, 0x58);
    public static int Brightness { get; private set; } = 100;

    /// <summary>Raised after the palette has been replaced.</summary>
    public static event EventHandler? Changed;

    public static void Apply(AppTheme theme, string? accentHex, int brightness)
    {
        Theme = theme;
        Brightness = Math.Clamp(brightness, 50, 100);

        if (TryParseColor(accentHex, out var parsed)) Accent = parsed;
        else if (TryParseColor(DefaultAccent, out var fallback)) Accent = fallback;

        var resources = Application.Current?.Resources;
        if (resources is null) return;

        var style = For(Theme);
        var light = style.Light;
        var accent = Accent;

        var accentText = light ? Darken(accent, 0.46) : Lighten(accent, 0.08);
        var accentFill = light ? Darken(accent, 0.10) : accent;

        var factor = 0.60 + 0.38 * (Brightness - 50) / 50.0;
        var panelAlpha = (byte)Math.Round(255 * style.Solidity * factor);

        var primary = style.Primary;
        var secondary = style.Secondary;
        var muted = style.Muted;
        var inverse = light ? Color.FromRgb(0x13, 0x13, 0x15) : Color.FromRgb(0x13, 0x13, 0x15);

        resources["PanelBrush"] = Brush(Color.FromArgb(panelAlpha, style.Panel.R, style.Panel.G, style.Panel.B));
        resources["PanelBorderBrush"] = Brush(light
            ? Color.FromArgb(0x24, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF));
        resources["SurfaceBrush"] = Brush(light
            ? Color.FromArgb(0x0C, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x0E, 0xFF, 0xFF, 0xFF));
        resources["SurfaceAltBrush"] = Brush(light
            ? Color.FromArgb(0x16, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF));
        resources["StrokeBrush"] = Brush(light
            ? Color.FromArgb(0x22, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));
        resources["DividerBrush"] = Brush(light
            ? Color.FromArgb(0x16, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF));
        resources["HoverBrush"] = Brush(light
            ? Color.FromArgb(0x12, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
        resources["PressedBrush"] = Brush(light
            ? Color.FromArgb(0x22, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));

        resources["TextPrimaryBrush"] = Brush(primary);
        resources["TextSecondaryBrush"] = Brush(secondary);
        resources["TextMutedBrush"] = Brush(muted);
        resources["TextInverseBrush"] = Brush(inverse);
        resources["IconBrush"] = Brush(secondary);

        resources["AccentSolidBrush"] = Brush(accentFill);
        resources["AccentTextBrush"] = Brush(accentText);
        resources["AccentTintBrush"] = Brush(WithAlpha(accent, light ? 0.18 : 0.14));
        resources["AccentBorderBrush"] = Brush(WithAlpha(accent, light ? 0.55 : 0.50));
        resources["AccentGlowColor"] = accent;

        resources["AyahBrush"] = Gradient(
            light ? Lighten(accentText, 0.10) : Lighten(accent, 0.55),
            accentText,
            horizontal: true);
        resources["AyahGlowEffect"] = Glow(accent, light ? 0.28 : 0.45, 14);
        resources["AlertGlowEffect"] = Glow(accent, light ? 0.30 : 0.60, 30);

        resources["WidgetBrush"] = Gradient(
            WithAlpha(accent, light ? 0.30 : 0.36),
            WithAlpha(accent, light ? 0.14 : 0.12),
            horizontal: false);
        resources["WidgetBorderBrush"] = Brush(WithAlpha(accent, light ? 0.55 : 0.48));
        resources["WidgetTextBrush"] = Brush(light ? Darken(accent, 0.80) : Lighten(accent, 0.82));
        resources["WidgetSubTextBrush"] = Brush(light ? Darken(accent, 0.58) : Lighten(accent, 0.38));
        resources["WidgetAccentBrush"] = Brush(light ? Darken(accent, 0.72) : accent);

        resources["AlertBackdropBrush"] = Brush(Color.FromArgb(light ? (byte)0xF2 : (byte)0xEE,
            style.Backdrop.R, style.Backdrop.G, style.Backdrop.B));
        resources["AlertCardBrush"] = Brush(Color.FromArgb(light ? (byte)0xFF : (byte)0xFA,
            style.Card.R, style.Card.G, style.Card.B));
        resources["AlertBorderBrush"] = Brush(WithAlpha(accent, light ? 0.55 : 0.50));
        resources["AlertBandBrush"] = Gradient(Lighten(accent, 0.30), accent, horizontal: true);

        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Base colours of one interface style: panel, text ramp and alert surfaces.</summary>
    private readonly record struct StylePalette(
        Color Panel,
        Color Primary,
        Color Secondary,
        Color Muted,
        bool Light,
        double Solidity,
        Color Backdrop,
        Color Card);

    private static StylePalette For(AppTheme theme) => theme switch
    {
        AppTheme.Light => new StylePalette(
            Color.FromRgb(0xF7, 0xF8, 0xFA),
            Color.FromRgb(0x13, 0x15, 0x19),
            Color.FromRgb(0x3E, 0x44, 0x4C),
            Color.FromRgb(0x71, 0x79, 0x85),
            Light: true,
            Solidity: 0.99,
            Color.FromRgb(0xF2, 0xF4, 0xF7),
            Colors.White),

        AppTheme.Midnight => new StylePalette(
            Color.FromRgb(0x0A, 0x10, 0x20),
            Color.FromRgb(0xE8, 0xEE, 0xFF),
            Color.FromRgb(0xAE, 0xBC, 0xDA),
            Color.FromRgb(0x76, 0x86, 0xA6),
            Light: false,
            Solidity: 0.97,
            Color.FromRgb(0x05, 0x08, 0x0F),
            Color.FromRgb(0x12, 0x19, 0x2B)),

        AppTheme.Sepia => new StylePalette(
            Color.FromRgb(0xF6, 0xEF, 0xE4),
            Color.FromRgb(0x2A, 0x21, 0x18),
            Color.FromRgb(0x5A, 0x4B, 0x38),
            Color.FromRgb(0x8A, 0x7A, 0x64),
            Light: true,
            Solidity: 0.99,
            Color.FromRgb(0xF7, 0xF1, 0xE7),
            Color.FromRgb(0xFF, 0xFB, 0xF3)),

        _ => new StylePalette(
            Color.FromRgb(0x12, 0x12, 0x14),
            Color.FromRgb(0xF5, 0xF5, 0xF7),
            Color.FromRgb(0xC4, 0xC4, 0xCB),
            Color.FromRgb(0x8E, 0x8E, 0x97),
            Light: false,
            Solidity: 0.97,
            Color.FromRgb(0x06, 0x06, 0x08),
            Color.FromRgb(0x18, 0x18, 0x1D))
    };

    public static bool TryParseColor(string? value, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var text = value.Trim();
        if (!text.StartsWith('#')) text = "#" + text;

        try
        {
            if (ColorConverter.ConvertFromString(text) is Color parsed)
            {
                if (parsed.A == 0) parsed.A = 255;
                color = parsed;
                return true;
            }
        }
        catch
        {
            // Not a colour string.
        }

        return false;
    }

    public static Color Darken(Color color, double amount) => Mix(color, Colors.Black, amount);

    public static Color Lighten(Color color, double amount) => Mix(color, Colors.White, amount);

    public static Color Mix(Color from, Color to, double amount)
    {
        var t = Math.Clamp(amount, 0.0, 1.0);
        return Color.FromArgb(
            (byte)Math.Round(from.A + (to.A - from.A) * t),
            (byte)Math.Round(from.R + (to.R - from.R) * t),
            (byte)Math.Round(from.G + (to.G - from.G) * t),
            (byte)Math.Round(from.B + (to.B - from.B) * t));
    }

    public static Color WithAlpha(Color color, double alpha)
    {
        var a = (byte)Math.Round(Math.Clamp(alpha, 0.0, 1.0) * 255);
        return Color.FromArgb(a, color.R, color.G, color.B);
    }

    private static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush Gradient(Color from, Color to, bool horizontal)
    {
        var brush = new LinearGradientBrush(from, to,
            horizontal ? new Point(0, 0) : new Point(0, 0),
            horizontal ? new Point(1, 0) : new Point(0, 1));
        brush.Freeze();
        return brush;
    }

    private static DropShadowEffect Glow(Color color, double opacity, double blur)
    {
        var effect = new DropShadowEffect
        {
            Color = color,
            BlurRadius = blur,
            ShadowDepth = 0,
            Opacity = opacity,
            RenderingBias = RenderingBias.Performance
        };

        effect.Freeze();
        return effect;
    }
}
