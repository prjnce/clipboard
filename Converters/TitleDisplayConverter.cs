using System.Globalization;
using System.Windows.Data;
using ClipboardHistory.Services;

namespace ClipboardHistory.Converters;

public sealed class TitleDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value as string) ? LocalizationService.T("untitled") : value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
