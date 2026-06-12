using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoiceNungHsueh.ShippingAudit.Services;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using System.IO;
using PrintInvoice.Batch;
using PrintInvoice.DataAccess.Models;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// ImportFilePage.xaml 的互動邏輯
    /// </summary>
    public partial class ImportFilePageTmp : Page
    {
        private string selectedFilePath = string.Empty;
        private List<PrintInvoice.Batch.ImportResultItem> importResults = new List<PrintInvoice.Batch.ImportResultItem>();
        private bool _isSearchAreaCollapsed = false;

        public ImportFilePageTmp()
        {
            InitializeComponent();
            
            // 測試：添加一些調試信息
            System.Diagnostics.Debug.WriteLine("ImportFilePage initialized");
            System.Diagnostics.Debug.WriteLine($"txtFilePath AllowDrop: {txtFilePath.AllowDrop}");
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 選擇檔案按鈕點擊事件處理
        /// </summary>
        private void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Title = "選擇要匯入的檔案";
                openFileDialog.Filter = "Excel 檔案 (*.xlsx;*.xls)|*.xlsx;*.xls|CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*";
                openFileDialog.FilterIndex = 2;
                openFileDialog.RestoreDirectory = true;

                if (openFileDialog.ShowDialog() == true)
                {
                    selectedFilePath = openFileDialog.FileName;
                    txtFilePath.Text = selectedFilePath;
                    txtFilePathHidden.Text = selectedFilePath;
                    
                    // 更新檔案資訊
                    UpdateFileInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"選擇檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新檔案資訊顯示
        /// </summary>
        private void UpdateFileInfo()
        {
            try
            {
                if (!string.IsNullOrEmpty(selectedFilePath) && File.Exists(selectedFilePath))
                {
                    FileInfo fileInfo = new FileInfo(selectedFilePath);
                    string fileSize = GetFileSizeString(fileInfo.Length);
                    string lastModified = fileInfo.LastWriteTime.ToString("yyyy/MM/dd HH:mm:ss");
                    
                    txtFileInfo.Text = $"檔案名稱：{fileInfo.Name} | 檔案大小：{fileSize} | 修改時間：{lastModified}";
                }
                else
                {
                    txtFileInfo.Text = "請選擇要匯入的檔案";
                }
            }
            catch (Exception ex)
            {
                txtFileInfo.Text = $"讀取檔案資訊時發生錯誤：{ex.Message}";
            }
        }


        /// <summary>
        /// 將檔案大小轉換為可讀格式
        /// </summary>
        private string GetFileSizeString(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }

        /// <summary>
        /// 匯入按鈕點擊事件處理
        /// </summary>
        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(selectedFilePath))
                {
                    MessageBox.Show("請先選擇要匯入的檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (!File.Exists(selectedFilePath))
                {
                    MessageBox.Show("選擇的檔案不存在", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 顯示全域載入動畫
                try
                {
                    LoadingService.ShowGlobalLoading("揀貨資料匯入中...");
                    // 添加測試延遲，確保 loading 動畫有時間顯示
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    // LoadingService.ShowGlobalLoading 發生錯誤的處理
                }

                // 呼叫 PrintInvoice.Batch.ImportOrderData ImportOrderDataFromFile()
                var importOrderData = new ImportOrderData();
                var (successCount, validationOkCount, validationNgCount, results) = await importOrderData.ImportOrderDataFromFile(selectedFilePath);
                
                // 更新匯出結果顯示 - 按照需求格式顯示
                txtExportResult.Text = $"成功匯入 {successCount} 筆 / 檢核成功 {validationOkCount} 筆 / 檢核失敗 {validationNgCount} 筆";
                
                // 更新 DataGrid 顯示匯入結果 - 檢核失敗的資料列排序在上方
                importResults = results.OrderByDescending(x => x.Status == "錯誤").ThenBy(x => x.RowNumber).ToList();
                dgImportData.ItemsSource = importResults;
                
                if (validationNgCount == 0)
                {
                    txtExportResult.Foreground = new SolidColorBrush(Color.FromRgb(46, 125, 50)); // 綠色
                    //MessageBox.Show("檔案匯入成功！所有資料檢核通過", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    txtExportResult.Foreground = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // 紅色
                    //MessageBox.Show($"檔案匯入完成，但有 {validationNgCount} 筆資料檢核失敗", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                txtExportResult.Text = "匯入失敗";
                txtExportResult.Foreground = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // 紅色
                string err = $"匯入檔案時發生錯誤：{ex.Message}";
                MessageBox.Show(err, "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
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
        /// 清除按鈕點擊事件處理
        /// </summary>
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                selectedFilePath = string.Empty;
                txtFilePath.Text = "請選擇檔案或拖拽 CSV 檔案到此處";
                txtFilePathHidden.Text = string.Empty;
                txtFileInfo.Text = "請選擇要匯入的檔案";
                txtExportResult.Text = ""; // 清除匯出結果顯示
                
                // 清除 DataGrid 資料
                importResults.Clear();
                dgImportData.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 匯出按鈕點擊事件處理
        /// </summary>
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. 檢查 DataGrid 是否有資料
                if (importResults == null || importResults.Count == 0)
                {
                    MessageBox.Show("沒有資料可以匯出，請先匯入檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 2. 跳出檔案選擇視窗
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Title = "選擇匯出檔案位置";
                saveFileDialog.Filter = "CSV 檔案 (*.csv)|*.csv|Excel 檔案 (*.xlsx)|*.xlsx|所有檔案 (*.*)|*.*";
                saveFileDialog.FilterIndex = 1;

                // 3. 預設目錄路徑 = 匯入檔案目錄路徑
                if (!string.IsNullOrEmpty(selectedFilePath))
                {
                    saveFileDialog.InitialDirectory = System.IO.Path.GetDirectoryName(selectedFilePath);
                }

                // 4. 預設檔名 = 匯入檔名 + _匯出結果_ + 系統日期時間 yyyyMMddhhmmss
                string defaultFileName = "";
                if (!string.IsNullOrEmpty(selectedFilePath))
                {
                    string importFileName = System.IO.Path.GetFileNameWithoutExtension(selectedFilePath);
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    defaultFileName = $"{importFileName}_匯出結果_{timestamp}";
                }
                else
                {
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    defaultFileName = $"匯出結果_{timestamp}";
                }

                // 設定預設檔名 (副檔名會在 ShowDialog 後根據實際選擇的檔案類型決定)
                saveFileDialog.FileName = defaultFileName;

                if (saveFileDialog.ShowDialog() == true)
                {
                    string exportFilePath = saveFileDialog.FileName;
                    string fileExtension = System.IO.Path.GetExtension(exportFilePath).ToLower();

                    // 5. 把 DataGrid 上顯示的所有欄位，都匯出到檔案內存檔
                    if (fileExtension == ".csv")
                    {
                        ExportToCsv(exportFilePath);
                    }
                    else if (fileExtension == ".xlsx")
                    {
                        ExportToExcel(exportFilePath);
                    }
                    else
                    {
                        // 預設匯出為 CSV
                        ExportToCsv(exportFilePath);
                    }

                    MessageBox.Show($"檔案匯出成功！\n匯出路徑：{exportFilePath}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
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
        /// <param name="filePath">匯出檔案路徑</param>
        private void ExportToCsv(string filePath)
        {
            try
            {
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入 CSV 標題行
                    writer.WriteLine("序號,檢核狀態,失敗原因,單據日期,揀貨單號,商店編號,商店名稱,蝦皮訂單編號,寄件編號,送貨方式,客戶統一編號,備註,商品條碼,商品名稱,售價,數量,稅率,商品備註");

                    // 寫入資料行
                    foreach (var item in importResults)
                    {
                        string line = string.Join(",",
                            item.RowNumber,
                            EscapeCsvField(item.Status),
                            EscapeCsvField(item.ErrorMessage),
                            EscapeCsvField(item.Mas_Date.ToString()),
                            EscapeCsvField(item.PickingOrderNumber),
                            EscapeCsvField(item.StoreNumber),
                            EscapeCsvField(item.StoreName),
                            EscapeCsvField(item.ShopeeOrderNumber),
                            EscapeCsvField(item.ShippingNumber),
                            EscapeCsvField(item.Transpot),
                            EscapeCsvField(item.Tax_Ref),
                            EscapeCsvField(item.Remarks),
                            EscapeCsvField(item.ProductBarcode),
                            EscapeCsvField(item.ProductName),
                            item.Price?.ToString("N0") ?? "",
                            item.Quantity?.ToString() ?? "",
                            item.TaxRate?.ToString() ?? "",
                            EscapeCsvField(item.Item_Remark)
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
        /// 匯出資料到 Excel 檔案 (使用 CSV 格式，但副檔名為 .xlsx)
        /// </summary>
        /// <param name="filePath">匯出檔案路徑</param>
        private void ExportToExcel(string filePath)
        {
            try
            {
                // 由於沒有 Excel 函式庫，暫時使用 CSV 格式但副檔名為 .xlsx
                // 這樣 Excel 仍然可以開啟，但會以 CSV 格式顯示
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入 CSV 標題行
                    writer.WriteLine("序號,檢核狀態,失敗原因,單據日期,揀貨單號,商店編號,商店名稱,蝦皮訂單編號,寄件編號,送貨方式,客戶統一編號,備註,商品條碼,商品名稱,售價,數量,稅率,商品備註");

                    // 寫入資料行
                    foreach (var item in importResults)
                    {
                        string line = string.Join(",",
                            item.RowNumber,
                            EscapeCsvField(item.Status),
                            EscapeCsvField(item.ErrorMessage),
                            EscapeCsvField(item.Mas_Date.ToString()),
                            EscapeCsvField(item.PickingOrderNumber),
                            EscapeCsvField(item.StoreNumber),
                            EscapeCsvField(item.StoreName),
                            EscapeCsvField(item.ShopeeOrderNumber),
                            EscapeCsvField(item.ShippingNumber),
                            EscapeCsvField(item.Transpot),
                            EscapeCsvField(item.Tax_Ref),
                            EscapeCsvField(item.Remarks),
                            EscapeCsvField(item.ProductBarcode),
                            EscapeCsvField(item.ProductName),
                            item.Price?.ToString("N0") ?? "",
                            item.Quantity?.ToString() ?? "",
                            item.TaxRate?.ToString() ?? "",
                            EscapeCsvField(item.Item_Remark)
                        );
                        writer.WriteLine(line);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"匯出 Excel 檔案失敗：{ex.Message}", ex);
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
                return "";

            // 如果欄位包含逗號、引號或換行，則用引號包圍並轉義內部的引號
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
            {
                return "\"" + field.Replace("\"", "\"\"") + "\"";
            }

            return field;
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgImportData_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 複製儲存格內容（參考 ShippingAuditQueryPage 的作法）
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
        /// 拖拽進入事件處理
        /// </summary>
        private void TxtFilePath_DragEnter(object sender, DragEventArgs e)
        {
            // 檢查是否有資料，如果有資料則禁止拖拽
            if (importResults != null && importResults.Count > 0)
            {
                e.Effects = DragDropEffects.None;
                return;
            }

            // 檢查拖拽的檔案是否為 CSV 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    string filePath = files[0];
                    string extension = System.IO.Path.GetExtension(filePath).ToLower();
                    
                    if (extension == ".csv")
                    {
                        e.Effects = DragDropEffects.Copy;
                        // 設置 Border 的背景色（通過 sender 獲取 Border）
                        if (sender is Border border)
                        {
                            border.Background = new SolidColorBrush(Color.FromRgb(230, 245, 255)); // 淺藍色背景
                        }
                    }
                    else
                    {
                        e.Effects = DragDropEffects.None;
                    }
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        /// <summary>
        /// 拖拽懸停事件處理
        /// </summary>
        private void TxtFilePath_DragOver(object sender, DragEventArgs e)
        {
            // 檢查是否有資料，如果有資料則禁止拖拽
            if (importResults != null && importResults.Count > 0)
            {
                e.Effects = DragDropEffects.None;
                return;
            }

            // 檢查拖拽的檔案是否為 CSV 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    string filePath = files[0];
                    string extension = System.IO.Path.GetExtension(filePath).ToLower();
                    
                    if (extension == ".csv")
                    {
                        e.Effects = DragDropEffects.Copy;
                    }
                    else
                    {
                        e.Effects = DragDropEffects.None;
                    }
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        /// <summary>
        /// 拖拽離開事件處理
        /// </summary>
        private void TxtFilePath_DragLeave(object sender, DragEventArgs e)
        {
            // 恢復原始背景色
            if (sender is Border border)
            {
                border.Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)); // 原始灰色背景
            }
        }

        /// <summary>
        /// 拖拽放下事件處理
        /// </summary>
        private void TxtFilePath_Drop(object sender, DragEventArgs e)
        {
            try
            {
                // 恢復原始背景色
                if (sender is Border border)
                {
                    border.Background = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                }

                // 檢查是否有資料，如果有資料則禁止拖拽
                if (importResults != null && importResults.Count > 0)
                {
                    MessageBox.Show("目前已有資料，無法使用拖拽功能匯入 CSV 檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 檢查拖拽的檔案
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        string filePath = files[0];
                        string extension = System.IO.Path.GetExtension(filePath).ToLower();
                        
                        if (extension == ".csv")
                        {
                            // 設定檔案路徑
                            selectedFilePath = filePath;
                            txtFilePath.Text = selectedFilePath;
                            txtFilePathHidden.Text = selectedFilePath;
                            
                            // 更新檔案資訊
                            UpdateFileInfo();
                        }
                        else
                        {
                            MessageBox.Show("只支援拖拽 CSV 檔案", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"拖拽檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            // 開啟批號刪除視窗
            var viewPage = new ImportFileDeleteWindow();
            viewPage.ShowDialog();
        }
    }
}
