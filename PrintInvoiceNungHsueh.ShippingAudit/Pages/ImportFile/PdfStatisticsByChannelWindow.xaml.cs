using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{

    /// <summary>
    /// PdfStatisticsByChannelWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PdfStatisticsByChannelWindow : Window
    {
        private DateTime? _splitDate;
        private string _channel;
        private string _cs_ref;
        private SplitPdfService _splitPdfService;

        public PdfStatisticsByChannelWindow()
        {
            InitializeComponent();
            _splitPdfService = new SplitPdfService();
            InitializeStatisticsDisplay();
        }

        public PdfStatisticsByChannelWindow(DateTime? splitDate, string channel, string cs_ref) : this()
        {
            _splitDate = splitDate;
            _channel = channel;
            _cs_ref = cs_ref;
            InitializeDisplay();
            LoadDataAsync();
        }

        private void InitializeDisplay()
        {
            // 設定標題顯示格式：通路 / 拆解日期（使用 TextBox 方便複製）
            var channelText = _channel ?? "全部";
            var dateText = _splitDate?.ToString("yyyy-MM-dd") ?? "未指定";
            lblTitle.Text = $"{channelText} / {dateText}";
        }

        /// <summary>
        /// 初始化統計資訊顯示
        /// </summary>
        private void InitializeStatisticsDisplay()
        {
            txtTotalCount.Text = "總筆數: 0";
            txtSuccessCount.Text = "成功筆數: 0";
            txtFailureCount.Text = "失敗筆數: 0";
        }

        private async void LoadDataAsync()
        {
            try
            {
                if (_splitDate.HasValue && !string.IsNullOrEmpty(_channel))
                {
                    // 呼叫 SplitPdfService.GetSplitPdfStatistics_1Async 方法
                    var statistics = await _splitPdfService.GetSplitPdfStatistics_1Async(_splitDate.Value, _channel, _cs_ref);
                    
                    // 將資料繫結到 DataGrid
                    dgSplitPdfStatistics.ItemsSource = statistics;

                    // 計算加總值並更新統計資訊顯示
                    int totalCount = statistics.Sum(s => s.TotalCount);
                    int successCount = statistics.Sum(s => s.SuccessCount);
                    int failureCount = statistics.Sum(s => s.FailureCount);

                    txtTotalCount.Text = $"總筆數: {totalCount}";
                    txtSuccessCount.Text = $"成功筆數: {successCount}";
                    txtFailureCount.Text = $"失敗筆數: {failureCount}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgSplitPdfStatistics_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        private void ViewDetails_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button)
                {
                    // 取得按鈕所在的 DataGridRow
                    var row = FindAncestor<DataGridRow>(button);
                    if (row != null)
                    {
                        // 取得該行的資料
                        var data = row.DataContext;
                        
                        // 這裡可以根據需要實現查看詳情的邏輯
                        // 例如：打開新的視窗顯示詳細資訊
                        if (data != null)
                        {
                            dynamic dynamicData = data;
                            string originalFileName = dynamicData.OriginalFileName?.ToString();

                            // 開啟依原始檔名檢視視窗，並傳入通路、拆解日期、原始檔名
                            var wnd = new PdfStatisticsByOriginalFileWindow(_splitDate, _channel, originalFileName, _cs_ref);
                            wnd.Owner = this;
                            wnd.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                            wnd.ShowDialog();
                            LoadDataAsync();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查看詳情時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 右鍵功能：複製儲存格內容（參考 ShippingAuditQueryPage）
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

        /// <summary>
        /// 尋找父級控制項的輔助方法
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
    }
}
