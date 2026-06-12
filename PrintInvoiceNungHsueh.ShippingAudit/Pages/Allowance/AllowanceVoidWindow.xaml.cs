using System.Windows;
using PrintInvoice.BusinessComponent.Entity;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceVoidWindow.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceVoidWindow : Window
    {
        private AllowanceData _allowanceData;
        private AllowanceService _allowanceService;

        public AllowanceVoidWindow()
        {
            InitializeComponent();
            InitializeEvents();
            _allowanceService = new AllowanceService();
        }

        public AllowanceVoidWindow(AllowanceData allowanceData) : this()
        {
            _allowanceData = allowanceData;
            LoadAllowanceData();
            txtCancelRemark.Focus();
        }

        private void InitializeEvents()
        {
            btnBack.Click += BtnBack_Click;
            btnVoid.Click += BtnVoid_Click;
        }

        private void LoadAllowanceData()
        {
            try
            {
                if (_allowanceData != null)
                {
                    // 先顯示基本資料
                    lblAllowanceNo.Text = _allowanceData.AllowanceNo;
                    lblAllowanceDate.Text = _allowanceData.AllowanceDate.ToString("yyyy/MM/dd HH:mm:ss");
                    lblTotalAmt.Text = _allowanceData.AllowanceAmount.ToString("N2");
                    lblInvoiceNo.Text = _allowanceData.InvoiceNo;

                    // 從資料庫取得完整的折讓資料
                    var (allowance, details) = _allowanceService.GetAllowanceDetailByAllowanceNo(_allowanceData.AllowanceNo);
                    
                    if (allowance != null)
                    {
                        // 顯示稅率別
                        lblTaxType.Text = GetTaxTypeDisplayText(allowance.TaxType);
                        
                        // 顯示買方統編
                        lblBuyerBan.Text = allowance.BuyerBAN ?? "";
                    }
                    else
                    {
                        // 如果無法取得詳細資料，使用預設值
                        lblTaxType.Text = "應稅";
                        lblBuyerBan.Text = "";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入折讓資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                // 使用預設值
                lblTaxType.Text = "應稅";
                lblBuyerBan.Text = "";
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
                _ => "應稅"
            };
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void BtnVoid_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show($"確定要作廢折讓單號 {_allowanceData?.AllowanceNo} 嗎？", "確認作廢", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    // 執行作廢折讓單邏輯
                    VoidAllowance();
                    
                    MessageBox.Show($"已成功作廢折讓單號: {_allowanceData?.AllowanceNo}", "作廢成功", MessageBoxButton.OK, MessageBoxImage.Information);

                    // 產生折讓作廢的txt檔案
                    try
                    {
                        var fileExportService = new FileExportService();
                        string filePath = await fileExportService.GenerateTxtFileAsync(UploadFileType.Pos_AllowanceDelete, Setting.SellerBan, lblInvoiceNo.Text, lblAllowanceNo.Text);
                    }
                    catch (Exception ex)
                    {
                        // 記錄錯誤但不中斷流程
                    }


                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"作廢折讓單時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 執行作廢折讓單
        /// </summary>
        private void VoidAllowance()
        {
            try
            {
                if (_allowanceData == null)
                {
                    throw new Exception("折讓資料為空");
                }

                // 呼叫服務來執行作廢操作
                bool success = _allowanceService.VoidAllowance(_allowanceData.AllowanceNo, txtCancelRemark.Text);
                
                if (!success)
                {
                    throw new Exception("作廢操作失敗");
                }


            }
            catch (Exception ex)
            {
                throw new Exception($"執行作廢操作時發生錯誤: {ex.Message}", ex);
            }
        }
    }
}
