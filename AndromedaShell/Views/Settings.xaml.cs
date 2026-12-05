using MobileShell.Extensions;
using Windows.UI.Xaml.Controls;
using XamlHostingKit;

namespace AndromedaShell.Views;

public sealed partial class Settings : Page
{
    public Settings()
    {
        this.InitializeComponent();

        XamlWindow.Current.SafeShutdown();
    }
}
