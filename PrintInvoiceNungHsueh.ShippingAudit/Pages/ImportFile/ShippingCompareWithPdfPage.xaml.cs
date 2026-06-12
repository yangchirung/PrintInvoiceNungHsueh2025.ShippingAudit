using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// ShippingCompareWithPdfPage.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingCompareWithPdfPage : Page
    {
        private bool _isSearchAreaCollapsed = false;

        public ShippingCompareWithPdfPage()
        {
            InitializeComponent();
            InitializeSearchConditions();
        }

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 初始化搜尋條件
        /// </summary>
        private void InitializeSearchConditions()
        {
            // 設定揀貨單匯入日期預設為系統日期
            dpImportDate.SelectedDate = DateTime.Today;
            
            // 設定託運單拆解日期預設為系統日期
            dpSplitDate.SelectedDate = DateTime.Today;
            
            // 初始化通路 ComboBox
            var transportChannels = new List<KeyValuePair<Enums.TranspotChannel?, string>>();
            
            // 增加空白選項
            transportChannels.Add(new KeyValuePair<Enums.TranspotChannel?, string>(null, ""));
            
            foreach (Enums.TranspotChannel channel in Enum.GetValues(typeof(Enums.TranspotChannel)))
            {
                //// 排除「賣家宅配」選項
                //if (channel != Enums.TranspotChannel.賣家宅配)
                //{
                //    transportChannels.Add(new KeyValuePair<Enums.TranspotChannel?, string>(channel, channel.ToString()));
                //}
                transportChannels.Add(new KeyValuePair<Enums.TranspotChannel?, string>(channel, channel.ToString()));
            }
            
            cboTranspotChannel.ItemsSource = transportChannels;
            cboTranspotChannel.SelectedIndex = 0; // 預設選擇空白選項
            
            // 初始化訂單號碼欄位
            txtCs_Ref.Text = string.Empty;
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 重置揀貨單匯入日期為系統日期
                dpImportDate.SelectedDate = DateTime.Today;
                
                // 重置託運單拆解日期為系統日期
                dpSplitDate.SelectedDate = DateTime.Today;
                
                // 清除通路選擇
                cboTranspotChannel.SelectedIndex = 0;
                
                // 清除訂單號碼欄位
                txtCs_Ref.Text = string.Empty;
                
                // 清除 DataGrid 資料列
                dgSplitPdfStatistics.ItemsSource = null;
                
                // 重置統計資訊顯示
                txtTotalCount.Text = "總筆數: 0";
                txtSuccessCount.Text = "成功筆數: 0";
                txtFailureCount.Text = "失敗筆數: 0";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除條件時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證輸入條件
                if (!dpImportDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇揀貨單匯入日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!dpSplitDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇託運單拆解日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 取得查詢條件
                var importDate = dpImportDate.SelectedDate.Value;
                var splitDate = dpSplitDate.SelectedDate.Value;
                string transpotChannel = null;
                string cs_ref = txtCs_Ref.Text.Trim();

                // 如果選擇了通路，則取得通路值
                if (cboTranspotChannel.SelectedItem is KeyValuePair<Enums.TranspotChannel?, string> selectedChannel && selectedChannel.Key.HasValue)
                {
                    transpotChannel = selectedChannel.Key.Value.ToString();
                }

                // 顯示載入狀態
                btnQuery.IsEnabled = false;
                btnQuery.Content = "查詢中...";

                // 呼叫服務取得統計資料
                var splitPdfService = new SplitPdfService();
                var statistics = await splitPdfService.GetShippingAuditStatisticsAsync(splitDate, importDate, transpotChannel, cs_ref);

                // 將結果綁定到 DataGrid
                dgSplitPdfStatistics.ItemsSource = statistics;

                // 更新統計資訊顯示
                var totalCount = statistics.Sum(x => x.TotalCount);
                var successCount = statistics.Sum(x => x.SuccessCount);
                var failureCount = statistics.Sum(x => x.FailureCount);

                txtTotalCount.Text = $"總筆數: {totalCount}";
                txtSuccessCount.Text = $"成功筆數: {successCount}";
                txtFailureCount.Text = $"失敗筆數: {failureCount}";

                // 顯示查詢結果訊息
                //if (statistics.Count == 0)
                //{
                //    MessageBox.Show("查無符合條件的資料", "查詢結果", MessageBoxButton.OK, MessageBoxImage.Information);
                //}
                //else
                //{
                //    MessageBox.Show($"查詢完成，共找到 {statistics.Count} 筆統計資料", "查詢結果", MessageBoxButton.OK, MessageBoxImage.Information);
                //}
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 恢復按鈕狀態
                btnQuery.IsEnabled = true;
                btnQuery.Content = "查詢並比對";
            }
        }

        private void btnView_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得按鈕所在的 DataGridRow
                var button = sender as Button;
                var dataGridRow = FindAncestor<DataGridRow>(button);
                
                if (dataGridRow != null)
                {
                    // 取得該行的資料
                    var item = dataGridRow.DataContext;
                    
                    // 檢查資料型別是否為 ShippingAuditStatisticsResult
                    if (item is ShippingAuditStatisticsResult statisticsResult)
                    {
                        // 開啟 ShippingCompareWithPdfByChannelWindow 並傳入參數
                        var detailWindow = new ShippingCompareWithPdfByChannelWindow(
                            statisticsResult.SplitDate,    // 託運單拆解日期
                            statisticsResult.ImportDate,   // 揀貨單匯入日期
                            statisticsResult.TranspotChannel, // 通路
                            txtCs_Ref.Text.Trim()
                        );
                        
                        detailWindow.ShowDialog();
                    }
                    else
                    {
                        MessageBox.Show("無法取得資料列資訊", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"檢視詳細時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// DataGrid LoadingRow 事件處理器
        /// </summary>
        private void DgSplitPdfStatistics_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設定行號
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 右鍵選單「複製」：複製目前儲存格的文字（若有反白則優先複製選取文字）
        /// </summary>
        private void CopyCellContent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is MenuItem menuItem &&
                    menuItem.Parent is ContextMenu contextMenu &&
                    contextMenu.PlacementTarget is DataGridCell cell)
                {
                    string? textToCopy = null;

                    if (cell.Content is TextBox textBox)
                    {
                        // 若有選取文字，優先複製選取範圍；否則複製整個欄位內容
                        textToCopy = string.IsNullOrEmpty(textBox.SelectedText)
                            ? textBox.Text
                            : textBox.SelectedText;
                    }
                    else if (cell.Content is TextBlock textBlock)
                    {
                        textToCopy = textBlock.Text;
                    }
                    else if (cell.Content != null)
                    {
                        textToCopy = cell.Content.ToString();
                    }

                    if (!string.IsNullOrEmpty(textToCopy))
                    {
                        Clipboard.SetText(textToCopy);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"複製內容時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 尋找父級控制項
        /// </summary>
        private T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            do
            {
                if (current is T ancestor)
                {
                    return ancestor;
                }
                current = VisualTreeHelper.GetParent(current);
            }
            while (current != null);
            return null;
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
