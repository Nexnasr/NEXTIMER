# NEX Timers — أوقات الصلاة

An ultra-light Windows system-tray prayer-times utility (C# / .NET 8 / WPF): a borderless flyout
above the tray with the next prayer highlighted in the accent colour, the Quranic verse footer, and
a live countdown pill docked next to the taskbar clock.

## Features

- **Branding.** The app icon is `Assets/nex-timers.ico` (16–256 px, transparent) — the NEX
  mosque-arch logo, trimmed to its artwork, centred on a square canvas and resampled per size —
  compiled into the exe (`ApplicationIcon`) and painted in Explorer, the taskbar and Alt-Tab. The
  same artwork is packed as `nex-timers-tray.ico` and loaded at the tray's icon size, so the
  `NotifyIcon` shows the identical mark.
- **Tray first.** One `NotifyIcon` with that brand glyph and a live tooltip
  (`العصر ٣:١٣ م • بعد ٠٢:٠٨`). Left click toggles the flyout, right
  click opens the themed menu with the two primary actions **تشغيل مع ويندوز** (toggles the
  `HKCU\...\Run` entry) and **الخروج** (fully terminates the app). The menu window is built once at
  startup and only shown/hidden afterwards, so the first right-click opens instantly.
- **Flyout** (`MainWindow`): opens against the **left** screen edge by default, matching the mirrored
  Arabic (RTL) taskbar, and can be switched to the right edge — or to **تلقائي**, which reads the
  real taskbar edge (`SHAppBarMessage(ABM_GETTASKBARPOS)`) and follows the notification-area side for
  a horizontal taskbar. Title **أوقات الصلاة**,
  header actions (theme / refresh / settings),
  Arabic weekday + Hijri date, `Amman - Jordan`, all six entries in a single readable column, the
  next prayer highlighted with a tinted row and a `←` arrow, and the ornamental verse
  `إِنَّ الصَّلَاةَ كَانَتْ عَلَى الْمُؤْمِنِينَ كِتَابًا مَّوْقُوتًا`.
  Auto-hides when it loses focus or on `Esc`.
- **Taskbar countdown**: a click-through, never-focused glass pill (`TaskbarWidget`) docked at the
  **left** end of the taskbar (beside the clock of a mirrored RTL taskbar) with a setting for the
  right end. Its content is one horizontal line, read right-to-left: prayer name, prayer time, then
  `بعد HH:mm` as `الفجر ٥:٣٥ ص · بعد ٠٢:١٥`, at 11–14.5 px with ClearType and pixel-snapped layout.
  The pill hugs its text (auto width) so long names never clip. It keeps a 170 px reserve for the
  clock/notification area and is clamped inside the work area, so system icons stay visible. An
  **إزاحة أفقية** slider (−200…+200 px) nudges it left or right on any taskbar language/orientation,
  previewed live while dragging and reverted on cancel.
  (Windows 11 removed DeskBands, so this uses a topmost no-activate overlay instead of a shell band.)
- **Silent alerts only.** The app never plays audio. The mode (tray menu, settings or the flyout)
  switches alerts on or off, and the style picks the window:
  1. **بطاقة في المنتصف** (default) — `CenterAlertWindow`, a high-contrast card centred on the
     primary monitor with the prayer name, its time, the date and a live *time since the prayer
     started* counter, plus a clear **إغلاق التنبيه** button (Esc/Enter also dismiss).
  2. **ملء الشاشة** — the edge-to-edge `AlertWindow` banner with the same information, enlarged.
  3. **إيقاف** — no popup; only the tray countdown keeps ticking.
  Both windows are real topmost windows, so Focus Assist / Do Not Disturb cannot suppress them, and
  each unsubscribes from the shared tick on close (only one alert window exists at a time).
  **اختبار التنبيه** in the settings shows that alert immediately with the style currently selected
  in the dialog, so the effect can be confirmed without waiting for a prayer.
- **Themes and palette** (`ThemeManager`): every colour key lives in `Application.Resources` and is
  consumed with `DynamicResource`, so dark ↔ light, accent and brightness changes repaint all open
  windows instantly — no restart.
  - Four interface styles: **داكن** (deep charcoal, soft accent glow), **فاتح** (high-contrast
    off-whites with dark slate text for direct sunlight), **منتصف الليل** (blue-black with cool
    text) and **رملي** (warm paper with dark brown text). The title-bar theme button and the tray
    menu cycle through them in order.
  - Thirteen accent presets (gold, amber, coral, ruby, rose, fuchsia, violet, indigo, sky, teal,
    emerald, lime, slate) plus any custom `#RRGGBB`, applied to the active row, chips, buttons,
    verse gradient, taskbar pill and alert accents.
  - Brightness slider (50–100 %) controls how transparent the panels are.
  - **عن التطبيق** card at the bottom of the settings: the running version (from the assembly,
    currently **1.0.0**), the developer **NEXNASR** and a clickable
    [github.com/Nexnasr/NEXTIMER](https://github.com/Nexnasr/NEXTIMER) link that opens in the
    default browser.
- **Vector UI.** All icons are `PathGeometry` resources stroked as crisp vectors, `UseLayoutRounding`
  + `TextFormattingMode=Display` + ClearType keep text sharp on any DPI or multi-monitor setup.
- **Accuracy + offline**: Aladhan `calendarByCity` (method **23** = Jordan Ministry of Awqaf:
  Fajr 18°, Maghrib +5 min, Isha 18°) cached per month as JSON. Without network the cache is used;
  without a cache a local solar calculator (same angles) plus a tabular Hijri conversion keeps the
  app working and marks the panel "أوقات تقديرية".
- **Startup**: `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` toggle (no admin rights).
- **Light by design**: one `DispatcherTimer` drives everything and re-aims itself at the next
  wall-clock second, so the countdown and the prayer trigger stay sub-second accurate;
  no polling loops (network runs only on start, on explicit refresh, and at date rollover).

## Build and run

Requires the .NET 8 SDK on Windows.

```bash
dotnet run
```

## Single-file release build (one .exe)

`NEXTimer.csproj` already carries the Release defaults (`win-x64`, `PublishSingleFile`,
`IncludeNativeLibrariesForSelfExtract`, `DebugType=none`), so a publish folder contains exactly one
file — `NEXTimer.exe` — with both brand icons compiled into it and no loose assets:

```bash
dotnet publish -c Release
```

`bin\Release\net8.0-windows\win-x64\publish\NEXTimer.exe` (~1.05 MB) needs the
[.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) on the target PC.

To ship one `.exe` that runs with **no runtime installed**:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

Still a single file (~63 MB), because WPF cannot be trimmed. Either way there is no installer, no
`dll` beside the exe, and no PDB.

## Repository layout

Only source and brand art are committed — `bin/`, `obj/`, publish output, local settings/logs and
the agent folders are ignored by `.gitignore`:

```
App.xaml, App.xaml.cs        application entry + every colour key and control style
GlobalUsings.cs              shared using directives
app.manifest                 PerMonitorV2 DPI awareness / single instance
NEXTimer.csproj              targets, version, ApplicationIcon, tray resource
Assets/                      nex-timers.ico (exe), nex-timers-tray.ico (NotifyIcon)
Helpers/                     Arabic numerals/dates, diagnostics log
Models/                      settings + enums, calculation methods
Services/                    scheduling, Aladhan/offline calculator, theme, tray, startup
ViewModels/                  flyout rows
Views/                       flyout, settings, tray menu, taskbar pill, the two alerts
```

## Data

| Path | Contents |
| --- | --- |
| `%LOCALAPPDATA%\NEXTimer\settings.json` | city, country, coordinates, method, mode, alert style, theme, accent, brightness, startup, widget, flyout edge, widget end, widget offset |
| `%LOCALAPPDATA%\NEXTimer\cache\<city>-<country>-<method>-YYYY-MM.json` | monthly schedule |
| `%LOCALAPPDATA%\NEXTimer\logs\app.log` | rolling diagnostics (rotates at 256 KB) |

Coordinates are only used by the offline calculator, so they stay in sync with the chosen city
(`تحديد الموقع تلقائيًا` fills them from an IP lookup).

## Notes and limitations

- Times are shown in local wall-clock time, so the PC's timezone is assumed to match the selected
  city (correct for the default Amman setup).
- The alert overlay covers the primary monitor only.
- `الشروق` is informational: it never triggers an alert.
- Only one instance runs (a named mutex); a second launch exits immediately.
- Panels are drawn by WPF (translucent layers + shadow + sheen); real Windows acrylic/mica blur is
  not enabled, because layered `AllowsTransparency` windows cannot host the DWM backdrop.
