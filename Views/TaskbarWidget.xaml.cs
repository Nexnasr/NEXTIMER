using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using NEXTimer.Models;
using NEXTimer.Services;

namespace NEXTimer.Views;

/// <summary>
/// Small glass pill docked over the taskbar beside the clock, on the end of the taskbar chosen in
/// settings (the left end on a mirrored RTL taskbar). It never takes focus and ignores mouse input
/// (WS_EX_TRANSPARENT), so the taskbar underneath stays fully usable.
/// </summary>
public partial class TaskbarWidget : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoActivate = 0x0010;
    private static readonly IntPtr HwndTopmost = new(-1);

    /// <summary>Width kept free for the clock/notification area so the pill never covers it.</summary>
    private const double TrayReserve = 170;

    /// <summary>Used only before the first layout pass, when the auto-width pill has no size yet.</summary>
    private const double FallbackWidth = 232;

    private readonly AppCore _core;
    private IntPtr _handle;

    public TaskbarWidget(AppCore core)
    {
        _core = core;
        InitializeComponent();
        PlaceOverTaskbar(_core.Settings.WidgetOffset);
    }

    public void ShowNoActivate()
    {
        PlaceOverTaskbar(_core.Settings.WidgetOffset);

        if (!IsVisible)
        {
            Show();
            UpdateLayout();
            PlaceOverTaskbar(_core.Settings.WidgetOffset);
        }

        // The shell raises its taskbar right after startup, so claim the top spot again here.
        Raise();
    }

    /// <summary>
    /// Keeps the pill in front of Explorer's taskbar. The taskbar is a topmost window as well, and
    /// Windows re-raises it on every tray/Start interaction, which buried the pill behind it for good
    /// (the window stayed "visible" but nothing was drawn on screen). Re-asserting the topmost band
    /// costs one cheap SetWindowPos per tick and is also what restores the pill after a resolution
    /// change, an Explorer restart or a session unlock.
    /// </summary>
    public void KeepOnTop()
    {
        if (!IsVisible)
        {
            ShowNoActivate();
            return;
        }

        Raise();
    }

    private void Raise()
    {
        if (_handle == IntPtr.Zero) return;

        SetWindowPos(_handle, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    /// <summary>Re-docks the pill after the docking position changed.</summary>
    public void Reposition() => PlaceOverTaskbar(_core.Settings.WidgetOffset);

    /// <summary>Docks the pill with an explicit horizontal offset (settings preview).</summary>
    public void Reposition(int offset) => PlaceOverTaskbar(offset);

    public void UpdateContent(string prayer, string time, string countdown)
    {
        PrayerText.Text = prayer;
        TimeText.Text = time;
        CountdownText.Text = countdown;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;

        var style = GetWindowLong(_handle, GwlExStyle);
        SetWindowLong(_handle, GwlExStyle, style | WsExTransparent | WsExToolWindow | WsExNoActivate);
    }

    private void PlaceOverTaskbar(int offset)
    {
        var work = SystemParameters.WorkArea;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        var taskbarHeight = screenHeight - work.Bottom;
        if (taskbarHeight < 30) taskbarHeight = 48; // auto-hidden or side taskbar: use the standard height

        // The pill hugs its text, so its width is only known once it has been laid out.
        var width = ActualWidth > 0 ? ActualWidth : FallbackWidth;

        var left = _core.Settings.WidgetAnchor == WidgetAnchor.Right
            ? work.Right - width - TrayReserve
            : work.Left + TrayReserve;

        // Manual nudge so the pill can dodge tray icons or taskbar buttons on any layout.
        left += offset;

        // Stay inside the work area on both ends so system icons and window controls stay clear.
        var minimum = work.Left + 8;
        var maximum = Math.Max(minimum, work.Right - width - 8);
        Left = Math.Clamp(left, minimum, maximum);

        Top = Math.Max(work.Top + 8, screenHeight - taskbarHeight + (taskbarHeight - Height) / 2);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y,
        int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
