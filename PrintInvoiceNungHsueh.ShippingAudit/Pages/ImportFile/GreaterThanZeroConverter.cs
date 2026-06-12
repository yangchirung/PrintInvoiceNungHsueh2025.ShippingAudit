using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// 檢查字串是否不為空或null的轉換器
    /// </summary>
    public class GreaterThanZeroConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return false;
                
            if (value is string stringValue)
            {
                return !string.IsNullOrEmpty(stringValue);
            }
            
            // 如果是數字類型，檢查是否大於0
            if (value is int intValue)
            {
                return intValue > 0;
            }
            
            if (value is double doubleValue)
            {
                return doubleValue > 0;
            }
            
            if (value is decimal decimalValue)
            {
                return decimalValue > 0;
            }
            
            // 其他類型嘗試轉換為字串檢查
            string strValue = value.ToString();
            return !string.IsNullOrEmpty(strValue);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("GreaterThanZeroConverter 不支援反向轉換");
        }
    }
}
