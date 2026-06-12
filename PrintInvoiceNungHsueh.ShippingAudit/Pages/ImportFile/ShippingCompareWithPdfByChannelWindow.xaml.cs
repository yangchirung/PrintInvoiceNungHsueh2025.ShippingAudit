using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{

    /// <summary>
    /// ShippingCompareWithPdfByChannelWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingCompareWithPdfByChannelWindow : Window
    {
        private readonly DateTime _splitDate;
        private readonly DateTime _importDate;
        private readonly string _transpotChannel;
        private readonly string _cs_ref;
        private readonly SplitPdfService _splitPdfService;

        public ShippingCompareWithPdfByChannelWindow(DateTime splitDate, DateTime importDate, string transpotChannel, string cs_ref)
        {
            InitializeComponent();
            _splitDate = splitDate;
            _importDate = importDate;
            _transpotChannel = transpotChannel;
            _cs_ref = cs_ref;
            _splitPdfService = new SplitPdfService();

            // 設定標題顯示通路、匯入日期和拆解日期（已改為 TextBox，使用 Text 屬性）
            lblChannel.Text = $"{_transpotChannel}";
            lblImportDate.Text = $"{_importDate:yyyy-MM-dd}";
            lblSplitDate.Text = $"{_splitDate:yyyy-MM-dd}";

            // 註冊 Window_Loaded 事件
            this.Loaded += Window_Loaded;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入狀態
                txtTotalCount.Text = "載入中...";
                txtSuccessCount.Text = "";
                txtFailureCount.Text = "";

                // 調用服務取得資料
                var result = await _splitPdfService.GetShippingAuditDetailAsync(_splitDate, _importDate, _transpotChannel, _cs_ref);

                // 將結果綁定到 DataGrid
                dgSplitPdfStatistics.ItemsSource = result;

                // 更新統計資訊
                var totalCount = result.Count;
                var successCount = result.Count(x => x.SuccessCount > 0);
                var failureCount = result.Count(x => x.FailureCount > 0);

                txtTotalCount.Text = $"總筆數: {totalCount}";
                txtSuccessCount.Text = $"成功筆數: {successCount}";
                txtFailureCount.Text = $"失敗筆數: {failureCount}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                
                // 重置統計資訊
                txtTotalCount.Text = "總筆數: 0";
                txtSuccessCount.Text = "成功筆數: 0";
                txtFailureCount.Text = "失敗筆數: 0";
            }
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// DataGrid LoadingRow 事件處理器
        /// </summary>
        private void DgSplitPdfStatistics_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設定行號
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
                            // 將資料轉換為 ShippingAuditDetailResult 型別
                            if (data is ShippingAuditDetailResult detailResult)
                            {
                                // 開啟 PdfSplitFileViewWindow 並傳入3個參數
                                var pdfViewWindow = new PdfSplitFileViewWindow(
                                    detailResult.SplitFileName,  // splitFileName
                                    detailResult.FilePath,       // filePath
                                    detailResult.Cs_Ref          // cs_Ref
                                );
                                
                                pdfViewWindow.ShowDialog();
                            }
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
        /// 右鍵功能：複製儲存格內容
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

                            // 優先從儲存格中的 TextBox 取得文字（可支援反白選取）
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
                                // 若沒有 TextBox，從 ContentPresenter 取出內容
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
        /// 在視覺樹中尋找指定型別的子控制項
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild)
                {
                    return typedChild;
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
