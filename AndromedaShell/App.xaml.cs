using AndromedaShell.Models;
using AndromedaShell.Services;
using AndromedaShell.Views;
using Windows.ApplicationModel.Activation;
using Windows.Devices.Display;
using Windows.Devices.Display.Core;
using Windows.Management.Deployment;
using Windows.Storage;
using Windows.System;
using Windows.UI.Xaml;
using WindowsUdk.UI.Shell;
using XamlHostingKit;

namespace AndromedaShell;

public partial class App : Application
{

    private readonly Dictionary<ulong, List<XamlWindow>> shellWindows = [];

    private DisplayMonitorInfoCollection monitorCollection = null!;
    private DisplayManager displayManager = null!;

    public App()
    {
        Service.BuildServices();
        this.InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));

        var tempFolder = ApplicationData.Current.TemporaryFolder;
        var destPath = Path.Combine(tempFolder.Path, "Sysbatt.ttf");

        var pm = new PackageManager();

        var package = pm.FindPackagesForUser(string.Empty, "MicrosoftWindows.Client.Core_cw5n1h2txyewy").First();

        File.Copy(Path.Combine(package.InstalledPath, "SystemTray", "Assets", "Sysbatt.ttf"), destPath, true);

        displayManager = DisplayManager.Create(DisplayManagerOptions.None);

        monitorCollection = await DisplayMonitorInfoCollection.GetCurrentAsync();

        foreach (var monitor in monitorCollection.ConnectedMonitors)
            CreateShell(monitor);

        monitorCollection.DisplayMonitorInfoAdded += DisplayMonitorInfoAdded;
        monitorCollection.DisplayMonitorInfoRemoved += DisplayMonitorInfoRemoved;

        //Service.Positioner.Start();

        var window = XamlWindow.Current;

        window.TitleBar.ExtendViewIntoTitleBar = true;

        window.Content = new Settings();

        window.Show();

        //window.Close();
    }

    private void DisplayMonitorInfoAdded(DisplayMonitorInfoCollection sender, DisplayMonitorInfoAddedEventArgs args)
    {
        CreateShell(args.DisplayMonitorInfo);
    }

    private void DisplayMonitorInfoRemoved(DisplayMonitorInfoCollection sender, DisplayMonitorInfoRemovedEventArgs args)
    {
        DestroyShell(args.DisplayMonitorInfo);
    }

    private async void CreateShell(DisplayMonitorInfo monitor)
    {
        var state = displayManager.TryReadCurrentStateForAllTargets();
        var targets = displayManager.GetCurrentTargets();
        var monitors = 0;

        foreach (var target in targets)
        {
            var displayMonitor = await DisplayMonitor.FromInterfaceIdAsync(monitor.PersistentDeviceId);
            if (state.State.GetPathForTarget(target) != null && state.State.GetViewForTarget(target) != null)
                monitors++;
        }

        var windows = new List<XamlWindow>
        {
            XamlApplication.CreateNewWindow(new WindowCreationOptions
            {
                ExtendedStyles = WindowExtendedStyles.Topmost | WindowExtendedStyles.NoRedirectionBitmap | WindowExtendedStyles.ToolWindow,
                Styles = WindowStyles.Popup,
            }, (p) =>
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                Service.Monitor.Value = monitor;

                var window = XamlWindow.Current;

                window.MinHeight = 0;
                window.MinWidth = 0;
                window.Content = new TaskView(monitor);
            }),
            XamlApplication.CreateNewWindow(new WindowCreationOptions
            {
                ExtendedStyles = WindowExtendedStyles.Topmost | WindowExtendedStyles.NoActivate | WindowExtendedStyles.NoRedirectionBitmap | WindowExtendedStyles.ToolWindow,
                Styles = WindowStyles.Popup,
            }, (p) =>
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                Service.Monitor.Value = monitor;

                var window = XamlWindow.Current;

                window.MinHeight = 0;
                window.MinWidth = 0;
                window.Content = new NavBar(monitor);

                window.Show();
            }),
            XamlApplication.CreateNewWindow(new WindowCreationOptions
            {
                ExtendedStyles = WindowExtendedStyles.Topmost | WindowExtendedStyles.NoActivate | WindowExtendedStyles.NoRedirectionBitmap | WindowExtendedStyles.ToolWindow,
                Styles = WindowStyles.Popup,
            }, (p) =>
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                Service.Monitor.Value = monitor;

                var window = XamlWindow.Current;

                window.MinHeight = 0;
                window.MinWidth = 0;
                //window.Content = new StatusBar(monitor, StatusBarType.Full);
                window.Content = new StatusBar(monitor, monitors == 1 ? StatusBarType.Full : (monitor.IsPrimary ? StatusBarType.Left : StatusBarType.Right));

                window.Show();
            })
        };

        shellWindows.Add(monitor.MonitorId, windows);
    }

    private void DestroyShell(DisplayMonitorInfo monitor)
    {
        if (shellWindows.Remove(monitor.MonitorId, out var windows))
        {
            foreach (var window in windows)
                window.Close();

            windows.Clear();
        }
    }

}
