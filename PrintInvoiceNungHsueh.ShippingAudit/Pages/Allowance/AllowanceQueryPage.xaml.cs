using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.BusinessComponent.Entity;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceQueryPage.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceQueryPage : Page
    {
        private AllowanceService _allowanceService = new AllowanceService();
        private bool _isSearchAreaCollapsed = false;
        public AllowanceQueryPage()
        {
            InitializeComponent();
            InitializeComboBox();
            InitializeDefaultValues();
        }

        private void InitializeComboBox()
        {
            // 初始化折讓作廢下拉選單
            cmbAllowanceVoid.Items.Clear();
            cmbAllowanceVoid.Items.Add("");
            cmbAllowanceVoid.Items.Add("是");
            cmbAllowanceVoid.Items.Add("否");
            cmbAllowanceVoid.SelectedIndex = 0; // 預設選擇"全部"
            
            // 初始化上傳狀態下拉選單
            cmbUploadStatus.Items.Clear();
            cmbUploadStatus.Items.Add("");
            cmbUploadStatus.Items.Add("是");
            cmbUploadStatus.Items.Add("否");
            cmbUploadStatus.SelectedIndex = 0; // 預設選擇"全部"
        }

        private void InitializeDefaultValues()
        {
            // 折讓日期預設為系統日期
            dpAllowanceDate.SelectedDate = DateTime.Today;
        }

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得查詢條件
                DateTime? allowanceDate = dpAllowanceDate.SelectedDate;
                string allowanceNo = txtAllowanceNo.Text?.Trim();
                string invoiceNo = txtInvoiceNo.Text?.Trim();
                string orderNo = txtOrderNumber.Text?.Trim();
                string shippingNo = txtShippingNumber.Text?.Trim();
                string allowanceVoid = cmbAllowanceVoid.SelectedItem?.ToString();
                string uploadStatus = cmbUploadStatus.SelectedItem?.ToString();

                // 呼叫服務查詢
                var result = _allowanceService.GetAllowanceBySearchCriteria(
                    allowanceDate,
                    allowanceNo,
                    invoiceNo,
                    orderNo,
                    shippingNo,
                    allowanceVoid,
                    uploadStatus
                );

                // 綁定查詢結果
                dgAllowance.ItemsSource = result;
                txtTotalCount.Text = $"查詢總筆數 : {result.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 清除所有搜尋條件
                dpAllowanceDate.SelectedDate = DateTime.Now;
                txtAllowanceNo.Text = string.Empty;
                txtInvoiceNo.Text = string.Empty;
                txtOrderNumber.Text = string.Empty;
                txtShippingNumber.Text = string.Empty;
                cmbAllowanceVoid.SelectedIndex = 0;
                cmbUploadStatus.SelectedIndex = 0;
                
                // 清除查詢結果
                dgAllowance.ItemsSource = null;
                txtTotalCount.Text = "查詢總筆數 : 0";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除條件時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnView_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var allowanceData = button.DataContext as AllowanceData;
                
                if (allowanceData != null)
                {
                    // 開啟 AllowanceQueryViewWindow 並傳入 allowanceNo
                    var viewWindow = new AllowanceQueryViewWindow(allowanceData.AllowanceNo);
                    viewWindow.Owner = Window.GetWindow(this);
                    viewWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"檢視詳細時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnPrint_Click(object sender, RoutedEventArgs e)
        {
            //try
            //{
            //    var button = sender as Button;
            //    var allowanceData = button.DataContext as AllowanceData;

            //    if (allowanceData != null)
            //    {
            //        // TODO: 實作重印折讓單邏輯
            //        MessageBox.Show($"重印折讓單號: {allowanceData.AllowanceNo}", "重印折讓單", MessageBoxButton.OK, MessageBoxImage.Information);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show($"重印折讓單時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            //}


            var button = sender as Button;
            if (button?.DataContext is AllowanceData allowanceData)
            {
                try
                {
                    // 確認是否要重新上傳
                    var result = MessageBox.Show(
                        $"確定要重新列印折讓單 {allowanceData.AllowanceNo} 嗎？",
                        "確認列印",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {

                        // 產生折讓開立的txt檔案
                        try
                        {
                            // 呼叫 ComposeInvoiceTxt 產生發票列印檔
                            var (success1, errorMessage1) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt(allowanceData.InvoiceNo.Trim(), PrintInvoiceType.Allowance, allowanceData.Mas_No);
                            if (success1)
                            {
                                //jacktest
                                //使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
                                //PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ExecutePrintInvoiceProcess();
                            }
                        }
                        catch (Exception ex)
                        {
                            // 記錄錯誤但不中斷流程
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"重新上傳時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

        }

        private async void btnUpload_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is AllowanceData allowanceData)
            {
                try
                {
                    // 確認是否要重新上傳
                    var result = MessageBox.Show(
                        $"確定要重新上傳折讓單 {allowanceData.AllowanceNo} 嗎？",
                        "確認上傳",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {

                        // 產生折讓開立的txt檔案
                        try
                        {
                            var fileExportService = new FileExportService();
                            var uploadFileType = UploadFileType.Pos_Allowance;
                            if (allowanceData.State == 5)
                            {
                                uploadFileType = UploadFileType.Pos_AllowanceDelete;
                            }

                            string filePath = await fileExportService.GenerateTxtFileAsync(uploadFileType, Setting.SellerBan, allowanceData.InvoiceNo, allowanceData.AllowanceNo);
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                MessageBox.Show($"發票 {allowanceData.AllowanceNo} 重新上傳成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                            }                            
                        }
                        catch (Exception ex)
                        {
                            // 記錄錯誤但不中斷流程
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"重新上傳時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var allowanceData = button.DataContext as AllowanceData;
                
                if (allowanceData != null)
                {
                    // 開啟 AllowanceVoidWindow 並傳入折讓資料
                    var voidWindow = new AllowanceVoidWindow(allowanceData);
                    voidWindow.Owner = Window.GetWindow(this);
                    var result = voidWindow.ShowDialog();
                    
                    // 如果作廢成功，重新查詢以更新資料
                    if (result == true)
                    {
                        btnSearch_Click(sender, e);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"作廢折讓單時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgAllowance_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置序號，從1開始
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 切換搜尋區域的展開/收合狀態
        /// </summary>
        private void ToggleSearchArea_Click(object sender, RoutedEventArgs e)
        {
            _isSearchAreaCollapsed = !_isSearchAreaCollapsed;

            if (_isSearchAreaCollapsed)
            {
                // 收合：將查詢欄位與按鈕區域的高度設為0
                searchContentBorder.Height = 0;
                searchContentBorder.Visibility = Visibility.Collapsed;
                btnToggleSearch.Content = " - 展開";
            }
            else
            {
                // 展開：將查詢欄位與按鈕區域的高度設為Auto
                searchContentBorder.Height = double.NaN; // NaN 表示 Auto
                searchContentBorder.Visibility = Visibility.Visible;
                btnToggleSearch.Content = " - 收合";
            }
        }

        /// <summary>
        /// 複製儲存格內容
        /// </summary>
        private void CopyCellContent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var menuItem = sender as MenuItem;
                if (menuItem != null)
                {
                    // 從 ContextMenu 的 PlacementTarget 取得 DataGridCell
                    var contextMenu = menuItem.Parent as ContextMenu;
                    if (contextMenu != null)
                    {
                        var cell = contextMenu.PlacementTarget as DataGridCell;
                        if (cell != null)
                        {
                            // 嘗試從 TextBox 中取得文字
                            string textToCopy = "";
                            var textBox = FindVisualChild<TextBox>(cell);
                            if (textBox != null)
                            {
                                // 如果有選取的文字，複製選取的文字；否則複製全部文字
                                textToCopy = textBox.SelectedText;
                                if (string.IsNullOrEmpty(textToCopy))
                                {
                                    textToCopy = textBox.Text;
                                }
                            }
                            else
                            {
                                // 如果找不到 TextBox，嘗試從 ContentPresenter 取得內容
                                var contentPresenter = FindVisualChild<ContentPresenter>(cell);
                                if (contentPresenter != null && contentPresenter.Content != null)
                                {
                                    textToCopy = contentPresenter.Content.ToString();
                                }
                            }

                            if (!string.IsNullOrEmpty(textToCopy))
                            {
                                Clipboard.SetText(textToCopy);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"複製時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 在視覺樹中尋找指定類型的子元素
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T)
                {
                    return (T)child;
                }
                var childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }
            return null;
        }
    }
}
