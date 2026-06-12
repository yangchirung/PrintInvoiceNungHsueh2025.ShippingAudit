using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoiceNungHsueh.ShippingAudit.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
using System.IO;
using PrintInvoice.Batch;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent.Services;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Configuration;
using Path = System.IO.Path;
using System.Windows.Input;
namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// PdfSplitReNamePage.xaml 的互動邏輯
    /// </summary>
    public partial class PdfSplitReNamePage : Page
    {
        private List<string> selectedFiles = new List<string>();
        private bool _isSearchAreaCollapsed = false;
        
        // 快取機制 - 避免重複處理已處理的檔案
        private static readonly Dictionary<string, DateTime> _processedFilesCache = new Dictionary<string, DateTime>();
        private static readonly object _cacheLock = new object();

        public PdfSplitReNamePage()
        {
            InitializeComponent();
            InitializeSearchConditions();
            InitializeStatisticsDisplay();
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
            // 設定託運單拆解日期預設為系統日期
            dpSplitDate.SelectedDate = DateTime.Today;
            
            // 初始化通路 ComboBox
            var transportChannels = new List<KeyValuePair<Enums.TranspotChannel?, string>>();
            
            // 添加空白選項
            transportChannels.Add(new KeyValuePair<Enums.TranspotChannel?, string>(null, ""));
            
            foreach (Enums.TranspotChannel channel in Enum.GetValues(typeof(Enums.TranspotChannel)))
            {
                // 排除「賣家宅配」選項
                if (channel != Enums.TranspotChannel.賣家宅配)
                {
                    transportChannels.Add(new KeyValuePair<Enums.TranspotChannel?, string>(channel, channel.ToString()));
                }
            }
            
            cbTransportChannel.ItemsSource = transportChannels;
            cbTransportChannel.SelectedIndex = 0; // 預設選擇空白選項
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

        /// <summary>
        /// 驗證檔案名稱是否包含指定的關鍵字
        /// </summary>
        private bool IsValidFileName(string fileName)
        {
            // 定義需要包含的關鍵字
            string[] requiredKeywords = { "711", "全家", "萊爾富", "店到店", "店到家宅配" };
            
            // 取得檔案名稱（不包含路徑和副檔名）
            string nameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(fileName);
            
            // 檢查檔案名稱是否包含任一關鍵字
            return requiredKeywords.Any(keyword => nameWithoutExtension.Contains(keyword));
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
                txtFilePath.Text = "請選擇PDF檔案或直接拖曳檔案到此處\n檔案名稱必須包含：711、全家、萊爾富、店到店";
            }
            else
            {
                txtFilePath.Text = $"已選擇 {selectedFiles.Count} 個符合要求的檔案";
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
                    if (extension == ".pdf")
                    {
                        if (IsValidFileName(file))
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
            }
            
            UpdateFileList();
            
            // 顯示驗證結果訊息
            //if (invalidFiles.Count > 0)
            //{
            //    string message = $"以下 PDF 檔案名稱不符合要求（必須包含：711、全家、萊爾富、店到店）：\n{string.Join("\n", invalidFiles)}";
            //    MessageBox.Show(message, "檔案名稱驗證", MessageBoxButton.OK, MessageBoxImage.Warning);
            //}
            
            if (validFiles.Count > 0)
            {
                string message = $"成功添加 {validFiles.Count} 個符合要求的 PDF 檔案";
                // 可以選擇是否顯示成功訊息
                // MessageBox.Show(message, "提示", MessageBoxButton.OK, MessageBoxImage.Information);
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

        private void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "選擇PDF檔案",
                Filter = "PDF檔案 (*.pdf)|*.pdf|所有檔案 (*.*)|*.*",
                FilterIndex = 1,
                RestoreDirectory = true,
                Multiselect = true  // 啟用多選功能
            };

            if (openFileDialog.ShowDialog() == true)
            {
                AddFiles(openFileDialog.FileNames);
            }
        }

        private async void SplitButton_Click(object sender, RoutedEventArgs e)
        {
            if (Setting.MachineNo != "W01")
            {
                MessageBox.Show("此機台禁止操作此功能", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedFiles.Count == 0)
            {
                MessageBox.Show("請先選擇有效的PDF檔案", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                LoadingService.ShowGlobalLoading("託運單檔案拆解中...");
                await Task.Delay(500);

                // 切割所有託運單PDF (711、萊爾富、店到店、店到家宅配、全家) -> PdfSharp -> 切割成託運單Pdf
                await ProcessPdfFilesAsync(selectedFiles);

                // 處理篩選後的PDF檔案 (全家) ->　PaddleOCR -> ReName Pdf -> Table.SplitPdf
                var filteredFiles_PaddleOCR = await ProcessFilteredPdfFiles_PaddleOCR_Async();

                await Task.Delay(2000);

                // 處理篩選後的PDF檔案 (711、萊爾富、店到店、店到家宅配) ->　PdfPig -> ReName Pdf -> Table.SplitPdf
                var filteredFiles_PdfPig = await ProcessFilteredPdfFiles_PdfPig_Async();

                // 自動點選 btnClearSearch 與 btnSearch 按鈕
                ClearSearchButton_Click(btnClearSearch, new RoutedEventArgs());
                SearchButton_Click(btnSearch, new RoutedEventArgs());

                LoadingService.HideGlobalLoading();
                MessageBox.Show($"成功處理 {selectedFiles.Count} 個PDF檔案，篩選出 {filteredFiles_PdfPig.Count + filteredFiles_PaddleOCR.Count} 個符合條件的檔案", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"拆解過程中發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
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
        /// 循序處理PDF檔案，一次處理一個檔案並更新資料庫
        /// </summary>
        private async Task ProcessPdfFilesAsync(List<string> files)
        {
            // 循序處理每個檔案
            foreach (var filePath in files)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine($"開始處理檔案: {System.IO.Path.GetFileName(filePath)}");
                    
                    // 使用 SplittingPdf 處理單一檔案
                    var splitPdf = new SplittingPdf();
                    await splitPdf.SplitPdfsAsync(Setting.SplitPdfFilePath, new List<string> { filePath });
                    
                    System.Diagnostics.Debug.WriteLine($"完成處理檔案: {System.IO.Path.GetFileName(filePath)}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"處理檔案 {filePath} 時發生錯誤: {ex.Message}");
                    // 繼續處理下一個檔案，不中斷整個流程
                }
            }
        }

        /// <summary>
        /// 處理篩選後的PDF檔案，篩選檔名內包含'店到店'，'萊爾富'，'711' 的檔案並重新命名（優化版本）
        /// </summary>
        /// <returns>篩選後的檔案列表</returns>
        private async Task<List<string>> ProcessFilteredPdfFiles_PdfPig_Async()
        {
            // 篩選目錄 = Setting.SplitPdfFilePath + 系統日yyyyMMdd
            string filterDirectory = Path.Combine(Setting.SplitPdfFilePath, DateTime.Now.ToString("yyyyMMdd"));
            
            // 確保篩選目錄存在
            if (!Directory.Exists(filterDirectory))
            {
                Directory.CreateDirectory(filterDirectory);
            }
            
            // 從 filterDirectory 資料夾中取得所有 PDF 檔案
            var allFiles = Directory.GetFiles(filterDirectory, "*.pdf", SearchOption.AllDirectories);
            
            // 篩選檔名內包含'店到店'，'萊爾富'，'711' 且包含'_Page_' 的檔案
            var filteredFiles = allFiles.Where(filePath =>
            {
                string fileName = Path.GetFileName(filePath).ToLower();
                return (fileName.Contains("店到店") || fileName.Contains("店到家宅配") ||
                       fileName.Contains("萊爾富") || 
                       fileName.Contains("711")) &&
                       fileName.Contains("_page_");
            }).ToList();

            if (filteredFiles.Count == 0)
            {
                return filteredFiles;
            }

            // 清理過期的快取項目
            //CleanupExpiredCache();

            // 使用並行處理來提升效能，並添加進度追蹤
            // 限制並行數量為CPU核心數，PdfPig處理相對輕量
            int maxConcurrency = Math.Max(1, Environment.ProcessorCount);
            var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
            var tasks = new List<Task>();
            var processedCount = 0;
            var successCount = 0;
            var failureCount = 0;
            var totalCount = filteredFiles.Count;
            var startTime = DateTime.Now;

            Console.WriteLine($"開始並行處理 {totalCount} 個PdfPig PDF檔案，使用 {maxConcurrency} 個並行執行緒");

            foreach (var filePath in filteredFiles)
            {
                var task = ProcessSinglePdfPigFileWithProgressAsync(filePath, filterDirectory, semaphore, 
                    (success) => {
                        Interlocked.Increment(ref processedCount);
                        if (success)
                        {
                            Interlocked.Increment(ref successCount);
                        }
                        else
                        {
                            Interlocked.Increment(ref failureCount);
                        }
                        
                        var elapsed = DateTime.Now - startTime;
                        var remaining = totalCount - processedCount;
                        var avgTimePerFile = elapsed.TotalSeconds / processedCount;
                        var estimatedRemaining = TimeSpan.FromSeconds(avgTimePerFile * remaining);
                        
                        Console.WriteLine($"PdfPig進度: {processedCount}/{totalCount} ({(double)processedCount/totalCount*100:F1}%) - " +
                                        $"成功: {successCount}, 失敗: {failureCount} - " +
                                        $"已耗時: {elapsed.TotalSeconds:F1}秒 - " +
                                        $"預估剩餘: {estimatedRemaining.TotalSeconds:F1}秒");
                    });
                tasks.Add(task);
            }

            // 等待所有任務完成
            await Task.WhenAll(tasks);

            var totalElapsed = DateTime.Now - startTime;
            Console.WriteLine($"完成並行處理 {totalCount} 個PdfPig PDF檔案，總耗時: {totalElapsed.TotalSeconds:F2}秒，平均每檔案: {totalElapsed.TotalSeconds/totalCount:F2}秒");
            Console.WriteLine($"PdfPig處理結果統計 - 成功: {successCount}, 失敗: {failureCount}, 成功率: {(double)successCount/totalCount*100:F1}%");
            
            if (failureCount > 0)
            {
                Console.WriteLine($"有 {failureCount} 個PdfPig檔案處理失敗，請檢查 failed_pdfpig_files.log 檔案了解詳細錯誤資訊");
            }

            return filteredFiles;
        }

        /// <summary>
        /// 處理篩選後的PDF檔案，篩選檔名內包含'全家' 的檔案並重新命名（優化版本）
        /// </summary>
        /// <returns>篩選後的檔案列表</returns>
        private async Task<List<string>> ProcessFilteredPdfFiles_PaddleOCR_Async()
        {
            // 篩選目錄 = Setting.SplitPdfFilePath + 系統日yyyyMMdd
            string filterDirectory = Path.Combine(Setting.SplitPdfFilePath, DateTime.Now.ToString("yyyyMMdd"));

            // 確保篩選目錄存在
            if (!Directory.Exists(filterDirectory))
            {
                Directory.CreateDirectory(filterDirectory);
            }

            // 從 filterDirectory 資料夾中取得所有 PDF 檔案
            var allFiles = Directory.GetFiles(filterDirectory, "*.pdf", SearchOption.AllDirectories);

            // 篩選檔名內包含'全家' 且包含'_Page_' 的檔案
            var filteredFiles = allFiles.Where(filePath =>
            {
                string fileName = Path.GetFileName(filePath).ToLower();
                return (fileName.Contains("全家")) && fileName.Contains("_page_");
            }).ToList();

            if (filteredFiles.Count == 0)
            {
                return filteredFiles;
            }

            // 使用並行處理來提升效能，並添加進度追蹤
            // 限制並行數量為CPU核心數的一半，避免OCR資源競爭
            int maxConcurrency = Math.Max(1, Environment.ProcessorCount / 2);
            var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
            var tasks = new List<Task>();
            var processedCount = 0;
            var successCount = 0;
            var failureCount = 0;
            var totalCount = filteredFiles.Count;
            var startTime = DateTime.Now;

            Console.WriteLine($"開始並行處理 {totalCount} 個全家PDF檔案，使用 {maxConcurrency} 個並行執行緒（限制為CPU核心數的一半以避免資源競爭）");

            foreach (var filePath in filteredFiles)
            {
                var task = ProcessSingleFileWithProgressAsync(filePath, filterDirectory, semaphore, 
                    (success) => {
                        Interlocked.Increment(ref processedCount);
                        if (success)
                        {
                            Interlocked.Increment(ref successCount);
                        }
                        else
                        {
                            Interlocked.Increment(ref failureCount);
                        }
                        
                        var elapsed = DateTime.Now - startTime;
                        var remaining = totalCount - processedCount;
                        var avgTimePerFile = elapsed.TotalSeconds / processedCount;
                        var estimatedRemaining = TimeSpan.FromSeconds(avgTimePerFile * remaining);
                        
                        Console.WriteLine($"進度: {processedCount}/{totalCount} ({(double)processedCount/totalCount*100:F1}%) - " +
                                        $"成功: {successCount}, 失敗: {failureCount} - " +
                                        $"已耗時: {elapsed.TotalSeconds:F1}秒 - " +
                                        $"預估剩餘: {estimatedRemaining.TotalSeconds:F1}秒");
                    });
                tasks.Add(task);
            }

            // 等待所有任務完成
            await Task.WhenAll(tasks);

            var totalElapsed = DateTime.Now - startTime;
            Console.WriteLine($"完成並行處理 {totalCount} 個全家PDF檔案，總耗時: {totalElapsed.TotalSeconds:F2}秒，平均每檔案: {totalElapsed.TotalSeconds/totalCount:F2}秒");
            Console.WriteLine($"處理結果統計 - 成功: {successCount}, 失敗: {failureCount}, 成功率: {(double)successCount/totalCount*100:F1}%");
            
            if (failureCount > 0)
            {
                Console.WriteLine($"有 {failureCount} 個檔案處理失敗，請檢查 failed_files.log 檔案了解詳細錯誤資訊");
            }
            
            return filteredFiles;
        }

        /// <summary>
        /// 並行處理單一PDF檔案（帶進度追蹤和重試機制）
        /// </summary>
        private async Task ProcessSingleFileWithProgressAsync(string filePath, string filterDirectory, SemaphoreSlim semaphore, Action<bool> onCompleted)
        {
            await semaphore.WaitAsync();
            try
            {
                string fileName = Path.GetFileName(filePath);
                string originalFileName = fileName.Split("_Page_")[0];
                string fullPath = Path.Combine(filterDirectory, fileName);
                
                Console.WriteLine($"開始處理檔案: {fileName}");
                var startTime = DateTime.Now;
                
                // 添加重試機制，最多重試3次
                bool success = false;
                int maxRetries = 3;
                int retryCount = 0;
                
                while (!success && retryCount < maxRetries)
                {
                    try
                    {
                        if (retryCount > 0)
                        {
                            Console.WriteLine($"重試處理檔案: {fileName} (第 {retryCount} 次重試)");
                            // 添加重試間隔，避免資源競爭
                            await Task.Delay(1000 * retryCount);
                        }
                        
                        await RenamingPdf.ProcessFile(fullPath, originalFileName);
                        success = true;
                        
                        var duration = DateTime.Now - startTime;
                        Console.WriteLine($"完成處理檔案: {fileName}, 耗時: {duration.TotalSeconds:F2}秒");
                    }
                    catch (Exception retryEx)
                    {
                        retryCount++;
                        Console.WriteLine($"處理檔案 {fileName} 第 {retryCount} 次嘗試失敗: {retryEx.Message}");
                        
                        if (retryCount >= maxRetries)
                        {
                            Console.WriteLine($"檔案 {fileName} 處理失敗，已達最大重試次數");
                            // 記錄失敗的檔案到日誌
                            LogFailedFile(fileName, retryEx.Message);
                        }
                    }
                }
                
                // 觸發進度更新
                onCompleted?.Invoke(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"處理檔案 {Path.GetFileName(filePath)} 時發生嚴重錯誤: {ex.Message}");
                // 記錄嚴重錯誤
                LogFailedFile(Path.GetFileName(filePath), ex.Message);
                // 即使發生錯誤也要觸發進度更新
                onCompleted?.Invoke(false);
            }
            finally
            {
                semaphore.Release();
            }
        }
        
        /// <summary>
        /// 記錄處理失敗的檔案
        /// </summary>
        private void LogFailedFile(string fileName, string errorMessage)
        {
            try
            {
                string logPath = Path.Combine(Setting.SplitPdfFilePath, "failed_files.log");
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - 檔案: {fileName}, 錯誤: {errorMessage}\n";
                File.AppendAllText(logPath, logEntry);
            }
            catch (Exception logEx)
            {
                Console.WriteLine($"記錄失敗檔案時發生錯誤: {logEx.Message}");
            }
        }

        /// <summary>
        /// 並行處理單一PdfPig PDF檔案（帶進度追蹤和重試機制）
        /// </summary>
        private async Task ProcessSinglePdfPigFileWithProgressAsync(string filePath, string filterDirectory, SemaphoreSlim semaphore, Action<bool> onCompleted)
        {
            await semaphore.WaitAsync();
            try
            {
                string fileName = Path.GetFileName(filePath);
                string originalFileName = fileName.Split("_Page_")[0];
                string fullPath = Path.Combine(filterDirectory, fileName);

                // 檢查快取，避免重複處理
                //if (IsFileAlreadyProcessed(fullPath))
                //{
                //    Console.WriteLine($"檔案 {fileName} 已處理過，跳過處理");
                //    onCompleted?.Invoke(true);
                //    return;
                //}

                Console.WriteLine($"開始PdfPig處理檔案: {fileName}");
                var startTime = DateTime.Now;
                
                // 添加重試機制，最多重試3次
                bool success = false;
                int maxRetries = 3;
                int retryCount = 0;
                
                while (!success && retryCount < maxRetries)
                {
                    try
                    {
                        if (retryCount > 0)
                        {
                            Console.WriteLine($"重試PdfPig處理檔案: {fileName} (第 {retryCount} 次重試)");
                            // 添加重試間隔，避免資源競爭
                            await Task.Delay(500 * retryCount);
                        }
                        
                        await RenamingPdf.ProcessFile(fullPath, originalFileName);
                        success = true;
                        
                        // 將成功處理的檔案加入快取
                        //MarkFileAsProcessed(fullPath);
                        
                        var duration = DateTime.Now - startTime;
                        Console.WriteLine($"完成PdfPig處理檔案: {fileName}, 耗時: {duration.TotalSeconds:F2}秒");
                    }
                    catch (Exception retryEx)
                    {
                        retryCount++;
                        Console.WriteLine($"PdfPig處理檔案 {fileName} 第 {retryCount} 次嘗試失敗: {retryEx.Message}");
                        
                        if (retryCount >= maxRetries)
                        {
                            Console.WriteLine($"PdfPig檔案 {fileName} 處理失敗，已達最大重試次數");
                            // 記錄失敗的檔案到日誌
                            LogFailedPdfPigFile(fileName, retryEx.Message);
                        }
                    }
                }
                
                // 觸發進度更新
                onCompleted?.Invoke(success);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"PdfPig處理檔案 {Path.GetFileName(filePath)} 時發生嚴重錯誤: {ex.Message}");
                // 記錄嚴重錯誤
                LogFailedPdfPigFile(Path.GetFileName(filePath), ex.Message);
                // 即使發生錯誤也要觸發進度更新
                onCompleted?.Invoke(false);
            }
            finally
            {
                semaphore.Release();
            }
        }
        
        /// <summary>
        /// 記錄PdfPig處理失敗的檔案
        /// </summary>
        private void LogFailedPdfPigFile(string fileName, string errorMessage)
        {
            try
            {
                string logPath = Path.Combine(Setting.SplitPdfFilePath, "failed_pdfpig_files.log");
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - PdfPig檔案: {fileName}, 錯誤: {errorMessage}\n";
                File.AppendAllText(logPath, logEntry);
            }
            catch (Exception logEx)
            {
                Console.WriteLine($"記錄PdfPig失敗檔案時發生錯誤: {logEx.Message}");
            }
        }

        /// <summary>
        /// 檢查檔案是否已經處理過
        /// </summary>
        private bool IsFileAlreadyProcessed(string filePath)
        {
            lock (_cacheLock)
            {
                if (_processedFilesCache.TryGetValue(filePath, out DateTime lastProcessed))
                {
                    // 檢查檔案是否在快取時間後被修改
                    var fileInfo = new FileInfo(filePath);
                    if (fileInfo.Exists && fileInfo.LastWriteTime <= lastProcessed)
                    {
                        return true;
                    }
                    else
                    {
                        // 檔案已被修改，從快取中移除
                        _processedFilesCache.Remove(filePath);
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// 標記檔案為已處理
        /// </summary>
        private void MarkFileAsProcessed(string filePath)
        {
            lock (_cacheLock)
            {
                _processedFilesCache[filePath] = DateTime.Now;
            }
        }

        /// <summary>
        /// 清理過期的快取項目（超過24小時）
        /// </summary>
        private void CleanupExpiredCache()
        {
            lock (_cacheLock)
            {
                var expiredKeys = _processedFilesCache
                    .Where(kvp => DateTime.Now - kvp.Value > TimeSpan.FromHours(24))
                    .Select(kvp => kvp.Key)
                    .ToList();

                foreach (var key in expiredKeys)
                {
                    _processedFilesCache.Remove(key);
                }

                if (expiredKeys.Count > 0)
                {
                    Console.WriteLine($"清理了 {expiredKeys.Count} 個過期的快取項目");
                }
            }
        }

        /// <summary>
        /// 並行處理單一PDF檔案（原始版本，保留向後相容性）
        /// </summary>
        private async Task ProcessSingleFileAsync(string filePath, string filterDirectory, SemaphoreSlim semaphore)
        {
            await ProcessSingleFileWithProgressAsync(filePath, filterDirectory, semaphore, null);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            selectedFiles.Clear();
            UpdateFileList();
        }

        /// <summary>
        /// 搜尋按鈕點擊事件
        /// </summary>
        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得搜尋條件
                DateTime? splitDate = dpSplitDate.SelectedDate;
                Enums.TranspotChannel? selectedChannel = null;
                
                if (cbTransportChannel.SelectedValue != null && cbTransportChannel.SelectedValue is Enums.TranspotChannel)
                {
                    selectedChannel = (Enums.TranspotChannel)cbTransportChannel.SelectedValue;
                }

                // 驗證搜尋條件
                if (!splitDate.HasValue)
                {
                    MessageBox.Show("請選擇託運單拆解日期", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 顯示載入動畫
                LoadingService.ShowGlobalLoading("查詢中...");

                // 呼叫 SplitPdfService.GetSplitPdfStatisticsAsync 取得資料集
                var splitPdfService = new SplitPdfService();
                string transpotChannel = selectedChannel?.ToString();
                
                var statistics = await splitPdfService.GetSplitPdfStatisticsAsync(splitDate.Value, transpotChannel, txtCs_Ref.Text.Trim());

                // 把資料集顯示在 DataGrid
                dgSplitPdfStatistics.ItemsSource = statistics;

                // 計算加總值並更新統計資訊顯示
                int totalCount = statistics.Sum(s => s.TotalCount);
                int successCount = statistics.Sum(s => s.SuccessCount);
                int failureCount = statistics.Sum(s => s.FailureCount);

                txtTotalCount.Text = $"總筆數: {totalCount}";
                txtSuccessCount.Text = $"成功筆數: {successCount}";
                txtFailureCount.Text = $"失敗筆數: {failureCount}";

                // 顯示查詢結果訊息
                //string resultMessage = $"查詢完成，共找到 {statistics.Count} 筆記錄";
                //if (statistics.Count == 0)
                //{
                //    resultMessage += "\n\n查詢條件：";
                //    resultMessage += $"\n託運單拆解日期：{splitDate.Value.ToString("yyyy/MM/dd")}";
                //    resultMessage += $"\n通路：{(string.IsNullOrEmpty(transpotChannel) ? "全部" : transpotChannel)}";
                //}
                
                //MessageBox.Show(resultMessage, "查詢結果", MessageBoxButton.OK, MessageBoxImage.Information);
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"搜尋過程中發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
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
        /// 清除搜尋條件按鈕點擊事件
        /// </summary>
        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 重置託運單拆解日期為系統日期
                dpSplitDate.SelectedDate = DateTime.Today;
                
                // 清除通路選擇
                cbTransportChannel.SelectedIndex = 0;

                txtCs_Ref.Text = "";
                
                // 清除查詢結果和統計資訊
                dgSplitPdfStatistics.ItemsSource = null;
                InitializeStatisticsDisplay();
                
                //MessageBox.Show("搜尋條件已清除", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除搜尋條件時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region 拖曳檔案功能

        /// <summary>
        /// 拖拽進入事件處理
        /// </summary>
        private void txtFilePath_DragEnter(object sender, DragEventArgs e)
        {
            // 檢查拖拽的檔案是否包含有效的 PDF 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    // 檢查是否至少有一個符合要求的 PDF 檔案
                    bool hasValidPdfFile = files.Any(f => 
                        System.IO.Path.GetExtension(f).ToLower() == ".pdf" && 
                        IsValidFileName(f));
                    
                    if (hasValidPdfFile)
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
        private void txtFilePath_DragOver(object sender, DragEventArgs e)
        {
            // 檢查拖拽的檔案是否包含有效的 PDF 檔案
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    // 檢查是否至少有一個符合要求的 PDF 檔案
                    bool hasValidPdfFile = files.Any(f => 
                        System.IO.Path.GetExtension(f).ToLower() == ".pdf" && 
                        IsValidFileName(f));
                    
                    if (hasValidPdfFile)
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
        private void txtFilePath_DragLeave(object sender, DragEventArgs e)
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
        private void txtFilePath_Drop(object sender, DragEventArgs e)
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
                        // 添加所有符合要求的 PDF 檔案到列表
                        AddFiles(files);
                        
                        // 統計檔案類型
                        int validPdfCount = files.Count(f => 
                            System.IO.Path.GetExtension(f).ToLower() == ".pdf" && 
                            IsValidFileName(f));
                        int invalidPdfCount = files.Count(f => 
                            System.IO.Path.GetExtension(f).ToLower() == ".pdf" && 
                            !IsValidFileName(f));
                        int nonPdfCount = files.Length - validPdfCount - invalidPdfCount;
                        
                        // 顯示統計訊息
                        if (validPdfCount > 0 || invalidPdfCount > 0 || nonPdfCount > 0)
                        {
                            List<string> messages = new List<string>();
                            if (validPdfCount > 0)
                                messages.Add($"成功添加 {validPdfCount} 個符合要求的 PDF 檔案");
                            if (invalidPdfCount > 0)
                                messages.Add($"忽略 {invalidPdfCount} 個不符合檔案名稱要求的 PDF 檔案");
                            if (nonPdfCount > 0)
                                messages.Add($"忽略 {nonPdfCount} 個非 PDF 檔案");
                            
                            // 可以選擇是否顯示統計訊息
                            // MessageBox.Show(string.Join("\n", messages), "檔案處理結果", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("拖拽的檔案中沒有有效的 PDF 檔案", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"拖拽檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        private string FormatFileSize(long bytes)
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
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgSplitPdfStatistics_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 檢視詳細按鈕點擊事件
        /// </summary>
        private void btnView_Click(object sender, RoutedEventArgs e)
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

                        // 開啟 PdfStatisticsByChannelWindow 並傳入拆解日期與通路參數
                        if (data != null)
                        {
                            dynamic dynamicData = data;
                            DateTime? splitDate = dynamicData.SplitDate;
                            string channel = dynamicData.TranspotChannel?.ToString();
                            
                            var statisticsWindow = new PdfStatisticsByChannelWindow(splitDate, channel, txtCs_Ref.Text.Trim());
                            statisticsWindow.Closed += (s, args) => SearchButton_Click(null, null);
                            statisticsWindow.Show();
                            
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"檢視詳細時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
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
        /// 檢查本機 IP 是否與資料庫主機匹配
        /// </summary>
        /// <returns>如果匹配返回 true，否則返回 false</returns>
        private bool IsLocalIpMatchesDatabaseHost()
        {
            try
            {
                string localIp = GetLocalIpAddress();
                string databaseHost = GetDatabaseHost();
                
                // 如果無法獲取本機 IP 或資料庫主機，則不執行檢查
                if (string.IsNullOrEmpty(localIp) || string.IsNullOrEmpty(databaseHost))
                {
                    return true; // 允許執行
                }
                
                return localIp.Equals(databaseHost, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                // 如果檢查過程中發生錯誤，記錄錯誤但允許執行
                System.Diagnostics.Debug.WriteLine($"IP 檢查時發生錯誤: {ex.Message}");
                return true; // 允許執行
            }
        }

        /// <summary>
        /// 獲取本機 IP 地址
        /// </summary>
        /// <returns>本機 IP 地址</returns>
        private string GetLocalIpAddress()
        {
            try
            {
                // 獲取所有網路介面
                var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
                
                foreach (var networkInterface in networkInterfaces)
                {
                    // 只檢查已啟用且非回環的介面
                    if (networkInterface.OperationalStatus == OperationalStatus.Up &&
                        networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    {
                        var ipProperties = networkInterface.GetIPProperties();
                        
                        foreach (var ipAddress in ipProperties.UnicastAddresses)
                        {
                            // 只檢查 IPv4 地址
                            if (ipAddress.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            {
                                string ip = ipAddress.Address.ToString();
                                
                                // 排除私有網路地址（可選，根據需求調整）
                                if (!IsPrivateIpAddress(ip))
                                {
                                    return ip;
                                }
                            }
                        }
                    }
                }
                
                // 如果沒有找到合適的 IP，嘗試使用 Dns.GetHostEntry
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
                
                return "127.0.0.1"; // 預設返回本地回環地址
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"獲取本機 IP 時發生錯誤: {ex.Message}");
                return "127.0.0.1"; // 預設返回本地回環地址
            }
        }

        /// <summary>
        /// 檢查是否為私有 IP 地址
        /// </summary>
        /// <param name="ipAddress">IP 地址</param>
        /// <returns>如果是私有 IP 返回 true</returns>
        private bool IsPrivateIpAddress(string ipAddress)
        {
            try
            {
                var ip = IPAddress.Parse(ipAddress);
                var bytes = ip.GetAddressBytes();
                
                // 檢查私有 IP 範圍
                // 10.0.0.0/8
                if (bytes[0] == 10)
                    return true;
                
                // 172.16.0.0/12
                if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                    return true;
                
                // 192.168.0.0/16
                if (bytes[0] == 192 && bytes[1] == 168)
                    return true;
                
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 從配置檔案讀取資料庫主機地址
        /// </summary>
        /// <returns>資料庫主機地址</returns>
        private string GetDatabaseHost()
        {
            try
            {
                // 從 App.config 讀取 DatabaseHost 設定
                var databaseHost = ConfigurationManager.AppSettings["DatabaseHost"];
                return !string.IsNullOrEmpty(databaseHost) ? databaseHost : "localhost";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"讀取資料庫主機配置時發生錯誤: {ex.Message}");
                return "localhost"; // 預設返回 localhost
            }
        }

        /// <summary>
        /// 複製儲存格內容（供 DataGrid 右鍵選單使用）
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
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

    /// <summary>
    /// 失敗筆數轉換器 - 當失敗筆數大於 0 時返回 True
    /// </summary>
    public class FailureCountToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int failureCount)
            {
                return failureCount > 0;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
