using System.Windows;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Invoice
{
    /// <summary>
    /// InvoiceRangeSettingsViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class InvoiceRangeSettingsViewWindow : Window
    {
        private readonly int? _invoiceRangeId;
        private readonly ShippingAuditContext _context;

        public InvoiceRangeSettingsViewWindow(int? invoiceRangeId)
        {
            InitializeComponent();
            _invoiceRangeId = invoiceRangeId;
            _context = new ShippingAuditContext();
            
            // 載入發票流水號設定資料
            LoadInvoiceRangeDataAsync();
        }

        /// <summary>
        /// 載入發票流水號設定資料
        /// </summary>
        private async void LoadInvoiceRangeDataAsync()
        {
            try
            {
                if (_invoiceRangeId == null)
                {
                    MessageBox.Show("無法取得發票流水號設定ID", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 呼叫 InvoiceRangeService 取得發票流水號設定資料
                var invoiceRangeService = new InvoiceRangeService(_context);
                var invoiceRange = await invoiceRangeService.GetByIdAsync(_invoiceRangeId.Value);

                if (invoiceRange == null)
                {
                    MessageBox.Show($"找不到ID為 '{_invoiceRangeId}' 的發票流水號設定資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 載入資料到控制項
                lblYear.Text = invoiceRange.Year.ToString();
                
                // 設定發票年月顯示文字
                string invoiceMonthText = $"{invoiceRange.StartMonth} ~ {invoiceRange.EndMonth}";
                lblInvoiceMonth.Text = invoiceMonthText;
                
                // 設定發票起始號碼
                lblInvoiceStart.Text = invoiceRange.InvoiceStart;
                
                // 設定發票結束號碼
                lblInvoiceEnd.Text = invoiceRange.InvoiceEnd;
                
                // 設定最後使用號碼
                lblInvoiceLast.Text = invoiceRange.InvoiceLast;
                
                // 設定已使用數量
                lblUseQty.Text = invoiceRange.UseQty.ToString();
                
                // 設定安全存量
                lblSafetyQty.Text = invoiceRange.SafetyQty.ToString();
                
                // 設定啟用狀態顯示文字
                lblIsActive.Text = invoiceRange.IsActive ? "啟用" : "停用";
                
                // 設定備註
                lblMemo.Text = string.IsNullOrWhiteSpace(invoiceRange.Memo) ? "" : invoiceRange.Memo;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入發票流水號設定資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 視窗關閉事件處理
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context?.Dispose();
        }
    }
} 