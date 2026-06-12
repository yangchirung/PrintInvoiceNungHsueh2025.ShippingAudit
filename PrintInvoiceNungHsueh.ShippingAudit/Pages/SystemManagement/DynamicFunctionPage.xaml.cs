using System.Windows;
using System.Windows.Controls;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// DynamicFunctionPage.xaml 的互動邏輯
    /// 展示如何在建構函式中傳入功能名稱
    /// </summary>
    public partial class DynamicFunctionPage : Page
    {
        private string _functionName;

        /// <summary>
        /// 預設建構函式
        /// </summary>
        public DynamicFunctionPage()
        {
            InitializeComponent();
            _functionName = "預設功能";
            InitializePage();
        }

        /// <summary>
        /// 帶參數的建構函式，可以傳入自定義功能名稱
        /// </summary>
        /// <param name="functionName">功能名稱</param>
        public DynamicFunctionPage(string functionName)
        {
            InitializeComponent();
            _functionName = functionName ?? "預設功能";
            InitializePage();
        }

        /// <summary>
        /// 初始化頁面
        /// </summary>
        private void InitializePage()
        {
            // 設定功能名稱到PageHeaderControl
            pageHeader.FunctionName = _functionName;
            
            // 更新顯示的當前功能名稱
            UpdateCurrentFunctionNameDisplay();
        }

        /// <summary>
        /// 更新當前功能名稱顯示
        /// </summary>
        private void UpdateCurrentFunctionNameDisplay()
        {
            txtCurrentFunctionName.Text = pageHeader.FunctionName;
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 重新載入頁面按鈕點擊事件
        /// </summary>
        private void ReloadPage_Click(object sender, RoutedEventArgs e)
        {
            // 重新設定功能名稱
            pageHeader.FunctionName = _functionName;
            UpdateCurrentFunctionNameDisplay();
            
            MessageBox.Show($"頁面已重新載入，功能名稱：{_functionName}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// 變更功能名稱按鈕點擊事件
        /// </summary>
        private void ChangeFunctionName_Click(object sender, RoutedEventArgs e)
        {
            // 動態變更功能名稱
            string newFunctionName = $"動態功能 {System.DateTime.Now:HH:mm:ss}";
            pageHeader.FunctionName = newFunctionName;
            _functionName = newFunctionName;
            
            UpdateCurrentFunctionNameDisplay();
            
            MessageBox.Show($"功能名稱已變更為：{newFunctionName}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
} 