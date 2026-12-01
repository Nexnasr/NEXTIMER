using System.Globalization;
using System.Runtime.InteropServices;
using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>
/// Desktop geometry helpers: reads the real taskbar edge (including side-docked and mirrored
/// taskbars) so the flyout can align itself automatically instead of guessing from work-area maths.
/// </summary>
public static class ScreenLayout
{
    private const int AbmGetTaskbarPos = 0x00000005;

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public WindowRect rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private enum TaskbarEdge
    {
        Left = 0,
        Top = 1,
        Right = 2,
        Bottom = 3
    }

    [DllImport("shell32.dll")]
    private static extern IntPtr SHAppBarMessage(int message, ref AppBarData data);

    /// <summary>Resolves <see cref="FlyoutAnchor.Auto"/> to a concrete left/right edge.</summary>
    public static FlyoutAnchor Resolve(FlyoutAnchor anchor)
    {
        if (anchor != FlyoutAnchor.Auto) return anchor;

        return TaskbarEdgeOf() switch
        {
            TaskbarEdge.Left => FlyoutAnchor.Left,
            TaskbarEdge.Right => FlyoutAnchor.Right,

            // A top/bottom taskbar keeps its notification area on the side dictated by the Windows
            // display language, which is mirrored on Arabic/Hebrew/Farsi systems.
            _ => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft
                ? FlyoutAnchor.Left
                : FlyoutAnchor.Right
        };
    }

    private static TaskbarEdge TaskbarEdgeOf()
    {
        try
        {
            var data = new AppBarData { cbSize = Marshal.SizeOf<AppBarData>() };
            SHAppBarMessage(AbmGetTaskbarPos, ref data);

            return data.uEdge is >= 0 and <= 3 ? (TaskbarEdge)data.uEdge : TaskbarEdge.Bottom;
        }
        catch
        {
            return TaskbarEdge.Bottom;
        }
    }
}
