using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess.Models;
using PosInvoiceModel = PrintInvoice.DataAccess.Models.PosInvoice;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceQueryViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceQueryViewWindow : Window
    {
        private readonly AllowanceService _allowanceService;
        private readonly string _allowanceNo;

        public AllowanceQueryViewWindow(string allowanceNo)
        {
            InitializeComponent();
            _allowanceService = new AllowanceService();
            _allowanceNo = allowanceNo;
            
            // 設定返回按鈕事件
            btnBack.Click += BtnBack_Click;
            
            // 載入折讓資料
            LoadAllowanceData();
        }

        /// <summary>
        /// 載入折讓資料
        /// </summary>
        private void LoadAllowanceData()
        {
            try
            {
                // 呼叫 AllowanceService.GetAllowanceDetailByAllowanceNo 查詢折讓詳細資料
                var (allowance, details) = _allowanceService.GetAllowanceDetailByAllowanceNo(_allowanceNo);

                if (allowance != null)
                {
                    // 更新畫面顯示
                    lblInvoiceNo.Text = allowance.InvoiceNo;
                    lblInvoiceDate.Text = allowance.InvoiceDate.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
                    lblAllowanceNo.Text = allowance.AllowanceNo;
                    lblAllowanceDate.Text = allowance.AllowanceDate?.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
                    lblCancelDate.Text = allowance.CancelDate?.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
                    lblUploadTime.Text = GetUploadTime(allowance);
                    lblTaxType.Text = GetTaxTypeDisplayText(allowance.TaxType);
                    lblTotalAmt.Text = (allowance.TotalAmt ?? 0).ToString("N2");
                    lblTaxAmt.Text = (allowance.TaxAmt ?? 0).ToString("N2");
                    // 根據稅率別選擇銷售金額欄位
                    decimal salesAmount = allowance.TaxType switch
                    {
                        "1" => allowance.SalesAmt ?? 0,        // 應稅：使用 SalesAmt
                        "3" => allowance.FreeTaxSalesAmt ?? 0, // 免稅：使用 FreeTaxSalesAmt
                        _ => allowance.SalesAmt ?? 0            // 其他情況：預設使用 SalesAmt
                    };
                    lblSalesAmt.Text = salesAmount.ToString("N2");
                    // 載入折讓明細資料到 DataGrid
                    LoadAllowanceDetails(details);
                }
                else
                {
                    MessageBox.Show($"找不到折讓單號 {_allowanceNo} 的資料", "查無資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入折讓資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
        }

        /// <summary>
        /// 載入折讓明細資料
        /// </summary>
        private void LoadAllowanceDetails(List<PosInvoiceDetail> details)
        {
            try
            {
                // 轉換為顯示用的資料格式
                var displayData = details.Select(detail => new AllowanceViewDetailData
                {
                    ProductCode = detail.ItemID ?? "",
                    ProductName = detail.ItemName ?? "",
                    Quantity = (int)(detail.Qty ?? 0),
                    UnitPrice = detail.UnitPrice ?? 0,
                    Amount = detail.TotalAmt ?? 0,
                    TaxType = GetTaxTypeDisplayText(detail.TaxType),
                    // 根據 TaxType 決定顯示的未稅金額
                    TaxExcludedAmount = detail.TaxType switch
                    {
                        "1" => detail.SalesAmt ?? 0,        // 應稅：使用 SalesAmt
                        "3" => detail.FreeTaxSalesAmt ?? 0, // 免稅：使用 FreeTaxSalesAmt
                        _ => detail.SalesAmt ?? 0            // 其他情況：預設使用 SalesAmt
                    },
                    // 稅額直接顯示 TaxAmt
                    TaxAmount = detail.TaxAmt ?? 0
                }).ToList();

                // 設定 DataGrid 資料來源
                dgPosInvoiceDetail.ItemsSource = displayData;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入折讓明細時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
        /// 根據狀態取得上傳時間
        /// </summary>
        /// <param name="allowance">折讓資料</param>
        /// <returns>上傳時間字串</returns>
        private string GetUploadTime(PosInvoiceModel allowance)
        {
            DateTime? uploadTime = allowance.State switch
            {
                1 => allowance.UploadFileToBankPro_1,
                2 => allowance.UploadFileToBankPro_2,
                4 => allowance.UploadFileToBankPro_4,
                5 => allowance.UploadFileToBankPro_5,
                _ => null
            };

            return uploadTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? "";
        }

        /// <summary>
        /// 返回按鈕點擊事件
        /// </summary>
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
    /// 折讓檢視明細資料模型
    /// </summary>
    public class AllowanceViewDetailData
    {
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
        public string TaxType { get; set; }
        public decimal TaxExcludedAmount { get; set; }
        public decimal TaxAmount { get; set; }
    }
}
