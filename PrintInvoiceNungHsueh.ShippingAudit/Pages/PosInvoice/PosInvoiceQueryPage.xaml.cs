using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoice.BusinessComponent.Services;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.PosInvoice
{
    /// <summary>
    /// PosInvoiceQueryPage.xaml 的互動邏輯
    /// </summary>
    public partial class PosInvoiceQueryPage : Page
    {
        private readonly PosInvoiceService _posInvoiceService;
        private bool _isSearchAreaCollapsed = false;

        public PosInvoiceQueryPage()
        {
            InitializeComponent();
            _posInvoiceService = new PosInvoiceService();
            InitializeControls();
        }

        /// <summary>
        /// 初始化控制項
        /// </summary>
        private void InitializeControls()
        {
            // 初始化發票狀態下拉選單
            cmbInvoiceStatus.Items.Clear();
            cmbInvoiceStatus.Items.Add("");
            cmbInvoiceStatus.Items.Add("發票開立");
            cmbInvoiceStatus.Items.Add("發票作廢");
            //cmbInvoiceStatus.Items.Add("折讓開立");
            //cmbInvoiceStatus.Items.Add("折讓作廢");
            cmbInvoiceStatus.SelectedIndex = 0;

            // 初始化上傳狀態下拉選單
            cmbUploadStatus.Items.Clear();
            cmbUploadStatus.Items.Add("");
            cmbUploadStatus.Items.Add("是");
            cmbUploadStatus.Items.Add("否");
            cmbUploadStatus.SelectedIndex = 0;

            // 設定發票日期為今天
            dpInvoiceDate.SelectedDate = DateTime.Today;

            // 初始化DataGrid
            dgPosInvoice.ItemsSource = new List<PosInvoiceData>();
            UpdateTotalCount(0);
        }

        /// <summary>
        /// 處理頁面標題控制項的關閉按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 查詢按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入中訊息
                btnSearch.IsEnabled = false;
                btnSearch.Content = "查詢中...";

                // 取得查詢條件
                var invoiceDate = dpInvoiceDate.SelectedDate;
                var invoiceNo = txtInvoiceNo.Text?.Trim();
                var sellerTaxId = txtSellerTaxId.Text?.Trim();
                var orderNumber = txtOrderNumber.Text?.Trim();
                var shippingNumber = txtShippingNumber.Text?.Trim();
                var invoiceStatus = cmbInvoiceStatus.SelectedItem?.ToString();
                var uploadStatus = cmbUploadStatus.SelectedItem?.ToString();

                // 呼叫查詢方法
                System.Collections.Generic.List<PrintInvoice.DataAccess.Models.PosInvoice> searchResults = await _posInvoiceService.GetPosInvoiceBySearchCriteriaAsync(
                    invoiceDate,
                    invoiceNo,
                    sellerTaxId,
                    orderNumber,
                    shippingNumber,
                    invoiceStatus,
                    uploadStatus);

                // 轉換為顯示用的資料格式
                System.Collections.Generic.List<PosInvoiceData> displayData = ConvertToPosInvoiceData(searchResults);

                // 更新DataGrid
                dgPosInvoice.ItemsSource = displayData;
                UpdateTotalCount(displayData.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 恢復按鈕狀態
                btnSearch.IsEnabled = true;
                btnSearch.Content = "查詢";
            }
        }

        /// <summary>
        /// 清除按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            // 清除所有搜尋條件
            dpInvoiceDate.SelectedDate = DateTime.Today;
            txtInvoiceNo.Text = string.Empty;
            txtSellerTaxId.Text = string.Empty;
            txtOrderNumber.Text = string.Empty;
            txtShippingNumber.Text = string.Empty;
            cmbInvoiceStatus.SelectedIndex = 0;
            cmbUploadStatus.SelectedIndex = 0;

            // 清除查詢結果
            dgPosInvoice.ItemsSource = new List<PosInvoiceData>();
            UpdateTotalCount(0);
        }

        /// <summary>
        /// 查看按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void btnView_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button?.DataContext is PosInvoiceData invoiceData)
                {
                    // 開啟發票詳細資料視窗（使用實際發票號；網格上可能為跨境／零元顯示文字）
                    var viewWindow = new PosInvoiceQueryViewWindow(invoiceData.ActualInvoiceNo);
                    viewWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查看詳細資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 跨境或零元內部序號發票：畫面上不當正式憑證列示，邏輯與跨境一致。
        /// </summary>
        private static bool IsNonFormalPosInvoice(PrintInvoice.DataAccess.Models.PosInvoice invoice) =>
            invoice != null && (invoice.Cross_Border == "跨境" || invoice.Cross_Border == "零元");

        /// <summary>
        /// 發票開立查詢網格上之發票號顯示文字。
        /// </summary>
        private static string GetPosInvoiceQueryDisplayInvoiceNo(PrintInvoice.DataAccess.Models.PosInvoice invoice)
        {
            if (invoice == null) return "";
            if (invoice.Cross_Border == "跨境") return "蝦皮開立(跨境)";
            if (invoice.Cross_Border == "零元") return "僅明細聯(零元)";
            return invoice.InvoiceNo ?? "";
        }

        /// <summary>
        /// 將 PosInvoice 資料轉換為顯示用的 PosInvoiceData 格式
        /// </summary>
        /// <param name="posInvoices">PosInvoice 資料列表</param>
        /// <returns>PosInvoiceData 資料列表</returns>
        private List<PosInvoiceData> ConvertToPosInvoiceData(List<PrintInvoice.DataAccess.Models.PosInvoice> posInvoices)
        {
            // 批次檢查所有發票的折讓單狀態，避免重複查詢資料庫
            var invoiceNumbers = posInvoices.Select(x => x.InvoiceNo).Distinct().ToList();
            var allowanceStatus = GetAllowanceStatusForInvoices(invoiceNumbers);

            return posInvoices.Select(invoice => 
            {
                var state = invoice.State.Value;
                var isUploaded = GetIsUploadedStatus(state, invoice.UploadFileToBankPro_1, invoice.UploadFileToBankPro_2, invoice.UploadFileToBankPro_4, invoice.UploadFileToBankPro_5);
                var nonFormal = IsNonFormalPosInvoice(invoice);
                
                return new PosInvoiceData
                {
                    OrderNumber = invoice.OrderNo,
                    Mas_no = invoice.Mas_No ?? "",
                    ShippingNumber = invoice.ShipmentNo ?? "",
                    ActualInvoiceNo = invoice.InvoiceNo ?? "",
                    InvoiceNo = GetPosInvoiceQueryDisplayInvoiceNo(invoice),
                    InvoiceDate = nonFormal ? null : invoice.InvoiceDate,
                    //TaxType = GetTaxTypeDisplayText(invoice.TaxType),
                    TaxType = nonFormal ? "" : (GetTaxTypeDisplayText(invoice.TaxType)),
                    BuyerTaxId = nonFormal ? "" : (invoice.BuyerBAN ?? ""),
                    TaxAmount = nonFormal ? null : (invoice.TaxAmt ?? 0),
                    InvoiceAmount = nonFormal ? null : (invoice.TotalAmt ?? 0),
                    //InvoiceVoid = invoice.CancelDate.HasValue
                    //    ? "發票作廢"
                    //    : (allowanceStatus.ContainsKey(invoice.InvoiceNo) && allowanceStatus[invoice.InvoiceNo]
                    //        ? "折讓開立"
                    //        : "發票開立"),
                    InvoiceVoid = nonFormal ? "" : (invoice.State == 1 ? "發票開立" : "發票作廢"),
                    State = state,
                    HasAllowance = allowanceStatus.ContainsKey(invoice.InvoiceNo) && allowanceStatus[invoice.InvoiceNo],
                    UploadFileToBankPro_1 = invoice.UploadFileToBankPro_1,
                    UploadFileToBankPro_2 = invoice.UploadFileToBankPro_2,
                    UploadFileToBankPro_4 = invoice.UploadFileToBankPro_4,
                    UploadFileToBankPro_5 = invoice.UploadFileToBankPro_5,
                    //IsUploaded = isUploaded,
                    IsUploaded = nonFormal ? "" : isUploaded,
                    Cross_Border = invoice.Cross_Border ?? ""
                };
            }).ToList();
        }

        /// <summary>
        /// 批次檢查多個發票號碼的折讓單狀態
        /// </summary>
        /// <param name="invoiceNumbers">發票號碼列表</param>
        /// <returns>發票號碼對應的折讓單狀態字典</returns>
        private Dictionary<string, bool> GetAllowanceStatusForInvoices(List<string> invoiceNumbers)
        {
            var result = new Dictionary<string, bool>();
            
            try
            {
                // 初始化所有發票為沒有折讓單
                foreach (var invoiceNo in invoiceNumbers)
                {
                    result[invoiceNo] = false;
                }

                // 批次查詢所有折讓單（排除作廢 State = 5）
                var allowanceService = new AllowanceService();
                var allAllowances = allowanceService.GetAllowanceBySearchCriteria()
                    .Where(a => a.State != 5)
                    .ToList();
                
                // 標記有折讓單的發票
                foreach (var allowance in allAllowances)
                {
                    if (invoiceNumbers.Contains(allowance.InvoiceNo))
                    {
                        result[allowance.InvoiceNo] = true;
                    }
                }
            }
            catch (Exception)
            {
                // 發生錯誤時預設所有發票都沒有折讓單
                foreach (var invoiceNo in invoiceNumbers)
                {
                    result[invoiceNo] = false;
                }
            }

            return result;
        }

        /// <summary>
        /// 取得稅別顯示文字
        /// </summary>
        /// <param name="taxType">稅別代碼</param>
        /// <returns>稅別顯示文字</returns>
        private string GetTaxTypeDisplayText(string taxType)
        {
            return taxType switch
            {
                "1" => "應稅",
                "3" => "免稅",
                "2" => "零稅率",
                _ => "未知"
            };
        }

        /// <summary>
        /// 根據狀態和對應的上傳欄位判斷是否上傳
        /// </summary>
        /// <param name="state">發票狀態</param>
        /// <param name="uploadFile1">UploadFileToBankPro_1</param>
        /// <param name="uploadFile2">UploadFileToBankPro_2</param>
        /// <param name="uploadFile4">UploadFileToBankPro_4</param>
        /// <param name="uploadFile5">UploadFileToBankPro_5</param>
        /// <returns>"是" 或 "否"</returns>
        private string GetIsUploadedStatus(int state, DateTime? uploadFile1, DateTime? uploadFile2, DateTime? uploadFile4, DateTime? uploadFile5)
        {
            return state switch
            {
                1 => uploadFile1.HasValue ? "是" : "否",
                2 => uploadFile2.HasValue ? "是" : "否",
                4 => uploadFile4.HasValue ? "是" : "否",
                5 => uploadFile5.HasValue ? "是" : "否",
                _ => "否"
            };
        }

        /// <summary>
        /// 更新總筆數顯示
        /// </summary>
        /// <param name="count">總筆數</param>
        private void UpdateTotalCount(int count)
        {
            txtTotalCount.Text = $"查詢總筆數 : {count}";
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is PosInvoiceData posInvoice)
            {
                try
                {
                    // 開啟發票作廢視窗
                    var voidWindow = new PosInvoiceVoidWindow(posInvoice.ActualInvoiceNo);
                    var result = voidWindow.ShowDialog();

                    // 如果作廢成功，重新查詢資料以更新顯示
                    if (result == true)
                    {
                        btnSearch_Click(sender, e); // 執行查詢按鈕點擊事件
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"開啟作廢視窗時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 列印託運單按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void btnPrintShipping_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is PosInvoiceData posInvoice)
            {
                try
                {
                    // 確認是否要重新列印
                    var result = MessageBox.Show(
                        $"確定要重印託運單 {posInvoice.OrderNumber} 嗎？",
                        "確認列印",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            // 1. 透過 PosInvoice 的 Mas_No 取回對應 OrderM 內的資料
                            OrderM orderM = null;
                            if (!string.IsNullOrEmpty(posInvoice.Mas_no))
                            {
                                var orderMService = new OrderMService();
                                var orderMList = orderMService.GetOrderMByMasNo(posInvoice.Mas_no);
                                if (orderMList != null && orderMList.Count > 0)
                                {
                                    orderM = orderMList.FirstOrDefault();
                                }
                            }

                            if (orderM == null)
                            {
                                MessageBox.Show($"找不到對應的訂單資料 (Mas_No: {posInvoice.Mas_no})", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            // 2. 取得 TranspotChannel、OrderNo (Cs_Ref)
                            string transpotChannel = orderM.TranspotChannel ?? "";
                            string orderNo = orderM.Cs_Ref ?? "";

                            if (string.IsNullOrEmpty(transpotChannel) || string.IsNullOrEmpty(orderNo))
                            {
                                MessageBox.Show($"訂單資料不完整 (TranspotChannel: {transpotChannel}, OrderNo: {orderNo})", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            // 3. 查詢對應 SplitPdf 檔案的產生時間 (SplitDate)
                            DateTime? splitDate = null;
                            string splitPdfPath = "";
                            using (var context = new ShippingAuditContext())
                            {
                                var splitPdf = await context.SplitPdf
                                    .AsNoTracking()
                                    .Where(sp => sp.Cs_Ref == orderNo 
                                                && sp.TranspotChannel == transpotChannel
                                                && sp.Result == "Y")
                                    .OrderByDescending(sp => sp.SplitDate)
                                    .Select(sp => new { sp.SplitDate, sp.FilePath })
                                    .FirstOrDefaultAsync();

                                if (splitPdf != null)
                                {
                                    splitDate = splitPdf.SplitDate;
                                    splitPdfPath = splitPdf.FilePath;
                                }
                            }

                            if (!splitDate.HasValue)
                            {
                                MessageBox.Show($"找不到對應的託運單PDF檔案 (OrderNo: {orderNo}, TranspotChannel: {transpotChannel})", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            if (string.IsNullOrEmpty(splitPdfPath))
                            {
                                MessageBox.Show($"找不到對應的託運單PDF檔案 (OrderNo: {orderNo}, TranspotChannel: {transpotChannel})", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            // 2. 根據運輸通路選擇印表機
                            var printerName = Utility.GetPrinterByTranspotChannel(transpotChannel);

                            if (string.IsNullOrEmpty(printerName))
                            {
                                MessageBox.Show($"不支援的運輸通路: {transpotChannel}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return ;
                            }

                            // 3. 列印PDF
                            await Utility.PrintPdfFileAsync(splitPdfPath, printerName);

                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"取得訂單資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"重新列印時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        //private async Task<string> GetShippingLabelPdfAsync(string orderNo, DateTime date)
        //{
        //    try
        //    {
        //        // 1. 查詢託運單PDF路徑
        //        using (var splitPdfService = new SplitPdfService())
        //        {
        //            return await splitPdfService.GetShippingLabelPdfPathAsync(orderNo, date.Date);
        //            //return await splitPdfService.GetShippingLabelPdfPathAsync(orderNo, DateTime.Today);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return "";
        //    }
        //}

        /// <summary>
        /// 列印電子發票按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void btnPrintInvoiceNo_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is PosInvoiceData posInvoice)
            {
                try
                {
                    // 確認是否要重新列印
                    var result = MessageBox.Show(
                        $"確定要補印列印發票 {posInvoice.InvoiceNo} 嗎？",
                        "確認列印",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        // 呼叫 ComposeInvoiceTxt 產生發票列印檔
                        var (success, errorMessage) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt(posInvoice.ActualInvoiceNo, PrintInvoiceType.InvoiceReprint, posInvoice.Mas_no);
                        if (success)
                        {
                            //使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
                            PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ExecutePrintInvoiceProcess();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"重新列印時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 上傳按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void btnUpload_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is PosInvoiceData posInvoice)
            {
                try
                {
                    // 確認是否要重新上傳
                    var result = MessageBox.Show(
                        $"確定要重新上傳發票 {posInvoice.InvoiceNo} 嗎？",
                        "確認上傳",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        // 產生發票開立的txt檔案
                        try
                        {
                            var fileExportService = new FileExportService();
                            var pos_Invoice = UploadFileType.Pos_Invoice;
                            if (posInvoice.State == 2)
                            {
                                pos_Invoice = UploadFileType.Pos_InvoiceDelete;
                            }
                            string filePath = await fileExportService.GenerateTxtFileAsync(pos_Invoice, Setting.SellerBan, posInvoice.ActualInvoiceNo, "");
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                MessageBox.Show($"發票 {posInvoice.InvoiceNo} 重新上傳成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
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


        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgPosInvoice_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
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

        /// <summary>
        /// POS發票資料模型
        /// </summary>
        public class PosInvoiceData
        {
            public string OrderNumber { get; set; }
            public string Mas_no { get; set; }
            public string ShippingNumber { get; set; }
            /// <summary>資料庫發票號（查詢／作廢／上傳／列印用）。網格顯示請用 <see cref="InvoiceNo"/>。</summary>
            public string ActualInvoiceNo { get; set; }
            public string InvoiceNo { get; set; }
            public DateTime? InvoiceDate { get; set; }
            public string TaxType { get; set; }
            public string BuyerTaxId { get; set; }
            public decimal? TaxAmount { get; set; }
            public decimal? InvoiceAmount { get; set; }
            public string InvoiceVoid { get; set; }
            public int State { get; set; }
            public bool HasAllowance { get; set; }
            public DateTime? UploadFileToBankPro_1 { get; set; }
            public DateTime? UploadFileToBankPro_2 { get; set; }
            public DateTime? UploadFileToBankPro_4 { get; set; }
            public DateTime? UploadFileToBankPro_5 { get; set; }
            public string IsUploaded { get; set; }
            public string Cross_Border { get; set; }
        }
      
    }
}
