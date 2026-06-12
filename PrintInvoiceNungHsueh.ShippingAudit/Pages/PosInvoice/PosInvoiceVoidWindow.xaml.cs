using System.Windows;
using System.Windows.Input;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.PosInvoice
{
    /// <summary>
    /// PosInvoiceVoidWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PosInvoiceVoidWindow : Window
    {
        private readonly PosInvoiceService _posInvoiceService;
        private readonly string _invoiceNo;
        private PrintInvoice.DataAccess.Models.PosInvoice _invoiceData;

        public PosInvoiceVoidWindow(string invoiceNo)
        {
            InitializeComponent();
            _posInvoiceService = new PosInvoiceService();
            _invoiceNo = invoiceNo;
            
            // 設定視窗標題
            this.Title = $"發票作廢 - {invoiceNo}";
            
            // 載入發票資料
            LoadInvoiceData();

            txtCancelRemark.Focus();
            
            // 設定按鈕事件
            btnBack.Click += BtnBack_Click;
            btnVoid.Click += BtnVoid_Click;
        }

        /// <summary>
        /// 載入發票資料
        /// </summary>
        private async void LoadInvoiceData()
        {
            try
            {
                // 顯示載入中訊息
                this.Cursor = Cursors.Wait;
                
                // 查詢發票資料
                (PrintInvoice.DataAccess.Models.PosInvoice invoice, System.Collections.Generic.List<PrintInvoice.DataAccess.Models.PosInvoiceDetail> details) = await _posInvoiceService.GetInvoiceByInvoiceNoAsync(_invoiceNo);
                
                if (invoice == null)
                {
                    MessageBox.Show($"找不到發票號碼 {_invoiceNo} 的資料", "查無資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                    this.Close();
                    return;
                }

                _invoiceData = invoice;
                
                // 顯示發票資料
                DisplayInvoiceData(invoice);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入發票資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
            finally
            {
                this.Cursor = Cursors.Arrow;
            }
        }

        /// <summary>
        /// 顯示發票資料
        /// </summary>
        /// <param name="invoice">發票資料</param>
        private void DisplayInvoiceData(PrintInvoice.DataAccess.Models.PosInvoice invoice)
        {
            // 發票號碼
            lblInvoiceNo.Text = invoice.InvoiceNo;
            
            // 發票日期
            lblInvoiceDate.Text = invoice.InvoiceDate.ToString("yyyy/MM/dd HH:mm:ss");
            
            // 稅別
            lblTaxType.Text = GetTaxTypeDisplayText(invoice.TaxType);
            
            // 買方統編
            lblBuyerBan.Text = invoice.BuyerBAN ?? "";
            
            // 賣方統編
            lblSellerBan.Text = invoice.SellerBAN ?? "";
            
            // 發票金額
            lblTotalAmt.Text = (invoice.TotalAmt ?? 0).ToString("N2");
            
            // 應稅總金額
            lblSalesAmt.Text = (invoice.SalesAmt ?? 0).ToString("N2");
            
            // 稅額
            lblTaxAmt.Text = (invoice.TaxAmt ?? 0).ToString("N2");
            
            // 免稅總金額
            lblFreeTaxSalesAmt.Text = (invoice.FreeTaxSalesAmt ?? 0).ToString("N2");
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
        /// 返回按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 發票作廢按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void BtnVoid_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                // 確認是否要作廢
                var result = MessageBox.Show(
                    $"確定要作廢發票 {_invoiceNo} 嗎？\n作廢原因：{txtCancelRemark.Text.Trim()}",
                    "確認作廢",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    // 顯示處理中訊息
                    btnVoid.IsEnabled = false;
                    btnVoid.Content = "處理中...";
                    this.Cursor = Cursors.Wait;

                    // 呼叫作廢發票服務
                    (bool success, string errorMessage) = await _posInvoiceService.VoidInvoiceAsync(
                        _invoiceNo, 
                        CurrentUser.Account,
                        txtCancelRemark.Text.Trim());

                    if (success)
                    {
                        MessageBox.Show($"發票 {_invoiceNo} 作廢成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);

                        // 產生發票作廢的txt檔案
                        try
                        {
                            var fileExportService = new FileExportService();
                            string filePath = await fileExportService.GenerateTxtFileAsync(UploadFileType.Pos_InvoiceDelete, Setting.SellerBan, _invoiceNo, "");
                        }
                        catch (Exception ex)
                        {
                            // 記錄錯誤但不中斷流程
                        }

                        this.DialogResult = true; // 設定對話結果為成功
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show($"作廢發票失敗: {errorMessage}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"作廢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 恢復按鈕狀態
                btnVoid.IsEnabled = true;
                btnVoid.Content = "發票作廢";
                this.Cursor = Cursors.Arrow;
            }
        }
    }
}
