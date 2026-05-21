using System.Globalization;
using System.Windows.Data;

namespace ClipboardHistory.Converters;

public sealed class PinnedToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 249, 230))
            : System.Windows.Media.Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
