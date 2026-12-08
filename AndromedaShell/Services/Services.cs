using AndromedaShell.ViewModels;
using AndromedaShell.ViewModels.Items;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using WindowsUdk.UI.Shell;
using XamlHostingKit;

namespace AndromedaShell.Services;

public class Service
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static ThreadLocal<DisplayMonitorInfo> Monitor { get; } = new();
    public static ConcurrentDictionary<ulong, StatusBarViewModel> StatusBar { get; } = new();
    public static ConcurrentDictionary<ulong, TaskViewViewModel> TaskView { get; } = new();

    public static void BuildServices(Action<ServiceCollection>? services = null)
    {
        var collection = new ServiceCollection();

        collection.AddSingleton<SettingsStorageService>();
        collection.AddSingleton<SettingsService>();
        //collection.AddSingleton<Internal.Positioner>();

        collection.AddTransient((s) => XamlWindow.Current.Dispatcher);
        collection.AddTransient((s) => XamlWindow.Current.DispatcherQueue);

        collection.AddTransient<StatusBarViewModel>();
        collection.AddTransient<TaskViewViewModel>();
        collection.AddTransient<TaskViewAppViewModel>();

        services?.Invoke(collection);
        Services = collection.BuildServiceProvider();
    }

    public static StatusBarViewModel StatusBarViewModel => Services.GetRequiredService<StatusBarViewModel>();
    public static TaskViewViewModel TaskViewViewModel => Services.GetRequiredService<TaskViewViewModel>();
    //public static Internal.Positioner Positioner => Services.GetRequiredService<Internal.Positioner>();

}
