using System.Windows;
using System.Windows.Controls;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using System.Collections.ObjectModel;
using System.ComponentModel;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess;
using PrintInvoiceNungHsueh.ShippingAudit.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Report
{
    /// <summary>
    /// 訂單統計數據模型
    /// </summary>
    public class OrderStatisticsItem : INotifyPropertyChanged
    {
        private string _orderType;
        private int _count;

        public string OrderType
        {
            get => _orderType;
            set
            {
                _orderType = value;
                OnPropertyChanged(nameof(OrderType));
            }
        }

        public int Count
        {
            get => _count;
            set
            {
                _count = value;
                OnPropertyChanged(nameof(Count));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// 訂單備註統計數據模型
    /// </summary>
    public class OrderRemarkStatisticsItem : INotifyPropertyChanged
    {
        private string _orderRemark;
        private string _count;

        public string OrderRemark
        {
            get => _orderRemark;
            set
            {
                _orderRemark = value;
                OnPropertyChanged(nameof(OrderRemark));
            }
        }

        public string Count
        {
            get => _count;
            set
            {
                _count = value;
                OnPropertyChanged(nameof(Count));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// AccountingDailyReport1Page.xaml 的互動邏輯
    /// </summary>
    public partial class AccountingDailyReport1Page : Page
    {
        public ObservableCollection<OrderStatisticsItem> OrderStatisticsItems { get; set; }
        public ObservableCollection<OrderRemarkStatisticsItem> OrderRemarkStatisticsItems { get; set; }
        private bool _isSearchCollapsed = false;

        public AccountingDailyReport1Page()
        {
            InitializeComponent();
            DataContext = this;
            
            OrderStatisticsItems = new ObservableCollection<OrderStatisticsItem>();
            OrderRemarkStatisticsItems = new ObservableCollection<OrderRemarkStatisticsItem>();
            
            // 設定單據匯入日期預設為系統日期
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;
            
            // 初始化時間選擇器
            InitializeTimeComboBoxes();
            
            // 為 DataGrid 添加右鍵複製功能
            DataGridCopyUtility.AddCopyContextMenu(dgOrderStatistics);
            DataGridCopyUtility.AddCopyContextMenu(dgOrderRemarkStatistics);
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

        private void ToggleSearch_Click(object sender, RoutedEventArgs e)
        {
            _isSearchCollapsed = !_isSearchCollapsed;
            
            if (_isSearchCollapsed)
            {
                // 折叠：设置Grid高度为0
                var parentGrid = searchContentBorder.Parent as Grid;
                if (parentGrid != null)
                {
                    var rowDefinition = parentGrid.RowDefinitions[1];
                    rowDefinition.Height = new GridLength(0);
                }
                // 更改按钮图标为下缩图标
                btnToggleSearch.Content = " - 展開";
            }
            else
            {
                // 展开：设置Grid高度为Auto
                var parentGrid = searchContentBorder.Parent as Grid;
                if (parentGrid != null)
                {
                    var rowDefinition = parentGrid.RowDefinitions[1];
                    rowDefinition.Height = GridLength.Auto;
                }
                // 更改按钮图标为上缩图标
                btnToggleSearch.Content = " - 收合";
            }
        }

        private async void QueryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadingService.ShowGlobalLoading("資料查詢中...");
                // 添加測試延遲，確保 loading 動畫有時間顯示

                // 模擬異步操作
                await Task.Delay(1000);

                // 載入訂單統計數據
                await LoadOrderStatistics();

                // 載入訂單備註統計數據
                await LoadOrderRemarkStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢失敗: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally {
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

            OrderStatisticsItems.Clear();
            OrderRemarkStatisticsItems.Clear();
        }

        private async Task LoadOrderStatistics()
        {
            try
            {
                // 檢查日期是否已選擇
                if (!dpStartDate.SelectedDate.HasValue || !dpEndDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇開始日期和結束日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 檢查時間是否已選擇
                if (cbStartHour.SelectedItem == null || cbStartMinute.SelectedItem == null ||
                    cbEndHour.SelectedItem == null || cbEndMinute.SelectedItem == null)
                {
                    MessageBox.Show("請選擇開始和結束時間", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 組合日期和時間
                DateTime startDateTime = dpStartDate.SelectedDate.Value
                    .AddHours(int.Parse(cbStartHour.SelectedItem.ToString()))
                    .AddMinutes(int.Parse(cbStartMinute.SelectedItem.ToString()));
                
                DateTime endDateTime = dpEndDate.SelectedDate.Value
                    .AddHours(int.Parse(cbEndHour.SelectedItem.ToString()))
                    .AddMinutes(int.Parse(cbEndMinute.SelectedItem.ToString()));

                // 檢查日期範圍是否合理
                if (startDateTime > endDateTime)
                {
                    MessageBox.Show("開始日期時間不能大於結束日期時間", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 建立 OrderMService 實例
                using (var context = new ShippingAuditContext())
                {
                    var orderMService = new OrderMService(context);

                    // 呼叫 OrderMService.GetOrderStatisticsByDateRangeAsync
                    var statisticsData = await orderMService.GetOrderStatisticsByDateRangeAsync(
                        startDateTime, 
                        endDateTime);

                    // 清除現有資料
                    OrderStatisticsItems.Clear();

                    // 使用反射取得匿名物件的屬性值
                    var properties = statisticsData.GetType().GetProperties();
                    foreach (var property in properties)
                    {
                        var orderType = property.Name;
                        var count = (int)property.GetValue(statisticsData);

                        OrderStatisticsItems.Add(new OrderStatisticsItem 
                        { 
                            OrderType = orderType, 
                            Count = count 
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入訂單統計資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadOrderRemarkStatistics()
        {
            try
            {
                // 檢查日期是否已選擇
                if (!dpStartDate.SelectedDate.HasValue || !dpEndDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇開始日期和結束日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 檢查時間是否已選擇
                if (cbStartHour.SelectedItem == null || cbStartMinute.SelectedItem == null ||
                    cbEndHour.SelectedItem == null || cbEndMinute.SelectedItem == null)
                {
                    MessageBox.Show("請選擇開始和結束時間", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 組合日期和時間
                DateTime startDateTime = dpStartDate.SelectedDate.Value
                    .AddHours(int.Parse(cbStartHour.SelectedItem.ToString()))
                    .AddMinutes(int.Parse(cbStartMinute.SelectedItem.ToString()));
                
                DateTime endDateTime = dpEndDate.SelectedDate.Value
                    .AddHours(int.Parse(cbEndHour.SelectedItem.ToString()))
                    .AddMinutes(int.Parse(cbEndMinute.SelectedItem.ToString()));

                // 檢查日期範圍是否合理
                if (startDateTime > endDateTime)
                {
                    MessageBox.Show("開始日期時間不能大於結束日期時間", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 建立 OrderMService 實例
                using (var context = new ShippingAuditContext())
                {
                    var orderMService = new OrderMService(context);

                    // 呼叫 OrderMService.GetTransportStatisticsByDateRangeAsync
                    var transportStatisticsData = await orderMService.GetTransportStatisticsByDateRangeAsync(
                        startDateTime, 
                        endDateTime);

                    // 清除現有資料
                    OrderRemarkStatisticsItems.Clear();

                    // 將運輸統計資料轉換為 OrderRemarkStatisticsItem 並加入集合
                    foreach (var item in transportStatisticsData)
                    {
                        OrderRemarkStatisticsItems.Add(new OrderRemarkStatisticsItem 
                        { 
                            OrderRemark = item.Transpot, 
                            Count = item.TranspotCount.ToString(),
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入運輸統計資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 