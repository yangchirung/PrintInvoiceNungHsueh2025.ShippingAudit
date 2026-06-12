using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Utils
{
    /// <summary>
    /// 檢查文字是否包含指定字詞的轉換器
    /// </summary>
    public class ContainsTextConverter : IValueConverter
    {
        private static readonly ContainsTextConverter _instance = new ContainsTextConverter();
        
        /// <summary>
        /// 單例實例
        /// </summary>
        public static ContainsTextConverter Instance => _instance;
        
        /// <summary>
        /// 私有建構函數
        /// </summary>
        private ContainsTextConverter() { }
        
        /// <summary>
        /// 轉換方法
        /// </summary>
        /// <param name="value">要檢查的文字</param>
        /// <param name="targetType">目標類型</param>
        /// <param name="parameter">要搜尋的字詞</param>
        /// <param name="culture">文化資訊</param>
        /// <returns>如果文字包含指定字詞則返回 true，否則返回 false</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;
                
            string text = value.ToString() ?? string.Empty;
            string searchText = parameter.ToString() ?? string.Empty;
            
            // 使用不區分大小寫的比較
            return text.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        
        /// <summary>
        /// 反向轉換（不支援）
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("ContainsTextConverter 不支援反向轉換");
        }
    }
}
