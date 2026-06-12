using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PrintInvoice.BusinessComponent.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// PdfStatisticsByOriginalFileWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PdfStatisticsByOriginalFileWindow : Window
    {
        private readonly DateTime? _splitDate;
        private readonly string _channel;
        private readonly string _originalFileName;
        private readonly string _cs_ref;
        private readonly SplitPdfService _splitPdfService;

        public PdfStatisticsByOriginalFileWindow()
        {
            InitializeComponent();
            _splitPdfService = new SplitPdfService();
            InitializeStatisticsDisplay();
        }

        public PdfStatisticsByOriginalFileWindow(DateTime? splitDate, string channel, string originalFileName, string cs_ref) : this()
        {
            _splitDate = splitDate;
            _channel = channel;
            _originalFileName = originalFileName;
            _cs_ref = cs_ref;

            // 顯示於標題或初始化畫面資訊
            this.Title = $"原始檔名：{_originalFileName} / 通路：{(_channel ?? "全部")} / 拆解日期：{(_splitDate?.ToString("yyyy-MM-dd") ?? "未指定")}";
            
            InitializeDisplay();
            LoadDataAsync();
        }

        private void InitializeDisplay()
        {
            // 第一行：通路 / 拆解日期
            var channel = _channel ?? "全部";
            var dateText = _splitDate?.ToString("yyyy-MM-dd") ?? "未指定";
            txtChannelAndDate.Text = $"{channel} / {dateText}";

            // 第二行：原始檔名
            txtOriginalFileName.Text = _originalFileName ?? "未指定";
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
                if (_splitDate.HasValue && !string.IsNullOrEmpty(_channel) && !string.IsNullOrEmpty(_originalFileName))
                {
                    // 呼叫 SplitPdfService.GetSplitPdfStatistics_2Async 方法
                    var detailResults = await _splitPdfService.GetSplitPdfStatistics_2Async(_splitDate.Value, _channel, _originalFileName, _cs_ref);
                    
                    // 將詳細資料繫結到 DataGrid
                    dgSplitPdfStatistics.ItemsSource = detailResults;

                    // 計算加總值並更新統計資訊顯示
                    int totalCount = detailResults.Count;
                    int successCount = detailResults.Count(s => s.Result == "Y");
                    int failureCount = detailResults.Count(s => s.Result == "N");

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
                        
                        // 檢查資料是否為 SplitPdfDetailResult 類型
                        if (data is PrintInvoice.BusinessComponent.Services.SplitPdfDetailResult detailResult)
                        {
                            // 開啟 PdfSplitFileEditWindow 並傳入5個欄位
                            var editWindow = new PdfSplitFileEditWindow(
                                detailResult.Id,                    //Id
                                detailResult.TranspotChannel,      // 通路
                                detailResult.SplitDate,             // 拆解日期
                                detailResult.OriginalFileName,      // 原始檔名
                                detailResult.SplitFileName,         // 拆解後的檔名
                                detailResult.FilePath,              // 拆解後檔名的路徑
                                detailResult.Cs_Ref                 // 訂單號碼
                            );
                            
                            editWindow.Owner = this;
                            editWindow.ShowDialog();
                            LoadDataAsync();
                        }
                        else
                        {
                            MessageBox.Show("無法取得資料行資訊", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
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

        /// <summary>
        /// 複製儲存格內容（支援選取文字或整格文字）
        /// </summary>
        private void CopyCellContent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var menuItem = sender as MenuItem;
                if (menuItem != null)
                {
                    var contextMenu = menuItem.Parent as ContextMenu;
                    if (contextMenu != null)
                    {
                        var cell = contextMenu.PlacementTarget as DataGridCell;
                        if (cell != null)
                        {
                            string textToCopy = string.Empty;

                            // 先找儲存格裡的 TextBox
                            var textBox = FindVisualChild<TextBox>(cell);
                            if (textBox != null)
                            {
                                textToCopy = textBox.SelectedText;
                                if (string.IsNullOrEmpty(textToCopy))
                                {
                                    textToCopy = textBox.Text;
                                }
                            }
                            else
                            {
                                // 若沒有 TextBox，改從 ContentPresenter 取得內容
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

    /// <summary>
    /// Result 顯示轉換器
    /// </summary>
    public class ResultDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string result)
            {
                if (result == "Y")
                {
                    // 返回勾勾圖檔
                    var image = new Image
                    {
                        Source = new BitmapImage(new Uri("/Utils/Images/Subtract.png", UriKind.Relative)),
                        Width = 34,
                        Height = 34,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Stretch = Stretch.Fill
                    };
                    return image;
                }
                else if (result == "N")
                {
                    // 返回失敗文字
                    var textBlock = new TextBlock
                    {
                        Text = "失敗",
                        FontSize = 14,
                        FontFamily = new FontFamily("Noto Sans TC"),
                        Foreground = Brushes.Red,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    return textBlock;
                }
            }
            
            // 預設返回原始值
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
