using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using System.Windows;
using System.Windows.Controls;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess;
using PrintInvoiceNungHsueh.ShippingAudit.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Report
{
    /// <summary>
    /// AccountingDailyReport2Page.xaml 的互動邏輯
    /// </summary>
    public partial class AccountingDailyReport2Page : Page
    {
        private bool _isSearchAreaCollapsed = false;

        public AccountingDailyReport2Page()
        {
            InitializeComponent();
            
            // 設定單據匯入日期預設為系統日期
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;
            
            // 初始化時間選擇器
            InitializeTimeComboBoxes();
        }

        /// <summary>
        /// 初始化時間選擇器
        /// </summary>
        private void InitializeTimeComboBoxes()
        {
            // 初始化小時選擇器 (00-23)
            for (int i = 0; i <= 23; i++)
            {
                string hour = i.ToString("00");
                cbStartHour.Items.Add(hour);
                cbEndHour.Items.Add(hour);
            }
            
            // 初始化分鐘選擇器 (00-59)
            for (int i = 0; i <= 59; i++)
            {
                string minute = i.ToString("00");
                cbStartMinute.Items.Add(minute);
                cbEndMinute.Items.Add(minute);
            }
            
            // 設定預設值
            cbStartHour.SelectedItem = "00";  // 時(起) 預設為 00
            cbStartMinute.SelectedItem = "00"; // 分(起) 預設為 00
            cbEndHour.SelectedItem = "23";    // 時(迄) 預設為 23
            cbEndMinute.SelectedItem = "59";  // 分(迄) 預設為 59
        }

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            // 設定單據匯入日期預設為系統日期
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;

            // 設定預設值
            cbStartHour.SelectedItem = "00";  // 時(起) 預設為 00
            cbStartMinute.SelectedItem = "00"; // 分(起) 預設為 00
            cbEndHour.SelectedItem = "23";    // 時(迄) 預設為 23
            cbEndMinute.SelectedItem = "59";  // 分(迄) 預設為 59

            // 清除 DataGrid 內容
            dgResults.ItemsSource = null;
            
            // 清除查詢結果筆數顯示
            txtTotalCount.Text = "查詢總筆數 : 0";
        }

        private async void QueryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證日期輸入
                if (!dpStartDate.SelectedDate.HasValue || !dpEndDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇單據匯入日期範圍", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                LoadingService.ShowGlobalLoading("資料查詢中...");
                // 添加測試延遲，確保 loading 動畫有時間顯示
                await Task.Delay(1000);

                // 取得日期和時間範圍
                DateTime startDate = dpStartDate.SelectedDate.Value;
                DateTime endDate = dpEndDate.SelectedDate.Value;

                // 組合時間
                if (cbStartHour.SelectedItem != null && cbStartMinute.SelectedItem != null)
                {
                    int startHour = int.Parse(cbStartHour.SelectedItem.ToString());
                    int startMinute = int.Parse(cbStartMinute.SelectedItem.ToString());
                    startDate = startDate.AddHours(startHour).AddMinutes(startMinute);
                }

                if (cbEndHour.SelectedItem != null && cbEndMinute.SelectedItem != null)
                {
                    int endHour = int.Parse(cbEndHour.SelectedItem.ToString());
                    int endMinute = int.Parse(cbEndMinute.SelectedItem.ToString());
                    endDate = endDate.AddHours(endHour).AddMinutes(endMinute);
                }

                // 驗證日期範圍
                if (startDate > endDate)
                {
                    MessageBox.Show("開始日期不能大於結束日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 顯示載入中訊息
                btnQuery.IsEnabled = false;
                btnQuery.Content = "查詢中...";

                // 呼叫 OrderMService 取得資料
                using (var context = new ShippingAuditContext())
                {
                    var orderMService = new OrderMService(context);
                    var results = await orderMService.GetOrderDataByDateRangeAsync(startDate, endDate);

                    // 顯示結果
                    dgResults.ItemsSource = results;

                    // 更新查詢結果筆數顯示
                    txtTotalCount.Text = $"查詢總筆數 : {results.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 恢復按鈕狀態
                btnQuery.IsEnabled = true;
                btnQuery.Content = "查詢";

                // 隱藏全域載入動畫
                try
                {
                    LoadingService.HideGlobalLoading();
                }
                catch (Exception ex)
                {
                    // LoadingService.HideGlobalLoading 發生錯誤的處理
                }
            }
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgResults_LoadingRow(object sender, DataGridRowEventArgs e)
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

    }
}
