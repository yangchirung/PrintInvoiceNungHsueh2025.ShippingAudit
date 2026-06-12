using System.Windows;
using System.Windows.Controls;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// ExamplePage.xaml 的互動邏輯
    /// </summary>
    public partial class ExamplePage : Page
    {
        private int _functionNameCounter = 1;

        public ExamplePage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 變更功能名稱按鈕點擊事件
        /// </summary>
        private void ChangeFunctionName_Click(object sender, RoutedEventArgs e)
        {
            _functionNameCounter++;
            pageHeader.FunctionName = $"動態功能名稱 {_functionNameCounter}";
        }

        /// <summary>
        /// 重置功能名稱按鈕點擊事件
        /// </summary>
        private void ResetFunctionName_Click(object sender, RoutedEventArgs e)
        {
            _functionNameCounter = 1;
            pageHeader.FunctionName = "範例功能";
        }
    }
} 