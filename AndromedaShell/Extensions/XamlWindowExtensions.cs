using TerraFX.Interop.Windows;
using Windows.Foundation;
using WindowsUdk.UI.Shell;
using XamlHostingKit;
using static TerraFX.Interop.Windows.Windows;

namespace MobileShell.Extensions;

public static class XamlWindowExtensions
{
    public unsafe static uint AddAppBar(this XamlWindow window)
    {
        fixed (char* message = "AppBarMessage")
        {
            APPBARDATA abd = new()
            {
                cbSize = (uint)sizeof(APPBARDATA),
                hWnd = (HWND)window.WindowHandle.Value,
                uCallbackMessage = RegisterWindowMessageW(message)
            };

            SHAppBarMessage(ABM.ABM_NEW, &abd);

            return abd.uCallbackMessage;
        }
    }

    public unsafe static void RemoveAppBar(this XamlWindow window)
    {
        APPBARDATA abd = new()
        {
            cbSize = (uint)sizeof(APPBARDATA),
            hWnd = (HWND)window.WindowHandle.Value
        };

        SHAppBarMessage(ABM.ABM_REMOVE, &abd);
    }

    public unsafe static void PositionAppBar(this XamlWindow window, DisplayMonitorInfo monitor, float height, uint edge)
    {
        var left = (int)monitor.DisplayArea.Left;
        var top = (int)monitor.DisplayArea.Top;
        var right = (int)monitor.DisplayArea.Right;
        var bottom = (int)monitor.DisplayArea.Bottom;
        var hwnd = (HWND)window.WindowHandle.Value;

        APPBARDATA abd = new()
        {
            cbSize = (uint)sizeof(APPBARDATA),
            hWnd = hwnd,
            uEdge = edge
        };

        float scale = (float)monitor.RawPixelsPerViewPixel;

        abd.rc.left = left;
        abd.rc.right = right;

        switch (edge)
        {
            case ABE_TOP:
                abd.rc.top = top;
                abd.rc.bottom = (int)(top + height * scale);
                break;
            case ABE_BOTTOM:
                abd.rc.top = (int)(bottom - height * scale);
                abd.rc.bottom = bottom;
                break;
        }

        SHAppBarMessage(ABM.ABM_QUERYPOS, &abd);

        SHAppBarMessage(ABM.ABM_SETPOS, &abd);

        window.Resize((right - left) / scale, height);
        SetWindowPos(hwnd, HWND.NULL, abd.rc.left, abd.rc.top, 0, 0, SWP.SWP_NOSIZE | SWP.SWP_NOZORDER | SWP.SWP_NOACTIVATE);
    }

    public static Rect MonitorRect(this DisplayMonitorInfo monitor, float? scale = null)
    {
        scale ??= (float)monitor.RawPixelsPerViewPixel;

        var rc = monitor.DisplayArea;

        var left = rc.Left / scale.Value;
        var top = rc.Top / scale.Value;
        var width = (rc.Right - rc.Left) / scale.Value;
        var height = (rc.Bottom - rc.Top) / scale.Value;

        return new Rect(left, top, width, height);
    }

    public static Rect MonitorWorkRect(this DisplayMonitorInfo monitor)
    {
        var scale = monitor.RawPixelsPerViewPixel;

        var rc = monitor.WorkArea;

        var left = rc.Left / scale;
        var top = rc.Top / scale;
        var width = (rc.Right - rc.Left) / scale;
        var height = (rc.Bottom - rc.Top) / scale;

        return new Rect(left, top, width, height);
    }

    public static void SafeShutdown(this XamlWindow window, Action? action = null)
    {
        window.CoreWindow.DispatcherQueue.ShutdownStarting += (sender, args) =>
        {
            action?.Invoke();
            var deferral = args.GetDeferral();
            var finalizer = new Thread(() =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                deferral.Complete();
            });
            finalizer.Start();
        };
    }
}
