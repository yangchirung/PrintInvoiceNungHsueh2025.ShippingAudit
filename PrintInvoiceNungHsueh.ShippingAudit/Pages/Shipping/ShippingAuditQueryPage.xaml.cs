using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// ShippingAuditQueryPage.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingAuditQueryPage : Page
    {
        private OrderMService _orderMService;
        private MachineService _machineService;
        private PickingErrorReasonService _pickingErrorReasonService;
        private UserAccountService _userAccountService;
        private bool _isSearchAreaCollapsed = false;

        public ShippingAuditQueryPage()
        {
            InitializeComponent();
            InitializeServices();
            LoadInitialData();
        }
         
        private void InitializeServices()
        {
            _orderMService = new OrderMService();
            _machineService = new MachineService();
            _pickingErrorReasonService = new PickingErrorReasonService();
            _userAccountService = new UserAccountService();
        }

        private void LoadInitialData()
        {
            try
            {
                // 載入機台資料
                var machines = _machineService.GetAllMachines();
                
                // 在第一行增加空白選項
                var machinesWithEmpty = new List<Machine> { new Machine { Id = 0, MachineNo = "" } };
                machinesWithEmpty.AddRange(machines);
                
                cboMachine.ItemsSource = machinesWithEmpty;
                cboMachine.DisplayMemberPath = "MachineNo";
                cboMachine.SelectedValuePath = "Id";

                // 載入單據狀態選項
                var statusOptions = new List<string> { "", "未出貨", "部份出貨", "全部出貨", "異常處理送出", "已刪單" };
                cboOrderStatus.ItemsSource = statusOptions;
                cboOrderStatus.SelectedIndex = 0;

                // 設定預設日期
                dpStartDate.SelectedDate = DateTime.Today;
                dpEndDate.SelectedDate = DateTime.Today;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入初始資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            // 清除所有搜尋條件
            cboMachine.SelectedIndex = 0;
            cboOrderStatus.SelectedIndex = 0;
            txtCs_Ref.Clear();
            txtMas_No.Clear();
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;
            
            // 清除查詢結果
            dgOrderM.ItemsSource = null;
            txtTotalCount.Text = "查詢總筆數 : 0";
        }

        private void btnQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 執行查詢邏輯
                var queryResults = ExecuteQuery();
                
                // 更新 DataGrid
                dgOrderM.ItemsSource = queryResults;
                
                // 更新總筆數
                txtTotalCount.Text = $"查詢總筆數 : {queryResults.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgOrderM_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        private List<OrderMViewModel_Query> ExecuteQuery()
        {
            // 取得搜尋條件
            var selectedMachine = cboMachine.SelectedItem as Machine;//機台
            var machineNo = selectedMachine?.MachineNo;
            var status = cboOrderStatus.SelectedItem?.ToString();//訂單狀態
            var cs_Ref = txtCs_Ref.Text?.Trim();//訂單號碼
            var mas_No = txtMas_No.Text?.Trim();//揀貨單號
            var startDate = dpStartDate.SelectedDate;//單據匯入起日
            var endDate = dpEndDate.SelectedDate;//單據匯入迄日

            // 執行查詢
            var orders = _orderMService.GetOrdersBySearchCriteria(
                machineNo, status, cs_Ref, mas_No, startDate, endDate);

            // 取得異常原因對照表
            var errorReasons = _pickingErrorReasonService.GetActiveErrorReasons();
            var errorReasonDict = errorReasons.ToDictionary(x => x.ReasonCode, x => x.ReasonDescription);
            
            // 取得使用者帳號對照表 (Account -> AccountName)
            var userAccounts = _userAccountService.GetAllUserAccounts();
            var userAccountDict = userAccounts.ToDictionary(x => x.Account, x => x.AccountName);
            
            // 轉換為 ViewModel
            var viewModels = new List<OrderMViewModel_Query>();
            
            foreach (var order in orders)
            {
                // 取得訂單明細
                var orderDetails = _orderMService.GetOrderDetailsByOrderMId(order.Id);
                
                // 計算檢核數量
                var checkQuantity = orderDetails.Sum(od => od.Stk_Qty);
                var checkedQuantity = orderDetails.Sum(od => od.Stk_Scanned_Qty);

                // 轉換異常原因代號為中文描述
                string exceptionReason = "";
                if (!string.IsNullOrEmpty(order.Excp_Remark))
                {
                    exceptionReason = errorReasonDict.ContainsKey(order.Excp_Remark) 
                        ? errorReasonDict[order.Excp_Remark] 
                        : order.Excp_Remark; // 如果找不到對應的中文，就顯示原始代號
                }

                //{ "", "未出貨", "部份出貨", "全部出貨", "異常處理送出", "已刪單" }
                var machine = "";
                if (order.Status == "異常處理送出")
                {
                    machine = order.Excp_Device;
                }
                else if (order.Status == "已刪單")
                {
                    machine = order.Cancel_Device;
                }
                else if (order.Status == "部份出貨" || order.Status == "全部出貨")
                {
                    machine = order.Ship_Device;
                }

                viewModels.Add(new OrderMViewModel_Query
                {
                    Id = order.Id,
                    Machine = machine,
                    Cs_Ref = order.Cs_Ref ?? "",
                    Mas_No = order.Mas_No ?? "", // 假設揀貨單號存在於 Our_Ref 欄位
                    InvoiceNo = order.Cross_Border == "跨境"
                        ? "蝦皮開立(跨境)"
                        : ((order.Status == "全部出貨" || order.Status == "部份出貨")
                            && string.IsNullOrWhiteSpace(order.InvoiceNos)
                            ? "僅明細聯(零元)"
                            : (order.InvoiceNos ?? "")),
                    CheckQuantity = checkQuantity,
                    CheckedQuantity = checkedQuantity,
                    PickingStatus = order.Status ?? "",
                    ExceptionReason = exceptionReason,
                    CreatedTime = order.CreatedTime,
                    Acc_Code = order.Acc_Code,
                    Acc_Name = order.Acc_Name,
                    Our_Ref = order.Our_Ref,
                    Transpot = order.Transpot,
                    UpdatedBy = !string.IsNullOrEmpty(order.UpdatedBy) && userAccountDict.ContainsKey(order.UpdatedBy) 
                        ? userAccountDict[order.UpdatedBy] 
                        : order.UpdatedBy
                });
            }

            return viewModels;
        }

        private void btnView_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.DataContext is OrderMViewModel_Query order)
            {
                // 開啟出貨稽核明細視窗，傳入揀貨單號
                var viewPage = new ShippingAuditQueryViewWindow(order.Mas_No);
                viewPage.ShowDialog();
            }
        }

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

    // 用於 DataGrid 顯示的 ViewModel
    public class OrderMViewModel_Query
    {
        public string Machine { get; set; }
        public string Cs_Ref { get; set; }
        public string Mas_No { get; set; }
        public string InvoiceNo { get; set; }
        public int CheckQuantity { get; set; }
        public int CheckedQuantity { get; set; }
        public string PickingStatus { get; set; }
        public string ExceptionReason { get; set; }
        public int Id { get; set; } // 用於識別原始資料

        public DateTime? CreatedTime { get; set; }
        public string Acc_Code { get; set; }
        public string Acc_Name { get; set; }
        public string Our_Ref { get; set; }
        public string Transpot { get; set; }
        public string UpdatedBy { get; set; }
    }
} 