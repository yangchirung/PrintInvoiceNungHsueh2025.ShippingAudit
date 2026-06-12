using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// ShippingAuditQueryViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingAuditQueryViewWindow : Window
    {
        private readonly string _masNo;
        private readonly OrderMService _orderMService;

        public ShippingAuditQueryViewWindow(string masNo)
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
            dgOrderDetail.LoadingRow += DgOrderDetail_LoadingRow;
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
                lblMachineNo.Text = orderM.Status == "AbnormalSend" ? (orderM.Excp_Device ?? "") : (orderM.Ship_Device ?? "");
                lblCs_Ref.Text = orderM.Cs_Ref ?? "";
                lblPickingStatus.Text = ConvertStatusToChinese(orderM.Status);
                lblMas_No.Text = orderM.Mas_No ?? "";

                // 轉換為 ViewModel 並顯示明細
                var viewModels = orderDetails.Select(od => new OrderDetailViewModel_Query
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

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgOrderDetail_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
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

    // 用於 DataGrid 顯示的 ViewModel
    public class OrderDetailViewModel_Query
    {
        public string Stk_C { get; set; }
        public string Stk_Name { get; set; }
        public int Stk_Qty { get; set; }
        public int Stk_Scanned_Qty { get; set; }
    }
}
