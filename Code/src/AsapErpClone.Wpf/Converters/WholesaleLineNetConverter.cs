using System.Globalization;
using System.Windows.Data;
using AsapErpClone.Wpf.Models;
using AsapErpClone.Wpf.Services;

namespace AsapErpClone.Wpf.Converters;

public sealed class WholesaleLineNetConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not DocumentLine line)
        {
            return 0m;
        }

        return WholesaleLinePricingService.GetLineNetAmount(line);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
