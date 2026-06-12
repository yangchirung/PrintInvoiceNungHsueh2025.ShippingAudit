using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.BusinessComponent.Services;
using System.ComponentModel;
using FeedbackCsvRow = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.FeedbackCsvRow;
using Microsoft.Win32;
using System.IO;
using PrintInvoice.Core;
using System.Windows.Media;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Shipping
{
    /// <summary>
    /// FeedbackCsvRow 的包裝類別，用於 DataGrid 顯示，包含勾選功能
    /// </summary>
    public class FeedbackCsvRowWrapper : INotifyPropertyChanged
    {
        private bool _isSelected;
        private FeedbackCsvRow _data;

        public FeedbackCsvRowWrapper(FeedbackCsvRow data)
        {
            _data = data;
            _isSelected = true; // 預設為勾選
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public FeedbackCsvRow Data => _data;

        // 將 FeedbackCsvRow 的所有屬性暴露出來
        public string Mas_date => _data.Mas_date;
        public string Mas_no => _data.Mas_no;
        public string Acc_code => _data.Acc_code;
        public string Acc_name => _data.Acc_name;
        public string Cs_ref => _data.Cs_ref;
        public string Our_ref => _data.Our_ref;
        public string Transpot => _data.Transpot;
        public string Tax_ref => _data.Tax_ref;
        public string Mas_remark => _data.Mas_remark;
        public string Stk_c => _data.Stk_c;
        public string Stk_name => _data.Stk_name;
        public string Net_price => _data.Net_price;
        public string Stk_qty => _data.Stk_qty;
        public string Tax_code => _data.Tax_code;
        public string Item_pk_no => _data.Item_pk_no;
        public string Item_remark => _data.Item_remark;
        public string Status_flg
        {
            get
            {
                // 將狀態值轉換為中文顯示
                switch (_data.Status_flg)
                {
                    case "FinishPart":
                        return "部份出貨";
                    case "FinishAll":
                        return "全部出貨";
                    case "Deleted":
                        return "已刪單";
                    case "AbnormalSend":
                        return "異常處理送出";
                    default:
                        return "未出貨";
                }
            }
        }
        public string Inv_date => _data.Inv_date;
        public string Inv_no => _data.Inv_no;
        public string Inv_amt => _data.Inv_amt;
        public string Ab_reason => _data.Ab_reason;
        public string Station_code => _data.Station_code;
        public string User_name => _data.User_name;
        public string Act_qty => _data.Act_qty;

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// ErpFeedBackQueryPage.xaml 的互動邏輯
    /// </summary>
    public partial class ErpFeedBackQueryPage : Page, INotifyPropertyChanged
    {
        private MachineService _machineService;
        private OrderMService _orderMService;
        private List<FeedbackCsvRowWrapper> _queryResults;
        private bool _isSearchAreaCollapsed = false;



        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ErpFeedBackQueryPage()
        {
            InitializeComponent();
            
            InitializeServices();
            LoadInitialData();
        }

        private void InitializeServices()
        {
            _machineService = new MachineService();
            _orderMService = new OrderMService();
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
                var statusOptions = new List<string> { "", "部份出貨", "全部出貨", "已刪單" };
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

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        private async void btnQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入中訊息
                txtTotalCount.Text = "查詢中...";
                dgQueryResults.ItemsSource = null;

                // 取得查詢條件
                var machineNo = cboMachine.SelectedItem as Machine;
                var machineNoStr = machineNo?.MachineNo ?? "";
                var orderStatus = cboOrderStatus.SelectedItem?.ToString() ?? "";
                var orderNo = txtOrderNo.Text?.Trim() ?? "";
                var pickingNo = txtPickingNo.Text?.Trim() ?? "";
                var invoiceNo = txtInvoiceNo.Text?.Trim() ?? "";
                var stkC = txtStk_C.Text?.Trim() ?? "";
                var startDate = dpStartDate.SelectedDate;
                var endDate = dpEndDate.SelectedDate;

                // 呼叫 OrderMService.GetOrderDetailsByQueryCriteriaAsync
                var feedbackCsvRows = await _orderMService.GetOrderDetailsForFeedBackByQueryCriteriaAsync(
                    machineNoStr, orderStatus, orderNo, pickingNo, invoiceNo, stkC, startDate, endDate);

                // 轉換為包裝類別
                _queryResults = feedbackCsvRows.Select(row => new FeedbackCsvRowWrapper(row)).ToList();

                // 更新 DataGrid
                dgQueryResults.ItemsSource = _queryResults;

                // 更新總筆數
                txtTotalCount.Text = $"查詢總筆數 : {_queryResults.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                txtTotalCount.Text = "查詢總筆數 : 0";
            }
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            // 清除查詢條件
            cboMachine.SelectedIndex = 0;
            cboOrderStatus.SelectedIndex = 0;
            txtOrderNo.Text = "";
            txtPickingNo.Text = "";
            txtInvoiceNo.Text = "";
            txtStk_C.Text = "";
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;

            // 清除查詢結果
            ClearQueryResults();
            txtTotalCount.Text = "查詢總筆數 : 0";
        }

        private async void btnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. 檢查是否有查詢結果
                if (_queryResults == null || _queryResults.Count == 0)
                {
                    MessageBox.Show("沒有資料可以匯出，請先執行查詢", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 2. 篩選有勾選的資料
                var selectedData = _queryResults.Where(wrapper => wrapper.IsSelected).ToList();
                
                if (selectedData.Count == 0)
                {
                    MessageBox.Show("沒有勾選任何資料，請至少勾選一筆資料進行匯出", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 3. 跳出檔案存檔視窗
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Title = "選擇匯出檔案位置";
                saveFileDialog.Filter = "CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*";
                saveFileDialog.FilterIndex = 1; // 預設選擇 CSV 格式
                saveFileDialog.DefaultExt = "csv";

                // 設定預設檔名
                string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                saveFileDialog.FileName = $"ERP回饋資料_{timestamp}.csv";

                if (saveFileDialog.ShowDialog() == true)
                {
                    string exportFilePath = saveFileDialog.FileName;
                    
                    // 4. 匯出為 CSV 格式
                    await ExportToCsv(selectedData, exportFilePath);
                    
                    MessageBox.Show($"檔案匯出成功！\n匯出路徑：{exportFilePath}\n匯出筆數：{selectedData.Count}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"匯出檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 匯出資料到 CSV 檔案
        /// </summary>
        /// <param name="selectedData">選中的資料</param>
        /// <param name="filePath">匯出檔案路徑</param>
        private async Task ExportToCsv(List<FeedbackCsvRowWrapper> selectedData, string filePath)
        {
            try
            {
                // 取出 UserAccount 的所有資料備用
                var userAccountService = new UserAccountService();
                var allUserAccounts = await userAccountService.GetAllUserAccountsAsync();
                
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入 CSV 標題行 (依照 FeedbackCsvRow 格式)
                    writer.WriteLine("Mas_date,Mas_no,Acc_code,Acc_name,Cs_ref,Our_ref,Transpot,Tax_ref,Mas_remark,Stk_c,Stk_name,Net_price,Stk_qty,Tax_code,Item_pk_no,Item_remark,Status_flg,Inv_date,Inv_no,Inv_amt,Ab_reason,Station_code,User_name,Act_qty");

                    // 寫入資料行
                    foreach (var wrapper in selectedData)
                    {
                        var data = wrapper.Data;
                        
                        var tax_code = data.Tax_code;
                        //if (tax_code == "0")
                        //{
                        //    tax_code = "OUTTAX1";
                        //}
                        //else if (tax_code == "5")
                        //{
                        //    tax_code = "OUTTAX2";
                        //}
                        if (tax_code == "1")
                        {
                            tax_code = "OUTTAX1";
                        }
                        else if (tax_code == "3")
                        {
                            tax_code = "OUTTAX2";
                        }

                        var status_flag = data.Status_flg;
                        if (status_flag == Enums.OrderStatus.FinishAll.ToString())
                        {
                            status_flag = "P";
                        }
                        else if (status_flag == Enums.OrderStatus.FinishPart.ToString())
                        {
                            status_flag = "M";
                        }
                        else if (status_flag == Enums.OrderStatus.Deleted.ToString())
                        {
                            status_flag = "C";
                        }
                        
                        // 利用 username 取出帳號的名稱
                        var userAccount = allUserAccounts.FirstOrDefault(u => u.Account == data.User_name);
                        var displayUserName = userAccount?.AccountName ?? data.User_name;

                        string line = string.Join(",",
                            EscapeCsvField(data.Mas_date),
                            EscapeCsvField(data.Mas_no),
                            EscapeCsvField(data.Acc_code),
                            EscapeCsvField(data.Acc_name),
                            EscapeCsvField(data.Cs_ref),
                            EscapeCsvField(data.Our_ref),
                            EscapeCsvField(data.Transpot),
                            EscapeCsvField(data.Tax_ref),
                            EscapeCsvField(data.Mas_remark),
                            EscapeCsvField(data.Stk_c),
                            EscapeCsvField(data.Stk_name),
                            EscapeCsvField(data.Net_price),
                            EscapeCsvField(data.Stk_qty),
                            EscapeCsvField(tax_code),
                            EscapeCsvField(data.Item_pk_no),
                            EscapeCsvField(data.Item_remark),
                            EscapeCsvField(status_flag),
                            EscapeCsvField(data.Inv_date),
                            EscapeCsvField(data.Inv_no),
                            EscapeCsvField(data.Inv_amt),
                            EscapeCsvField(data.Ab_reason),
                            EscapeCsvField(data.Station_code),
                            EscapeCsvField(displayUserName),
                            EscapeCsvField(data.Act_qty)
                        );
                        writer.WriteLine(line);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"匯出 CSV 檔案失敗：{ex.Message}", ex);
            }
        }

        /// <summary>
        /// 轉義 CSV 欄位值，處理包含逗號、引號或換行的內容
        /// </summary>
        /// <param name="field">要轉義的欄位值</param>
        /// <returns>轉義後的欄位值</returns>
        private string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
            {
                return "";
            }

            // 如果欄位包含逗號、引號或換行符，需要用引號包圍
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                // 將欄位中的引號替換為兩個引號
                field = field.Replace("\"", "\"\"");
                // 用引號包圍整個欄位
                return $"\"{field}\"";
            }

            return field;
        }

        private void dgQueryResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // 處理 DataGrid 選擇變更事件
            // 可以在這裡添加選擇變更時的邏輯
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgQueryResults_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }











        /// <summary>
        /// 清除查詢結果
        /// </summary>
        private void ClearQueryResults()
        {
            // 清除查詢結果
            _queryResults = null;
            dgQueryResults.ItemsSource = null;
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
}
