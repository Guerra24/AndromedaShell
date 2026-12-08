using System.Windows.Input;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;

namespace AndromedaShell.Extensions;

public class ListViewExt : DependencyObject
{
    public static readonly DependencyProperty ItemClickCommandProperty = DependencyProperty.RegisterAttached("ItemClickCommand", typeof(ICommand), typeof(ListViewExt), new PropertyMetadata(null));

    public static void SetItemClickCommand(ListView listView, ICommand command)
    {
        listView.SetValue(ItemClickCommandProperty, command);
        listView.ItemClick += (sender, e) =>
        {
            if (command.CanExecute(e.ClickedItem))
                command.Execute(e.ClickedItem);
        };
    }

    public static ICommand GetItemClickCommand(ListView listView) => (ICommand)listView.GetValue(ItemClickCommandProperty);
}

[MarkupExtensionReturnType(ReturnType = typeof(bool))]
public partial class TrueExtension : MarkupExtension
{
    protected override object ProvideValue()
    {
        return true;
    }
}

[MarkupExtensionReturnType(ReturnType = typeof(bool))]
public partial class FalseExtension : MarkupExtension
{
    protected override object ProvideValue()
    {
        return false;
    }
}