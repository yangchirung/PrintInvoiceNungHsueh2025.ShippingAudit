using System.Windows;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// ShippingAuditAbnormalSendViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingAuditAbnormalSendViewWindow : Window
    {
        private readonly string _masNo;
        private readonly OrderMService _orderMService;

        public ShippingAuditAbnormalSendViewWindow(string masNo)
        {
            InitializeComponent();
            _masNo = masNo;
            _orderMService = new OrderMService();
            
            LoadData();
            SetupEventHandlers();
        }

        private void SetupEventHandlers()
        {
            btnBack.Click += BtnBack_Click;
        }

        private async void LoadData()
        {
            try
            {
                // 根據揀貨單號查詢訂單資料
                var (orderM, orderDetails) = await _orderMService.GetOrderByMasNoAsync(_masNo, false);

                if (orderM == null)
                {
                    MessageBox.Show($"找不到揀貨單號為 {_masNo} 的訂單資料", "查無資料", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                    return;
                }

                // 顯示訂單基本資訊
                lblMachineNo.Content = orderM.Excp_Device ?? ""; //顯示異常處理的機台           
                lblCs_Ref.Content = orderM.Cs_Ref ?? "";               
                lblPickingStatus.Content = ConvertStatusToChinese(orderM.Status);
                lblMas_No.Content = orderM.Mas_No ?? "";

                // 轉換為 ViewModel 並顯示明細
                var viewModels = orderDetails.Select(od => new OrderDetailViewModel_Auth
                {
                    Stk_C = od.Stk_C,
                    Stk_Name = od.Stk_Name,
                    Stk_Qty = od.Stk_Qty,
                    Stk_Scanned_Qty = od.Stk_Scanned_Qty
                }).ToList();

                dgOrderDetail.ItemsSource = viewModels;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private string ConvertStatusToChinese(string status)
        {
            if (string.IsNullOrEmpty(status))
                return "未出貨";

            if (status == Enums.OrderStatus.FinishAll.ToString())
                return "全部出貨";
            else if (status == Enums.OrderStatus.FinishPart.ToString())
                return "部份出貨";
            else if (status == Enums.OrderStatus.AbnormalSend.ToString())
                return "異常處理送出";
            else if (status == Enums.OrderStatus.Deleted.ToString())
                return "已刪單";
            else
                return "未出貨";
        }
    }

    // 用於 DataGrid 顯示的 ViewModel
    public class OrderDetailViewModel_Auth
    {
        public string Stk_C { get; set; }
        public string Stk_Name { get; set; }
        public int Stk_Qty { get; set; }
        public int Stk_Scanned_Qty { get; set; }
    }
}
