using PrintInvoice.BusinessComponent.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.PosInvoice
{
    /// <summary>
    /// PosInvoiceQueryViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PosInvoiceQueryViewWindow : Window
    {
        private readonly PosInvoiceService _posInvoiceService;
        private readonly string _invoiceNo;

        public PosInvoiceQueryViewWindow(string invoiceNo)
        {
            InitializeComponent();
            _posInvoiceService = new PosInvoiceService();
            _invoiceNo = invoiceNo;
            
            // 設定視窗標題
            this.Title = $"發票詳細資料 - {invoiceNo}";
            
            // 載入資料
            LoadInvoiceData();
            
            // 設定按鈕事件
            btnBack.Click += BtnBack_Click;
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
                var (invoice, details) = await _posInvoiceService.GetInvoiceByInvoiceNoAsync(_invoiceNo);
                
                if (invoice == null)
                {
                    MessageBox.Show($"找不到發票號碼 {_invoiceNo} 的資料", "查無資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                    this.Close();
                    return;
                }

                // 顯示發票主檔資料
                DisplayInvoiceData(invoice);
                
                // 顯示發票明細資料
                DisplayInvoiceDetails(details);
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
        /// 顯示發票主檔資料
        /// </summary>
        /// <param name="invoice">發票主檔資料</param>
        private void DisplayInvoiceData(PrintInvoice.DataAccess.Models.PosInvoice invoice)
        {
            // 發票號碼
            lblInvoiceNo.Text = invoice.InvoiceNo;
            
            // 發票日期
            lblInvoiceDate.Text = invoice.InvoiceDate.ToString("yyyy/MM/dd HH:mm:ss");
            
            // 折讓日期（作廢日期）
            lblCancelDate.Text = invoice.CancelDate?.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
            
            // 稅別
            lblTaxType.Text = GetTaxTypeDisplayText(invoice.TaxType);
            
            // 買方統編
            lblBuyerBan.Text = invoice.BuyerBAN ?? "";
            
            // 賣方統編
            lblSellerBan.Text = invoice.SellerBAN ?? "";
            
            // 上傳時間（根據State選擇對應的上傳時間欄位）
            DateTime? uploadTime = null;
            if (invoice.State.HasValue)
            {
                switch (invoice.State.Value)
                {
                    case 1:
                        uploadTime = invoice.UploadFileToBankPro_1;
                        break;
                    case 2:
                        uploadTime = invoice.UploadFileToBankPro_2;
                        break;
                    case 4:
                        uploadTime = invoice.UploadFileToBankPro_4;
                        break;
                    case 5:
                        uploadTime = invoice.UploadFileToBankPro_5;
                        break;
                }
            }
            lblUploadTime.Text = uploadTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
            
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
        /// 顯示發票明細資料
        /// </summary>
        /// <param name="details">發票明細資料列表</param>
        private void DisplayInvoiceDetails(List<PrintInvoice.DataAccess.Models.PosInvoiceDetail> details)
        {
            // 轉換為顯示用的資料格式
            var displayData = details.Select(detail => new PosInvoiceDetailData
            {
                ItemID = detail.ItemID ?? "",
                ItemName = detail.ItemName ?? "",
                Qty = detail.Qty?.ToString() ?? "0",
                UnitPrice = (detail.UnitPrice ?? 0).ToString("N2"),
                TotalAmt = (detail.TotalAmt ?? 0).ToString("N2"),
                TaxType = GetTaxTypeDisplayText(detail.TaxType),
                Remark = detail.Remark ?? ""
            }).ToList();

            // 設定 DataGrid 資料來源
            dgPosInvoiceDetail.ItemsSource = displayData;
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
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgPosInvoiceDetail_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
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
    /// POS發票明細資料模型（用於顯示）
    /// </summary>
    public class PosInvoiceDetailData
    {
        public string ItemID { get; set; }
        public string ItemName { get; set; }
        public string Qty { get; set; }
        public string UnitPrice { get; set; }
        public string TotalAmt { get; set; }
        public string TaxType { get; set; }
        public string Remark { get; set; }
    }
}
