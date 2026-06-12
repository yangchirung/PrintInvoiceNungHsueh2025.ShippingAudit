using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoice.BusinessComponent.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceAddPage.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceAddPage : Page
    {      
        private readonly PosInvoiceService _posInvoiceService;
        private List<InvoiceData> invoiceList;
        private bool _isSearchAreaCollapsed = false;

        public AllowanceAddPage()
        {
            InitializeComponent();
            _posInvoiceService = new PosInvoiceService();
            invoiceList = new List<InvoiceData>();
            InitializeData();
        }

        /// <summary>
        /// 初始化資料
        /// </summary>
        private void InitializeData()
        {
            // 設定發票日期為今天
            dpInvoiceDate.SelectedDate = DateTime.Today;
            
            dgPosInvoice.ItemsSource = invoiceList;
            UpdateTotalCount();
        }

        /// <summary>
        /// 查詢按鈕點擊事件
        /// </summary>
        private async void btnQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ReExecuteQuery();
                //string orderNo = txtOrderNo.Text?.Trim();
                //string invoiceNo = txtInvoiceNo.Text?.Trim();
                //DateTime? invoiceDate = dpInvoiceDate.SelectedDate;

                //// 驗證輸入
                //if (string.IsNullOrEmpty(orderNo) && string.IsNullOrEmpty(invoiceNo) && !invoiceDate.HasValue)
                //{
                //    MessageBox.Show("請至少輸入訂單號碼、發票號碼或發票日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                //    return;
                //}

                //// 呼叫 PosInvoiceService 的 GetPosInvoiceBySearchCriteriaAsync 方法
                //var invoices = await _posInvoiceService.GetInvoicesForAllowanceAsync(
                //    orderNo, invoiceNo, invoiceDate);

                //// 轉換為顯示用的資料格式
                //invoiceList = invoices.Select(invoice => new InvoiceData
                //{
                //    OrderNo = invoice.OrderNo,
                //    ShippingNo = invoice.ShipmentNo,
                //    InvoiceNo = invoice.InvoiceNo,
                //    InvoiceDate = invoice.InvoiceDate,
                //    TaxType = invoice.TaxType == "1" ? "應稅" : "免稅",
                //    BuyerTaxId = invoice.BuyerBAN,
                //    TaxAmt = invoice.TaxAmt ?? 0,
                //    TotalAmt = invoice.TotalAmt ?? 0,
                //    SellerTaxId = invoice.SellerBAN
                //}).ToList();

                //// 更新 DataGrid 顯示
                //dgPosInvoice.ItemsSource = invoiceList;
                //UpdateTotalCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 清除按鈕點擊事件
        /// </summary>
        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            txtOrderNo.Text = string.Empty;
            txtInvoiceNo.Text = string.Empty;
            dpInvoiceDate.SelectedDate = DateTime.Today;
            dgPosInvoice.ItemsSource = null;
            UpdateTotalCount();
        }

        /// <summary>
        /// 折讓開立按鈕點擊事件
        /// </summary>
        private void btnAllowance_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var invoiceData = button.DataContext as InvoiceData;

                if (invoiceData != null)
                {
                    // 建立並顯示 AllowanceAddWindow
                    var allowanceWindow = new AllowanceAddWindow(invoiceData.InvoiceNo);
                    allowanceWindow.Owner = Window.GetWindow(this);
                    bool? result = allowanceWindow.ShowDialog();
                    
                    // 如果折讓開立視窗關閉後，重新執行查詢
                    if (result.HasValue)
                    {
                        // 重新執行查詢
                        ReExecuteQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"折讓開立時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 重新執行查詢
        /// </summary>
        private async void ReExecuteQuery()
        {
            try
            {
                string orderNo = txtOrderNo.Text?.Trim();
                string invoiceNo = txtInvoiceNo.Text?.Trim();
                DateTime? invoiceDate = dpInvoiceDate.SelectedDate;

                // 驗證輸入
                if (string.IsNullOrEmpty(orderNo) && string.IsNullOrEmpty(invoiceNo) && !invoiceDate.HasValue)
                {
                    return; // 如果沒有查詢條件，不執行查詢
                }

                // 呼叫 PosInvoiceService 的 GetPosInvoiceBySearchCriteriaAsync 方法
                var invoices = await _posInvoiceService.GetInvoicesForAllowanceAsync(
                    orderNo, invoiceNo, invoiceDate);

                // 轉換為顯示用的資料格式
                invoiceList = invoices.Select(invoice => new InvoiceData
                {
                    OrderNo = invoice.OrderNo,
                    ShippingNo = invoice.ShipmentNo,
                    InvoiceNo = invoice.InvoiceNo,
                    InvoiceDate = invoice.InvoiceDate,
                    TaxType = invoice.TaxType == "1" ? "應稅" : "免稅",
                    BuyerTaxId = invoice.BuyerBAN,
                    TaxAmt = invoice.TaxAmt ?? 0,
                    TotalAmt = invoice.TotalAmt ?? 0,
                    SellerTaxId = invoice.SellerBAN,
                    UploadFileToBankPro_1 = invoice.UploadFileToBankPro_1,
                    UploadFileToBankPro_2 = invoice.UploadFileToBankPro_2,
                    UploadFileToBankPro_4 = invoice.UploadFileToBankPro_4,
                    UploadFileToBankPro_5 = invoice.UploadFileToBankPro_5
                }).ToList();

                // 更新 DataGrid 顯示
                dgPosInvoice.ItemsSource = invoiceList;
                UpdateTotalCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重新查詢時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新總筆數顯示
        /// </summary>
        private void UpdateTotalCount()
        {
            var count = dgPosInvoice.ItemsSource?.Cast<object>().Count() ?? 0;
            txtTotalCount.Text = $"查詢總筆數 : {count}";
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgPosInvoice_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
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

    /// <summary>
    /// 發票資料模型
    /// </summary>
    public class InvoiceData
    {
        public string OrderNo { get; set; }
        public string ShippingNo { get; set; }
        public string InvoiceNo { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string TaxType { get; set; }
        public string BuyerTaxId { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal TotalAmt { get; set; }
        public string SellerTaxId { get; set; }

        public DateTime? UploadFileToBankPro_1 { get; set; }
        public DateTime? UploadFileToBankPro_2 { get; set; }
        public DateTime? UploadFileToBankPro_4 { get; set; }
        public DateTime? UploadFileToBankPro_5 { get; set; }
        public string IsUploaded { get; set; }
    }
} 