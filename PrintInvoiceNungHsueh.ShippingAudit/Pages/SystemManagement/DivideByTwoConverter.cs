using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    public class DivideByTwoConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double doubleValue)
            {
                return doubleValue / 2;
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double doubleValue)
            {
                return doubleValue * 2;
            }
            return value;
        }
    }
} 