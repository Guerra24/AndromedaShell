using AndromedaShell.Models;
using AndromedaShell.Services;
using AndromedaShell.ViewModels;
using MobileShell.Extensions;
using System.Runtime.InteropServices;
using TerraFX.Interop.Windows;
using Windows.Graphics.Display;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using WindowsUdk.UI.Shell;
using XamlHostingKit;
using static TerraFX.Interop.Windows.Windows;

namespace AndromedaShell.Views;

public sealed partial class StatusBar : UserControl
{
    public static readonly int AppBarHeight = 36;
    private static readonly uint AppBarEdge = ABE_TOP;

    private DisplayMonitorInfo monitor;
    private XamlWindow window;

    private SUBCLASSPROC windowSubclassProc = null!;
    private uint appBarMessage;

    public StatusBarViewModel Data { get; private set; }

    public StatusBar(DisplayMonitorInfo monitor, StatusBarType type)
    {
        this.InitializeComponent();
        this.monitor = monitor;
        window = XamlWindow.Current;

        unsafe
        {
            windowSubclassProc = new SUBCLASSPROC(WindowSubclassProc);
            SetWindowSubclass((HWND)window.WindowHandle.Value, (delegate* unmanaged<HWND, uint, WPARAM, LPARAM, nuint, nuint, LRESULT>)Marshal.GetFunctionPointerForDelegate(windowSubclassProc), 0, 0);
        }

        appBarMessage = window.AddAppBar();

        window.PositionAppBar(monitor, AppBarHeight, AppBarEdge);

        Service.StatusBar[monitor.MonitorId] = Data = Service.StatusBarViewModel;

        Data.Init(type);

        Data.OneHandedModeChanged += OneHandedModeChanged;

        VisualStateManager.GoToState(this, type.ToString(), true);

        window.SafeShutdown(Dispose);
    }

    private void StatusBar_Loaded(object sender, RoutedEventArgs e)
    {
        var di = DisplayInformation.GetForCurrentView();
        di.DpiChanged += (s, e) =>
        {
            var rect = monitor.MonitorRect();
            window.PositionAppBar(monitor, Data.OneHanded ? (float)rect.Height / 2f : AppBarHeight, AppBarEdge);
        };
        di.OrientationChanged += (s, e) =>
        {
            var rect = monitor.MonitorRect();
            window.PositionAppBar(monitor, Data.OneHanded ? (float)rect.Height / 2f : AppBarHeight, AppBarEdge);
        };
    }

    private void Dispose()
    {
        window.RemoveAppBar();

        Data.OneHandedModeChanged -= OneHandedModeChanged;

        Data.Dispose();
    }

    private LRESULT WindowSubclassProc(HWND hWnd, uint uMsg, WPARAM wParam, LPARAM lParam, nuint uIdSubclass, nuint dwRefData)
    {
        switch (uMsg)
        {
            case WM.WM_MOUSEACTIVATE:
                return MA.MA_NOACTIVATE;
            default:
                if (uMsg == appBarMessage)
                {
                    switch (wParam)
                    {
                        case ABN_POSCHANGED:
                            var rect = monitor.MonitorRect();
                            window.PositionAppBar(monitor, Data.OneHanded ? (float)rect.Height / 2f : AppBarHeight, AppBarEdge);
                            return TRUE;
                        case ABN_FULLSCREENAPP:
                            if (lParam == 1)
                            {
                                SetWindowPos(hWnd, HWND.HWND_BOTTOM, 0, 0, 0, 0, SWP.SWP_NOMOVE | SWP.SWP_NOSIZE);
                            }
                            else
                            {
                                SetWindowPos(hWnd, HWND.HWND_TOPMOST, 0, 0, 0, 0, SWP.SWP_NOMOVE | SWP.SWP_NOSIZE);
                            }
                            break;
                    }
                }
                break;
        }
        return DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }

    private void OneHandedGrid_Tapped(object sender, TappedRoutedEventArgs e)
    {
        Data.SetOneHanded(false);
    }

    private void OneHandedModeChanged()
    {
        var rect = monitor.MonitorRect();
        window.PositionAppBar(monitor, Data.OneHanded ? (float)rect.Height / 2f : AppBarHeight, AppBarEdge);
    }

}
