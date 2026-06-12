using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// 非正式發票（跨境、零元內部序號）按鈕可見性轉換器
    /// Cross_Border 為「跨境」或「零元」時隱藏按鈕（返回 Collapsed），否則顯示。
    /// </summary>
    public class CrossBorderToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string crossBorder)
            {
                return crossBorder == "跨境" || crossBorder == "零元"
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
            
            // 預設顯示按鈕
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 不需要反向轉換
            throw new NotImplementedException();
        }
    }
}
