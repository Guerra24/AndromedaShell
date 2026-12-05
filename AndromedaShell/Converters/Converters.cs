using AndromedaShell.Models;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Media;
using WindowsUdk.UI.Shell.PowerUX;
using WinRT;

namespace AndromedaShell.Converters;

public partial class BatteryIconFillColorConverter : IValueConverter
{
    [DynamicWindowsRuntimeCast(typeof(BatteryIconFillColor))]
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return (BatteryIconFillColor)value switch
        {
            BatteryIconFillColor.Default => Application.Current.Resources["TextFillColorPrimaryBrush"],
            BatteryIconFillColor.Adequate => new SolidColorBrush(Color.FromArgb(255, 52, 199, 89)),
            BatteryIconFillColor.Warning => new SolidColorBrush(Color.FromArgb(255, 255, 159, 10)),
            BatteryIconFillColor.Critical => new SolidColorBrush(Color.FromArgb(255, 255, 59, 48)),
            _ => new SolidColorBrush(Color.FromArgb(255, 142, 142, 142)),
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

public partial class BatteryIconTextConverter : IValueConverter
{

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var input = (string?)value;
        if (string.IsNullOrEmpty(input))
            return "";

        return input switch
        {
            "\uE384" => "\uE317",

            "\uE3CC" => "\uF8D0",
            "\uE3CD" => "\uF8D1",
            "\uE3CE" => "\uF8D2",
            "\uE3CF" => "\uF8D3",
            "\uE3D0" => "\uF8D4",
            "\uE3D1" => "\uF8D5",
            "\uE3D2" => "\uF8D6",
            "\uE3D3" => "\uF8D7",
            "\uE3D4" => "\uF8D8",
            "\uE3D5" => "\uF8D9",
            "\uE3D6" => "\uF8DA",

            "\uE686" => "\uF8DB",
            "\uE687" => "\uF8DC",
            "\uE688" => "\uF8DD",
            "\uE689" => "\uF8DE",
            "\uE68A" => "\uF8DF",
            "\uE68B" => "\uF8E0",
            "\uE68C" => "\uF8E1",
            "\uE68D" => "\uF8E2",
            "\uE68E" => "\uF8E3",
            "\uE68F" => "\uF8E4",

            /*"\uE686" => "\uF8E4",
            "\uE687" => "\uF8E5",
            "\uE688" => "\uF8E5",
            "\uE689" => "\uF8E6",
            "\uE68A" => "\uF8E7",
            "\uE68B" => "\uF8E8",
            "\uE68C" => "\uF8E9",
            "\uE68D" => "\uF8EA",
            "\uE68E" => "\uF8EB",
            "\uE68F" => "\uF8EC",*/
            _ => $"{char.ConvertToUtf32(input, 0):X4}"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

public partial class StatusBarTypeConverter : IValueConverter
{

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return ((StatusBarType)value).HasFlag(Enum.Parse<StatusBarType>((string)parameter));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
