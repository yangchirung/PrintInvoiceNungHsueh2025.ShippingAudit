using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    public class AllowanceVoidToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string allowanceVoid)
            {
                // 如果 AllowanceVoid = "是"，則隱藏按鈕（返回 Collapsed）
                // 如果 AllowanceVoid = "否"，則顯示按鈕（返回 Visible）
                return allowanceVoid == "是" ? Visibility.Collapsed : Visibility.Visible;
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