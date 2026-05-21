using System.Globalization;
using System.Windows.Data;
using ClipboardHistory.Models;

namespace ClipboardHistory.Converters;

public sealed class KindToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            ClipboardKind.Text => "Text",
            ClipboardKind.Html => "HTML",
            ClipboardKind.Image => "Ảnh",
            _ => "Khác"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
