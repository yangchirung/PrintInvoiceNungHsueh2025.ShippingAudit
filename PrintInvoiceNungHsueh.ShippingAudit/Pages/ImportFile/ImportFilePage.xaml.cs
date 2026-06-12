using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoiceNungHsueh.ShippingAudit.Services;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using System.IO;
using System.Linq;
using PrintInvoice.Batch;
using PrintInvoice.DataAccess.Models;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// 批次匯入結果匯總模型
    /// </summary>
    public class BatchSummaryItem
    {
        public string FileName { get; set; }  // 批號
        public int ValidationOkCount { get; set; }  // 檢核成功筆數
        public int ValidationNgCount { get; set; }  // 檢核失敗筆數
        public int SuccessImportCount { get; set; }  // 成功匯入筆數
        public List<PrintInvoice.Batch.ImportResultItem> DetailResults { get; set; }  // 詳細資料
    }

    /// <summary>
    /// ImportFilePage.xaml 的互動邏輯
    /// </summary>
    public partial class ImportFilePage : Page
    {
        private List<string> selectedFiles = new List<string>();
        private List<PrintInvoice.Batch.ImportResultItem> importResults = new List<PrintInvoice.Batch.ImportResultItem>();
        private List<BatchSummaryItem> batchSummaries = new List<BatchSummaryItem>();
        private bool _isSearchAreaCollapsed = false;

        public ImportFilePage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 選擇檔案按鈕點擊事件處理（支援多選）
        /// </summary>
        private void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Title = "選擇要匯入的 CSV 檔案";
                openFileDialog.Filter = "CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*";
                openFileDialog.FilterIndex = 1;
                openFileDialog.RestoreDirectory = true;
                openFileDialog.Multiselect = true;  // 啟用多選功能

                if (openFileDialog.ShowDialog() == true)
                {
                    AddFiles(openFileDialog.FileNames);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"選擇檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新檔案列表顯示
        /// </summary>
        private void UpdateFileList()
        {
            // 將完整路徑轉換為只顯示檔案名稱
            var fileNames = selectedFiles.Select(f => System.IO.Path.GetFileName(f)).ToList();
            lstFiles.ItemsSource = null;
            lstFiles.ItemsSource = fileNames;
            
            // 更新提示文字
            if (selectedFiles.Count == 0)
            {
                txtFilePath.Text = "請選擇 CSV 檔案或直接拖曳 CSV 檔案到此處";
            }
            else
            {
                txtFilePath.Text = $"已選擇 {selectedFiles.Count} 個 CSV 檔案";
            }
        }

        /// <summary>
        /// 添加檔案到列表
        /// </summary>
        private void AddFiles(string[] files)
        {
            List<string> validFiles = new List<string>();
            List<string> invalidFiles = new List<string>();
            
            foreach (string file in files)
            {
                if (File.Exists(file) && !selectedFiles.Contains(file))
                {
                    string extension = System.IO.Path.GetExtension(file).ToLower();
                    if (extension == ".csv")
                    {
                        selectedFiles.Add(file);
                        validFiles.Add(System.IO.Path.GetFileName(file));
                    }
                    else
                    {
                        invalidFiles.Add(System.IO.Path.GetFileName(file));
                    }
                }
            }
            
            UpdateFileList();
            
            // 顯示驗證結果訊息
            if (invalidFiles.Count > 0)
            {
                string message = $"以下檔案不是 CSV 格式，已忽略：\n{string.Join("\n", invalidFiles)}";
                MessageBox.Show(message, "檔案格式驗證", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// 移除檔案按鈕點擊事件
        /// </summary>
        private void RemoveFileButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string fileName)
            {
                // 根據檔案名稱找到對應的完整路徑並移除
                var fileToRemove = selectedFiles.FirstOrDefault(f => System.IO.Path.GetFileName(f) == fileName);
                if (fileToRemove != null)
                {
                    selectedFiles.Remove(fileToRemove);
                    UpdateFileList();
                }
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
        /// 匯入按鈕點擊事件處理（支援多檔案）
        /// </summary>
        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (selectedFiles == null || selectedFiles.Count == 0)
                {
                    MessageBox.Show("請先選擇要匯入的 CSV 檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 檢查所有檔案是否存在
                var missingFiles = selectedFiles.Where(f => !File.Exists(f)).ToList();
                if (missingFiles.Count > 0)
                {
                    MessageBox.Show($"以下檔案不存在：\n{string.Join("\n", missingFiles.Select(f => System.IO.Path.GetFileName(f)))}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 顯示全域載入動畫
                try
                {
                    LoadingService.ShowGlobalLoading("揀貨資料匯入中...");
                    await Task.Delay(500);
                }
                catch (Exception ex)
                {
                    // LoadingService.ShowGlobalLoading 發生錯誤的處理
                }

                // 處理所有選取的檔案
                int totalSuccessCount = 0;
                int totalValidationOkCount = 0;
                int totalValidationNgCount = 0;
                List<PrintInvoice.Batch.ImportResultItem> allResults = new List<PrintInvoice.Batch.ImportResultItem>();
                Dictionary<string, BatchSummaryItem> batchSummaryDict = new Dictionary<string, BatchSummaryItem>();

                var importOrderData = new ImportOrderData();
                
                foreach (string filePath in selectedFiles)
                {
                    try
                    {
                        var (successCount, validationOkCount, validationNgCount, results) = await importOrderData.ImportOrderDataFromFile(filePath);
                        
                        totalSuccessCount += successCount;
                        totalValidationOkCount += validationOkCount;
                        totalValidationNgCount += validationNgCount;
                        allResults.AddRange(results);
                        
                        // 按檔案名稱分組統計
                        string fileName = System.IO.Path.GetFileName(filePath);
                        if (!batchSummaryDict.ContainsKey(fileName))
                        {
                            batchSummaryDict[fileName] = new BatchSummaryItem
                            {
                                FileName = fileName,
                                ValidationOkCount = 0,
                                ValidationNgCount = 0,
                                SuccessImportCount = 0,
                                DetailResults = new List<PrintInvoice.Batch.ImportResultItem>()
                            };
                        }
                        
                        batchSummaryDict[fileName].ValidationOkCount += validationOkCount;
                        batchSummaryDict[fileName].ValidationNgCount += validationNgCount;
                        batchSummaryDict[fileName].SuccessImportCount += successCount;
                        batchSummaryDict[fileName].DetailResults.AddRange(results);
                    }
                    catch (Exception fileEx)
                    {
                        // 記錄檔案處理錯誤，但繼續處理其他檔案
                        MessageBox.Show($"處理檔案 {System.IO.Path.GetFileName(filePath)} 時發生錯誤：{fileEx.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                
                // 更新匯出結果顯示 - 按照需求格式顯示
                txtExportResult.Text = $"成功匯入 {totalSuccessCount} 筆 / 檢核成功 {totalValidationOkCount} 筆 / 檢核失敗 {totalValidationNgCount} 筆";
                
                // 保存詳細結果供後續使用
                importResults = allResults.OrderByDescending(x => x.Status == "錯誤").ThenBy(x => x.RowNumber).ToList();
                
                // 更新 DataGrid 顯示批次匯總結果
                batchSummaries = batchSummaryDict.Values.OrderByDescending(x => x.ValidationNgCount > 0).ThenBy(x => x.FileName).ToList();
                dgImportData.ItemsSource = batchSummaries;
                
                if (totalValidationNgCount == 0)
                {
                    txtExportResult.Foreground = new SolidColorBrush(Color.FromRgb(46, 125, 50)); // 綠色
                }
                else
                {
                    txtExportResult.Foreground = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // 紅色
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
                selectedFiles.Clear();
                UpdateFileList();
                txtExportResult.Text = ""; // 清除匯出結果顯示
                
                // 清除 DataGrid 資料
                importResults.Clear();
                batchSummaries.Clear();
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
                if (selectedFiles != null && selectedFiles.Count > 0)
                {
                    saveFileDialog.InitialDirectory = System.IO.Path.GetDirectoryName(selectedFiles[0]);
                }

                // 4. 預設檔名 = 匯入檔名 + _匯出結果_ + 系統日期時間 yyyyMMddhhmmss
                string defaultFileName = "";
                if (selectedFiles != null && selectedFiles.Count > 0)
                {
                    string importFileName = System.IO.Path.GetFileNameWithoutExtension(selectedFiles[0]);
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    if (selectedFiles.Count > 1)
                    {
                        defaultFileName = $"多檔案匯出結果_{timestamp}";
                    }
                    else
                    {
                        defaultFileName = $"{importFileName}_匯出結果_{timestamp}";
                    }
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
        /// 拖拽進入事件處理（支援多檔案）
        /// </summary>
        private void TxtFilePath_DragEnter(object sender, DragEventArgs e)
        {
            // 檢查拖拽的檔案是否包含有效的 CSV 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    // 檢查是否至少有一個 CSV 檔案
                    bool hasValidCsvFile = files.Any(f => 
                        System.IO.Path.GetExtension(f).ToLower() == ".csv");
                    
                    if (hasValidCsvFile)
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
        /// 拖拽懸停事件處理（支援多檔案）
        /// </summary>
        private void TxtFilePath_DragOver(object sender, DragEventArgs e)
        {
            // 檢查拖拽的檔案是否包含有效的 CSV 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    // 檢查是否至少有一個 CSV 檔案
                    bool hasValidCsvFile = files.Any(f => 
                        System.IO.Path.GetExtension(f).ToLower() == ".csv");
                    
                    if (hasValidCsvFile)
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
        /// 拖拽放下事件處理（支援多檔案）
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

                // 檢查拖拽的檔案
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        // 添加所有符合要求的 CSV 檔案到列表
                        AddFiles(files);
                        
                        // 統計檔案類型
                        int validCsvCount = files.Count(f => 
                            System.IO.Path.GetExtension(f).ToLower() == ".csv");
                        int nonCsvCount = files.Length - validCsvCount;
                        
                        // 顯示統計訊息
                        if (validCsvCount > 0 || nonCsvCount > 0)
                        {
                            List<string> messages = new List<string>();
                            if (validCsvCount > 0)
                                messages.Add($"成功添加 {validCsvCount} 個 CSV 檔案");
                            if (nonCsvCount > 0)
                                messages.Add($"忽略 {nonCsvCount} 個非 CSV 檔案");
                            
                            // 可以選擇是否顯示統計訊息
                            // MessageBox.Show(string.Join("\n", messages), "檔案處理結果", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("拖拽的檔案中沒有有效的 CSV 檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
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

        /// <summary>
        /// 瀏覽詳細資料按鈕點擊事件
        /// </summary>
        private void ViewDetailButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is BatchSummaryItem summaryItem)
                {
                    // 開啟詳細資料視窗
                    var viewWindow = new ImportFileViewWindow(summaryItem.DetailResults, summaryItem.FileName);
                    viewWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"開啟詳細資料視窗時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
