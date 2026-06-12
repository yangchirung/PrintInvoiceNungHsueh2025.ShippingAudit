using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;

namespace PrintInvoice.Batch
{
    /// <summary>
    /// OCR 識別結果類別
    /// </summary>
    public class OcrResult
    {
        [System.Text.Json.Serialization.JsonPropertyName("text")]
        public string Text { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("score")]
        public double Score { get; set; }
    }

    public static class RenamingPdf
    {        
        private static bool _ocrInitialized = false;

        /// <summary>
        /// 處理單一PDF檔案，提取訂單號碼並重新命名（優化版本）
        /// </summary>
        /// <param name="splitFullPath">PDF檔案路徑</param>
        /// <param name="originalPdfFileName">拆解前的原始PDF檔名（不含副檔名）</param>
        public static async Task ProcessFile(string splitFullPath, string originalPdfFileName = null)
        {
            try
            {
                // 使用並行處理來提升效能
                if (originalPdfFileName.Contains("711") || originalPdfFileName.Contains("萊爾富") || originalPdfFileName.Contains("店到店") || originalPdfFileName.Contains("店到家宅配"))
                {
                    await ProcessFileWithPdfPig(splitFullPath, originalPdfFileName);
                }
                else if (originalPdfFileName.Contains("全家"))
                {
                    // 使用優化的OCR處理
                    await ProcessFileWithOptimizedOCR(splitFullPath, originalPdfFileName);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"處理PDF檔案 {Path.GetFileName(splitFullPath)} 時發生錯誤: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"處理PDF檔案 {Path.GetFileName(splitFullPath)} 時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 使用PdfPig處理PDF檔案（優化版本 - 記憶體和效能優化）
        /// </summary>
        private static async Task ProcessFileWithPdfPig(string filePath, string originalPdfFileName)
        {
            await Task.Run(() =>
            {
                try
                {
                    // 使用預設的PdfDocument設定
                    var options = new UglyToad.PdfPig.ParsingOptions();

                    using (var document = UglyToad.PdfPig.PdfDocument.Open(filePath, options))
                    {
                        // 只處理第一頁（通常訂單號碼在第一頁）
                        var pages = document.GetPages().Take(1);
                        
                        foreach (var page in pages)
                        {
                            ProcessPageContentOptimized(page, filePath, originalPdfFileName);
                        }
                    }
                    
                    // 確保文件句柄完全釋放
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    
                    // 等待一小段時間確保檔案句柄釋放
                    System.Threading.Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"PdfPig處理檔案 {Path.GetFileName(filePath)} 時發生錯誤: {ex.Message}");
                    throw;
                }
            });
        }

        /// <summary>
        /// 使用優化的OCR處理PDF檔案（並行安全版本）
        /// </summary>
        private static async Task ProcessFileWithOptimizedOCR(string filePath, string originalPdfFileName)
        {
            try
            {
                // 添加檔案鎖定機制，避免並行處理同一檔案
                string lockFilePath = filePath + ".processing";
                
                // 檢查是否已有其他進程在處理此檔案
                if (File.Exists(lockFilePath))
                {
                    Console.WriteLine($"檔案 {Path.GetFileName(filePath)} 正在被其他進程處理，跳過");
                    return;
                }
                
                // 建立處理鎖定檔案
                File.WriteAllText(lockFilePath, DateTime.Now.ToString());
                
                try
                {
                    // 使用較短的超時時間來提升效能
                    await ProcessPageContentByOCR(filePath, originalPdfFileName);
                }
                finally
                {
                    // 清理鎖定檔案
                    try
                    {
                        if (File.Exists(lockFilePath))
                        {
                            File.Delete(lockFilePath);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        Console.WriteLine($"清理鎖定檔案時發生錯誤: {cleanupEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"處理檔案 {Path.GetFileName(filePath)} 時發生錯誤: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 處理單一頁面內容，提取訂單號碼（優化版本 - 同步處理，減少記憶體分配）
        /// </summary>
        /// <param name="page">PDF頁面</param>
        /// <param name="filePath">檔案路徑</param>
        /// <param name="originalPdfFileName">拆解前的原始PDF檔名（不含副檔名）</param>
        private static void ProcessPageContentOptimized(Page page, string filePath, string originalPdfFileName = null)
        {
            // 定義裁剪區域（根據您的需求調整）
            var cropTop = 290; // 範例值
            var cropBottom = 285;
            var cropLeft = 0; // X座標左邊界(左)
            var cropRight = 300; // X座標右邊界(左)

            // 如果檔案名稱包含 '萊爾富'，則設定特定的裁剪區域值
            if (Path.GetFileName(filePath).Contains("萊爾富"))
            {
                cropTop = 280;
                cropBottom = 275;
                cropLeft = 0;
                cropRight = 300;
            }
            else if (Path.GetFileName(filePath).Contains("711"))
            {
                cropTop = 90;
                cropBottom = 70;
                cropLeft = 0;
                cropRight = 300;
            }
            else if (Path.GetFileName(filePath).Contains("店到店"))
            {
                cropTop = 163;
                cropBottom = 160;
                cropLeft = 0;
                cropRight = 100;
            }
            else if (Path.GetFileName(filePath).Contains("店到家宅配"))
            {
                //cropTop = 163;
                //cropBottom = 160;
                //cropLeft = 0;
                //cropRight = 100;
                cropTop = 182;
                cropBottom = 180;
                cropLeft = 0;
                cropRight = 100;
            }

            Console.WriteLine($"頁面尺寸: {page.Width} x {page.Height}");

            // 使用預分配的集合來減少記憶體分配
            var wordsInCropArea = new List<string>(10); // 預分配容量
            var allWords = new List<Word>(50); // 預分配容量

            // 取得頁面中的所有文字
            foreach (var word in page.GetWords())
            {
                allWords.Add(word);
                var x = word.BoundingBox.Left;
                var y = word.BoundingBox.Bottom;

                // 檢查文字是否在指定的裁剪區域內（X和Y座標都要符合）
                if (x >= cropLeft && x <= cropRight && y >= cropBottom && y <= cropTop)
                {
                    wordsInCropArea.Add(word.Text);
                    Console.WriteLine($"屬於這塊的字：{word.Text} (X座標: {x:F2}, Y座標: {y:F2})");
                }
            }

            // 輸出結果統計
            Console.WriteLine($"裁剪區域內共找到 {wordsInCropArea.Count} 個文字");
            Console.WriteLine($"頁面總文字數: {allWords.Count}");

            TranspotChannel transpotChannel = TranspotChannel.蝦皮店到店;
            string orderNumber = "";

            if (Path.GetFileName(filePath).Contains("萊爾富"))
            {
                if (wordsInCropArea.Count > 0)
                {
                    orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.萊爾富;
            }
            else if (Path.GetFileName(filePath).Contains("店到店"))
            {
                if (wordsInCropArea.Count > 1)
                {
                    orderNumber = wordsInCropArea[1].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.蝦皮店到店;
            }
            else if (Path.GetFileName(filePath).Contains("店到家宅配"))
            {
                if (wordsInCropArea.Count > 1)
                {
                    orderNumber = wordsInCropArea[1].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.店到家宅配;
            }
            else if (Path.GetFileName(filePath).Contains("全家"))
            {
                if (wordsInCropArea.Count > 1)
                {
                    orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.全家;
            }
            else if (Path.GetFileName(filePath).Contains("711"))
            {
                if (wordsInCropArea.Count > 0)
                {
                    // 查找包含"寄貨訂單編號"的資料
                    var orderData = wordsInCropArea.FirstOrDefault(word => word.Contains("寄貨訂單編號"));
                    if (!string.IsNullOrEmpty(orderData))
                    {
                        orderNumber = orderData.Replace("寄貨訂單編號：", "").Trim();
                    }
                }
                transpotChannel = TranspotChannel.Seven_Eleven;
            }

            // 使用訂單號碼重新命名PDF檔案（同步版本）
            string renamedFilePath = RenamePdfFile_jacktest(transpotChannel, filePath, originalPdfFileName, orderNumber).Result;
        }

        /// <summary>
        /// 處理單一頁面內容，提取訂單號碼（原始版本，保留向後相容性）
        /// </summary>
        /// <param name="page">PDF頁面</param>
        /// <param name="filePath">檔案路徑</param>
        /// <param name="originalPdfFileName">拆解前的原始PDF檔名（不含副檔名）</param>
        private static async Task ProcessPageContent(Page page, string filePath, string originalPdfFileName = null)
        {
            // 定義裁剪區域（根據您的需求調整）
            var cropTop = 290; // 範例值
            var cropBottom = 285;
            var cropLeft = 0; // X座標左邊界(左)
            var cropRight = 300; // X座標右邊界(左)

            // 如果檔案名稱包含 '萊爾富'，則設定特定的裁剪區域值
            if (Path.GetFileName(filePath).Contains("萊爾富"))
            {
                //cropTop = 290;
                //cropBottom = 285;
                //cropLeft = 0;
                //cropRight = 300;
                cropTop = 280;
                cropBottom = 275;
                cropLeft = 0;
                cropRight = 300;
            }
            else if (Path.GetFileName(filePath).Contains("711"))
            {
                //cropTop = 80;
                //cropBottom = 70;
                //cropLeft = 0;
                //cropRight = 300;

                cropTop = 90;
                cropBottom = 70;
                cropLeft = 0;
                cropRight = 300;

                //if (Path.GetFileName(filePath).Contains("右上") || Path.GetFileName(filePath).Contains("左上"))
                //{
                //    cropTop = 80;
                //    cropBottom = 70;
                //    cropLeft = 0;
                //    cropRight = 300;
                //}
                //else if (Path.GetFileName(filePath).Contains("右下") || Path.GetFileName(filePath).Contains("左下"))
                //{
                //    cropTop = 195;
                //    cropBottom = 190;
                //    cropLeft = 0;
                //    cropRight = 150;
                //}
            }
            else if (Path.GetFileName(filePath).Contains("店到店"))
            {
                //cropTop = 291; 
                //cropBottom = 285;
                //cropLeft = 50;
                //cropRight = 100;
                cropTop = 163;
                cropBottom = 160;
                cropLeft = 0;
                cropRight = 100;
            }

            Console.WriteLine($"頁面尺寸: {page.Width} x {page.Height}");

            var wordsInCropArea = new List<string>();
            var allWords = new List<Word>();

            // 取得頁面中的所有文字
            foreach (var word in page.GetWords())
            {
                allWords.Add(word);
                var x = word.BoundingBox.Left;
                var y = word.BoundingBox.Bottom;

                // 檢查文字是否在指定的裁剪區域內（X和Y座標都要符合）
                if (x >= cropLeft && x <= cropRight && y >= cropBottom && y <= cropTop)
                {
                    wordsInCropArea.Add(word.Text);
                    Console.WriteLine($"屬於這塊的字：{word.Text} (X座標: {x:F2}, Y座標: {y:F2})");
                }
            }

            // 輸出結果統計
            Console.WriteLine($"裁剪區域內共找到 {wordsInCropArea.Count} 個文字");
            Console.WriteLine($"頁面總文字數: {allWords.Count}");

            TranspotChannel transpotChannel = TranspotChannel.蝦皮店到店;
            // 建立錯誤檔名，包含原始PDF檔名
            //string errorPrefix = "Error_" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
            //string orderNumber = string.IsNullOrEmpty(originalPdfFileName) 
            //    ? errorPrefix 
            //    : $"{errorPrefix}_{originalPdfFileName}";

            string orderNumber = "";
            //if (wordsInCropArea.Count > 0)
            //{
            //    if (Path.GetFileName(filePath).Contains("萊爾富"))
            //    {
            //        orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
            //        transpotChannel = TranspotChannel.萊爾富;
            //    }
            //    else if (Path.GetFileName(filePath).Contains("店到店"))
            //    {
            //        orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
            //        transpotChannel = TranspotChannel.蝦皮店到店;
            //    }
            //    else if (Path.GetFileName(filePath).Contains("全家"))
            //    {
            //        orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
            //        transpotChannel = TranspotChannel.全家;
            //    }
            //    else if (Path.GetFileName(filePath).Contains("711"))
            //    {
            //        orderNumber = wordsInCropArea[0].Replace("寄貨訂單編號：", "").Trim();
            //        transpotChannel = TranspotChannel.Seven_Eleven;
            //    }
            //}

            if (Path.GetFileName(filePath).Contains("萊爾富"))
            {
                if (wordsInCropArea.Count > 0)
                {
                    orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.萊爾富;
            }
            else if (Path.GetFileName(filePath).Contains("店到店"))
            {
                if (wordsInCropArea.Count > 1)
                {
                    orderNumber = wordsInCropArea[1].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.蝦皮店到店;
            }
            else if (Path.GetFileName(filePath).Contains("全家"))
            {
                if (wordsInCropArea.Count > 1)
                {
                    orderNumber = wordsInCropArea[0].Replace("訂單編號:", "").Trim();
                }
                transpotChannel = TranspotChannel.全家;
            }
            else if (Path.GetFileName(filePath).Contains("711"))
            {
                if (wordsInCropArea.Count > 0)
                {
                    // 查找包含"寄貨訂單編號"的資料
                    var orderData = wordsInCropArea.FirstOrDefault(word => word.Contains("寄貨訂單編號"));
                    if (!string.IsNullOrEmpty(orderData))
                    {
                        orderNumber = orderData.Replace("寄貨訂單編號：", "").Trim();
                    }
                }
                transpotChannel = TranspotChannel.Seven_Eleven;
            }

            // 使用訂單號碼重新命名PDF檔案
            string renamedFilePath = await RenamePdfFile_jacktest(transpotChannel, filePath, originalPdfFileName, orderNumber);
        }

        /// <summary>
        /// 使用訂單號碼重新命名PDF檔案
        /// </summary>
        /// <param name="originalFilePath">原始檔案路徑</param>
        /// <param name="orderNumber">訂單號碼</param>
        /// <returns>重新命名後的檔案路徑，如果重新命名失敗則回傳原始路徑</returns>
        public static string RenamePdfFile(string originalFilePath, string orderNumber)
        {
            try
            {
                // 取得檔案目錄和副檔名
                string directory = Path.GetDirectoryName(originalFilePath) ?? "";
                string extension = Path.GetExtension(originalFilePath);
                
                // 清理訂單號碼，移除不合法的檔案名字元
                string cleanOrderNumber = CleanFileName(orderNumber);
                
                // 建立新的檔案名稱，直接使用訂單號碼
                string newFileName = $"{cleanOrderNumber}{extension}";
                string newFilePath = Path.Combine(directory, newFileName);
                
                // 檢查新檔名是否已存在，如果存在則覆蓋原檔案
                string finalNewFilePath = newFilePath;
                if (File.Exists(finalNewFilePath))
                {
                    File.Delete(finalNewFilePath);
                }
                
                // 執行重新命名
                if (originalFilePath != finalNewFilePath)
                {
                    File.Move(originalFilePath, finalNewFilePath);
                    Console.WriteLine($"檔案重新命名成功: {Path.GetFileName(originalFilePath)} -> {Path.GetFileName(finalNewFilePath)}");
                    return finalNewFilePath;
                }
                
                return originalFilePath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"重新命名檔案 {Path.GetFileName(originalFilePath)} 時發生錯誤: {ex.Message}");
                return originalFilePath;
            }
        }

        public static async Task<string> RenamePdfFile_jacktest(Enums.TranspotChannel transpotChannel, string splitPdfFilePath, string originalPdfFileName, string orderNumber)
        {
            //splitPdfFilePath = C:\\ShippingAudit\\SplitPdfFile\\20250920\\0314啃書_全家_page_001_左上.pdf
            try
            {
                // 清理訂單號碼，移除不合法的檔案名字元
                string cleanOrderNumber = CleanFileName(orderNumber);

                //全家是利用 OCR 取出訂單號碼，所以不透過程式刪除空白訂單號碼的 pdf
                if (transpotChannel != TranspotChannel.全家)
                {
                    if (Setting.ExtractOrderNoByPdf == "Y" && string.IsNullOrEmpty(cleanOrderNumber))
                    {
                        //刪除空白pdf
                        if (File.Exists(splitPdfFilePath))
                        {
                            File.Delete(splitPdfFilePath);
                        }
                        return "";
                    }
                }
                else
                {
                    if (Setting.ExtractOrderNoByOcr == "Y" && string.IsNullOrEmpty(cleanOrderNumber))
                    {
                        //刪除空白pdf
                        if (File.Exists(splitPdfFilePath))
                        {
                            File.Delete(splitPdfFilePath);
                        }
                        return "";
                    }
                }

                // 取得檔案目錄和副檔名
                string directory = Path.GetDirectoryName(splitPdfFilePath) ?? "";
                string extension = Path.GetExtension(splitPdfFilePath);
                
                if (string.IsNullOrEmpty(cleanOrderNumber))
                {
                    cleanOrderNumber = transpotChannel.ToString() + "_Error_" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
                }
                else
                {
                    cleanOrderNumber = transpotChannel.ToString() + "_" + cleanOrderNumber;
                }

                // 建立新的檔案名稱，直接使用訂單號碼
                string newFileName = $"{cleanOrderNumber}{extension}";
                string newFilePath = Path.Combine(directory, newFileName);

                // 使用安全的檔案重新命名方法
                string renamedFilePath = await SafeRenameFile(splitPdfFilePath, newFilePath);
                
                if (renamedFilePath != splitPdfFilePath)
                {
                    Console.WriteLine($"檔案重新命名成功: {Path.GetFileName(splitPdfFilePath)} -> {Path.GetFileName(renamedFilePath)}");
                }

                var tmpCs_Ref = "";
                var tmpResult = "N";
                if (!string.IsNullOrEmpty(orderNumber))
                {
                    tmpCs_Ref = orderNumber;
                    tmpResult = "Y";
                }

                // 使用優化的資料庫操作（減少連接次數）
                await UpsertSplitPdfOptimized(
                    splitDate: DateTime.Now.Date,
                    originalFileName: originalPdfFileName + ".pdf",
                    splitFileName: newFileName,
                    transpotChannel: transpotChannel.ToString(),
                    cs_Ref: tmpCs_Ref,
                    result: tmpResult,
                    filePath: renamedFilePath
                );

                return renamedFilePath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"重新命名檔案 {Path.GetFileName(splitPdfFilePath)} 時發生錯誤: {ex.Message}");
                return splitPdfFilePath;
            }
        }

        /// <summary>
        /// 安全的檔案重新命名方法，包含重試機制和檔案鎖定處理
        /// </summary>
        /// <param name="sourceFilePath">原始檔案路徑</param>
        /// <param name="targetFilePath">目標檔案路徑</param>
        /// <returns>重新命名後的檔案路徑</returns>
        private static async Task<string> SafeRenameFile(string sourceFilePath, string targetFilePath)
        {
            const int maxRetries = 5;
            const int baseDelayMs = 100;
            
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    // 檢查原始檔案是否存在
                    if (!File.Exists(sourceFilePath))
                    {
                        Console.WriteLine($"原始檔案不存在: {sourceFilePath}");
                        return sourceFilePath;
                    }

                    // 如果目標檔案已存在，先嘗試刪除
                    if (File.Exists(targetFilePath))
                    {
                        await SafeDeleteFile(targetFilePath);
                    }

                    // 等待一小段時間確保沒有其他進程在使用檔案
                    await Task.Delay(100);

                    // 嘗試重新命名檔案
                    File.Move(sourceFilePath, targetFilePath);
                    
                    Console.WriteLine($"檔案重新命名成功 (嘗試 {attempt}/{maxRetries}): {Path.GetFileName(sourceFilePath)} -> {Path.GetFileName(targetFilePath)}");
                    return targetFilePath;
                }
                catch (IOException ioEx) when (ioEx.Message.Contains("being used by another process") || 
                                              ioEx.Message.Contains("cannot access") ||
                                              ioEx.Message.Contains("access denied"))
                {
                    Console.WriteLine($"檔案被其他進程使用 (嘗試 {attempt}/{maxRetries}): {ioEx.Message}");
                    
                    if (attempt < maxRetries)
                    {
                        // 指數退避延遲
                        int delayMs = baseDelayMs * (int)Math.Pow(2, attempt - 1);
                        Console.WriteLine($"等待 {delayMs}ms 後重試...");
                        await Task.Delay(delayMs);
                        
                        // 嘗試強制釋放檔案句柄
                        await ForceReleaseFileHandles(sourceFilePath);
                    }
                    else
                    {
                        Console.WriteLine($"達到最大重試次數，檔案重新命名失敗: {sourceFilePath}");
                        return sourceFilePath;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"檔案重新命名時發生未預期錯誤 (嘗試 {attempt}/{maxRetries}): {ex.Message}");
                    
                    if (attempt < maxRetries)
                    {
                        int delayMs = baseDelayMs * (int)Math.Pow(2, attempt - 1);
                        await Task.Delay(delayMs);
                    }
                    else
                    {
                        return sourceFilePath;
                    }
                }
            }
            
            return sourceFilePath;
        }

        /// <summary>
        /// 安全刪除檔案，包含重試機制
        /// </summary>
        /// <param name="filePath">要刪除的檔案路徑</param>
        private static async Task SafeDeleteFile(string filePath)
        {
            const int maxRetries = 3;
            const int baseDelayMs = 50;
            
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                        Console.WriteLine($"檔案刪除成功: {Path.GetFileName(filePath)}");
                        return;
                    }
                }
                catch (IOException ioEx) when (ioEx.Message.Contains("being used by another process") || 
                                              ioEx.Message.Contains("cannot access"))
                {
                    Console.WriteLine($"檔案被其他進程使用，無法刪除 (嘗試 {attempt}/{maxRetries}): {ioEx.Message}");
                    
                    if (attempt < maxRetries)
                    {
                        int delayMs = baseDelayMs * attempt;
                        await Task.Delay(delayMs);
                        await ForceReleaseFileHandles(filePath);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"刪除檔案時發生錯誤 (嘗試 {attempt}/{maxRetries}): {ex.Message}");
                    
                    if (attempt < maxRetries)
                    {
                        int delayMs = baseDelayMs * attempt;
                        await Task.Delay(delayMs);
                    }
                }
            }
        }

        /// <summary>
        /// 強制釋放檔案句柄
        /// </summary>
        /// <param name="filePath">檔案路徑</param>
        private static async Task ForceReleaseFileHandles(string filePath)
        {
            try
            {
                // 強制垃圾回收，釋放可能的檔案句柄
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                
                // 等待一小段時間讓系統釋放檔案句柄
                await Task.Delay(100);
                
                Console.WriteLine($"已嘗試釋放檔案句柄: {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"釋放檔案句柄時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 優化的資料庫操作，減少連接次數
        /// </summary>
        private static async Task UpsertSplitPdfOptimized(DateTime splitDate, string originalFileName, string splitFileName, 
            string transpotChannel, string cs_Ref, string result, string filePath)
        {
            try
            {
                using (var splitPdfService = new SplitPdfService())
                {
                    await splitPdfService.UpsertSplitPdfAsync(
                        splitDate: splitDate,
                        originalFileName: originalFileName,
                        splitFileName: splitFileName,
                        transpotChannel: transpotChannel,
                        cs_Ref: cs_Ref,
                        result: result,
                        filePath: filePath
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"資料庫操作時發生錯誤: {ex.Message}");
                // 不拋出異常，避免影響檔案處理
            }
        }

        /// <summary>
        /// 清理檔案名稱，移除不合法的字元
        /// </summary>
        /// <param name="fileName">原始檔案名稱</param>
        /// <returns>清理後的檔案名稱</returns>
        private static string CleanFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return "";
                
            // 移除或替換不合法的檔案名字元
            char[] invalidChars = Path.GetInvalidFileNameChars();
            string cleanName = fileName;
            
            foreach (char invalidChar in invalidChars)
            {
                cleanName = cleanName.Replace(invalidChar, '_');
            }
            
            // 移除多餘的空格和底線
            cleanName = cleanName.Trim().Replace("  ", " ").Replace("__", "_");
            
            // 限制檔案名稱長度（Windows檔案系統限制）
            if (cleanName.Length > 200)
            {
                cleanName = cleanName.Substring(0, 200);
            }
            
            return cleanName;
        }

        private static async Task ProcessPageContentByOCR(string splitPdfFilePath, string originalPdfFileName)
        {
            try
            {
                string orderNumber = null;
                string? folder = Directory.GetParent(splitPdfFilePath)?.Name;

                // 允許的固定根目錄 (白名單)
                //string baseFolder = @"C:\ShippingAuditData\SplitPdfFile\" + folder;
                //if (Setting.Environment == Environments.Test)
                //{
                //    baseFolder = @"C:\ShippingAuditData_Test\SplitPdfFile\" + folder;
                //}
                string baseFolder = Setting.SplitPdfFilePath + folder;

                // 路徑必須存在
                if (string.IsNullOrWhiteSpace(splitPdfFilePath))
                {
                    Console.WriteLine("錯誤: splitPdfFilePath 為空");
                    return;
                }

                string fullPath = Path.GetFullPath(splitPdfFilePath);
                string baseFull = Path.GetFullPath(baseFolder);

                // 限制在 baseFolder (避免 directory traversal)
                if (!fullPath.StartsWith(baseFull, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("錯誤: 非法路徑");
                    return;
                }

                // 限制副檔名
                if (!string.Equals(Path.GetExtension(fullPath), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("錯誤: 副檔名必須為 .pdf");
                    return;
                }

                // 限制 FileName 僅能用 英數 - _ .
                var fileNameOnly = Path.GetFileName(fullPath);
                //if (!Regex.IsMatch(fileNameOnly, @"^[A-Za-z0-9._\-]+$"))
                if (!Regex.IsMatch(fileNameOnly, @"^[\u4e00-\u9fa5A-Za-z0-9._\-]+$"))
                {
                    Console.WriteLine("錯誤: 不合法的檔案名稱");
                    return;
                }

                if (!File.Exists(fullPath))
                {
                    Console.WriteLine("錯誤: PDF 檔案不存在");
                    return;
                }

                // Python 及 script 白名單
                //string pythonExe = Setting.PaddleEnvPath + @"\python.exe";
                // 限制只能使用固定 Python exe
                string pythonExe = @"c:\paddle_env\scripts\python.exe";

                if (!File.Exists(pythonExe))
                {
                    Console.WriteLine($"錯誤: Python 執行檔不存在: {pythonExe}");
                    return;
                }

                string script = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ocr.py");
                if (!File.Exists(script))
                {
                    Console.WriteLine($"錯誤: OCR 腳本不存在: {script}");
                    return;
                }

                // 檢查 script 必須在 App Base 內
                string scriptFull = Path.GetFullPath(script);
                string appBaseFull = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
                if (!scriptFull.StartsWith(appBaseFull, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("錯誤: OCR 腳本未在允許的應用程式根目錄");
                    return;
                }

                // ---------- PDF Load ----------
                using (var document = PdfiumViewer.PdfDocument.Load(fullPath))
                {
                    int pageCount = document.PageCount;
                    Console.WriteLine($"準備直接處理 PDF 檔案: {Path.GetFileName(fullPath)}");

                    var psi = new ProcessStartInfo
                    {
                        FileName = pythonExe,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8,
                        WorkingDirectory = Path.GetDirectoryName(script) // 設定工作目錄
                    };

                    // 禁止字串拼接 → Use ArgumentList
                    psi.ArgumentList.Add(scriptFull);
                    psi.ArgumentList.Add(fullPath);

                    // 安全環境變數
                    psi.Environment["PYTHONIOENCODING"] = "utf-8";
                    psi.Environment["KMP_DUPLICATE_LIB_OK"] = "TRUE";
                    psi.Environment["OMP_NUM_THREADS"] = "1";

                    using (var process = Process.Start(psi))
                    {
                        Console.WriteLine($"Python 進程已啟動，PID: {process.Id}");

                        var outputTask = process.StandardOutput.ReadToEndAsync();
                        var errorTask = process.StandardError.ReadToEndAsync();

                        bool finished = await Task.Run(() =>
                            process.WaitForExit(Setting.OcrExecTimeOut)
                        );

                        if (!finished)
                        {
                            Console.WriteLine("Python 腳本執行超時，正在終止進程...");
                            try
                            {
                                process.Kill();
                                await Task.Run(() => process.WaitForExit(5000));
                                Console.WriteLine("進程已被強制終止");
                            }
                            catch (Exception killEx)
                            {
                                Console.WriteLine($"終止進程時發生錯誤: {killEx.Message}");
                            }
                        }

                        Console.WriteLine($"Python 進程退出代碼: {process.ExitCode}");

                        string output = "";
                        string error = "";

                        try
                        {
                            var outputTimeout = Task.Delay(Setting.OcrExecTimeOut);
                            var completedTask = await Task.WhenAny(outputTask, outputTimeout);

                            if (completedTask == outputTask)
                                output = await outputTask;
                        }
                        catch { }

                        try
                        {
                            var errTimeout = Task.Delay(10000);
                            var completedTask = await Task.WhenAny(errorTask, errTimeout);

                            if (completedTask == errorTask)
                                error = await errorTask;
                        }
                        catch { }

                        if (!string.IsNullOrEmpty(error))
                            Console.WriteLine($"Python 錯誤輸出: {error}");

                        if (!string.IsNullOrEmpty(output))
                        {
                            Console.WriteLine($"OCR Result: {output}");

                            try
                            {
                                var ocrResults = JsonSerializer.Deserialize<List<OcrResult>>(output);

                                if (ocrResults != null)
                                {
                                    for (int i = 0; i < ocrResults.Count; i++)
                                    {
                                        var text = ocrResults[i]?.Text ?? "";
                                        if (text.Contains("皮訂單") ||
                                            (text.Contains("皮") && text.Contains("單") && text.Contains("號")))
                                        {
                                            if (i + 1 < ocrResults.Count)
                                            {
                                                var next = ocrResults[i + 1]?.Text ?? "";
                                                if (!string.IsNullOrEmpty(next))
                                                {
                                                    orderNumber = next.Trim();
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            catch (Exception jsonEx)
                            {
                                Console.WriteLine($"解析 JSON 結果時發生錯誤: {jsonEx.Message}");
                            }
                        }
                    }
                }

                Console.WriteLine($"PDF OCR 處理完成: {Path.GetFileName(fullPath)}");

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                await Task.Delay(200);

                string renamedFilePath =
                    await RenamePdfFile_jacktest(
                        Enums.TranspotChannel.全家,
                        fullPath,
                        originalPdfFileName,
                        orderNumber
                    );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OCR 發生錯誤: {ex.Message}");
                Debug.WriteLine($"OCR 發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 使用 PdfiumViewer 將 PDF 轉換成圖片並使用 OCR 提取文字（原始版本）
        /// </summary>
        /// <param name="pdfFilePath">PDF 檔案路徑</param>
        /// <param name="originalPdfFileName">原始 PDF 檔名（不含副檔名）</param>
        private static async Task ProcessPageContentByOCR_backup(string splitPdfFilePath, string originalPdfFileName)
        {
            //splitPdfFilePath = C:\\ShippingAudit\\SplitPdfFile\\20250920\\0314啃書_全家_page_001_左上.pdf
            //originalPdfFileName = 0314啃書_全家

            try
            {
                // 取得檔案目錄
                string directory = Path.GetDirectoryName(splitPdfFilePath) ?? "";
                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(splitPdfFilePath);
                string orderNumber = null;

                // 使用 PdfiumViewer 開啟 PDF
                using (var document = PdfiumViewer.PdfDocument.Load(splitPdfFilePath))
                {
                    int pageCount = document.PageCount;

                    // 直接使用 PDF 檔案進行 OCR（不轉換為圖片）
                    Console.WriteLine($"準備直接處理 PDF 檔案: {Path.GetFileName(splitPdfFilePath)}");
                    
                    // 執行 Python OCR 程式
                    string pythonExe = Setting.PaddleEnvPath + @"\python.exe";
                    string script = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ocr.py");
                    string imagePath = splitPdfFilePath; // 直接使用 PDF 檔案路徑

                    //檢查檔案絕對路徑
                    if (pythonExe.ToLower() != "c:\\paddle_env\\scripts\\\\python.exe")
                    {
                        Console.WriteLine("錯誤: 檔案有誤");
                        return;
                    }

                    //檢查檔案副檔名為 pdf
                    if (Path.GetExtension(imagePath).ToLower() != ".pdf")
                    {
                        Console.WriteLine("錯誤: 檔案副檔名有誤");
                        return;
                    }

                    // 檢查 Python 和腳本是否存在
                    if (!File.Exists(pythonExe))
                    {
                        Console.WriteLine($"錯誤: Python 執行檔不存在: {pythonExe}");
                        return;
                    }

                    if (!File.Exists(script))
                    {
                        Console.WriteLine($"錯誤: Python 腳本不存在: {script}");
                        return;
                    }

                    if (!File.Exists(imagePath))
                    {
                        Console.WriteLine($"錯誤: PDF 檔案不存在: {imagePath}");
                        return;
                    }

                    var psi = new ProcessStartInfo
                    {
                        FileName = pythonExe,
                       // Arguments = $"\"{script}\" \"{imagePath}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true, // 重定向錯誤輸出
                        UseShellExecute = false,
                        CreateNoWindow = true,                        
                        StandardOutputEncoding = Encoding.UTF8, // 設定編碼
                        StandardErrorEncoding = Encoding.UTF8,
                        WorkingDirectory = Path.GetDirectoryName(script) // 設定工作目錄
                        //這三個設定可以顯著降低「第一次成功、第二次掛掉」的情況
                        //Environment = { { "PYTHONIOENCODING", "utf-8" }, { "KMP_DUPLICATE_LIB_OK", "TRUE" }, { "OMP_NUM_THREADS", "1" } } // 設定 Python 輸出編碼
                    };

                    psi.ArgumentList.Add(script);
                    psi.ArgumentList.Add(imagePath);

                    //這三個設定可以顯著降低「第一次成功、第二次掛掉」的情況
                    psi.Environment["PYTHONIOENCODING"] = "utf-8";
                    psi.Environment["KMP_DUPLICATE_LIB_OK"] = "TRUE";
                    psi.Environment["OMP_NUM_THREADS"] = "1";

                    using (var process = Process.Start(psi))
                    {
                        Console.WriteLine($"Python 進程已啟動，PID: {process.Id}");
                        
                        // 使用 Task 來同時讀取標準輸出和錯誤輸出，避免死鎖
                        var outputTask = process.StandardOutput.ReadToEndAsync();
                        var errorTask = process.StandardError.ReadToEndAsync();
                        
                        // 等待進程結束，設定較長的超時時間來確保OCR處理完成
                        bool finished = await Task.Run(() => process.WaitForExit(Setting.OcrExecTimeOut)); // 30秒超時，確保OCR處理完成
                        
                        if (!finished)
                        {
                            Console.WriteLine("Python 腳本執行超時，正在終止進程...");
                            try
                            {
                                process.Kill();
                                // 強制等待進程被終止
                                await Task.Run(() => process.WaitForExit(5000));
                                Console.WriteLine("進程已被強制終止");
                            }
                            catch (Exception killEx)
                            {
                                Console.WriteLine($"終止進程時發生錯誤: {killEx.Message}");
                            }
                        }
                        
                        Console.WriteLine($"Python 進程退出代碼: {process.ExitCode}");
                        
                        // 等待輸出讀取完成
                        string output = "";
                        string error = "";
                        
                        try
                        {
                            // 等待輸出讀取完成，設定較長的超時時間確保完整讀取
                            var outputTimeout = Task.Delay(Setting.OcrExecTimeOut); // 10秒超時，確保完整讀取OCR結果
                            var completedTask = await Task.WhenAny(outputTask, outputTimeout);
                            
                            if (completedTask == outputTask)
                            {
                                //ocr 結果
                                output = await outputTask;
                                
                                Console.WriteLine($"標準輸出讀取完成，長度: {output?.Length ?? 0}");
                            }
                            else
                            {
                                Console.WriteLine("讀取標準輸出超時");
                                output = "";
                            }
                        }
                        catch (Exception outputEx)
                        {
                            Console.WriteLine($"讀取標準輸出時發生錯誤: {outputEx.Message}");
                            output = "";
                        }
                        
                        try
                        {
                            // 等待錯誤輸出讀取完成，設定較長的超時時間
                            var errorTimeout = Task.Delay(10000); // 10秒超時，確保完整讀取錯誤訊息
                            var completedErrorTask = await Task.WhenAny(errorTask, errorTimeout);
                            
                            if (completedErrorTask == errorTask)
                            {
                                error = await errorTask;
                                Console.WriteLine($"錯誤輸出讀取完成，長度: {error?.Length ?? 0}");
                            }
                            else
                            {
                                Console.WriteLine("讀取錯誤輸出超時");
                                error = "";
                            }
                        }
                        catch (Exception errorEx)
                        {
                            Console.WriteLine($"讀取錯誤輸出時發生錯誤: {errorEx.Message}");
                            error = "";
                        }
                        
                        if (!string.IsNullOrEmpty(error))
                        {
                            Console.WriteLine($"Python 錯誤輸出: {error}");
                        }
                        
                        if (!string.IsNullOrEmpty(output))
                        {
                            Console.WriteLine($"OCR Result: {output}");
                            
                            // 解析 OCR 結果，尋找包含'皮訂單'的文本並獲取下一個文本作為訂單號碼
                            try
                            {
                                var ocrResults = JsonSerializer.Deserialize<List<OcrResult>>(output);
                                if (ocrResults != null && ocrResults.Count > 0)
                                {
                                    Console.WriteLine($"成功識別到 {ocrResults.Count} 個文字區塊");
                                    
                                    // 如果還沒有找到訂單號，則嘗試從OCR結果中解析
                                    if (string.IsNullOrEmpty(orderNumber))
                                    {
                                        for (int i = 0; i < ocrResults.Count; i++)
                                        {
                                            try
                                            {
                                                // 獲取當前文本
                                                var currentText = ocrResults[i]?.Text ?? "";

                                                //檢查是否包含'皮訂單'或同時包含"皮"、"單"、"號"三個字
                                                if (!string.IsNullOrEmpty(currentText) &&
                                                    (currentText.Contains("皮訂單") ||
                                                     (currentText.Contains("皮") && currentText.Contains("單") && currentText.Contains("號"))))
                                                {
                                                    Console.WriteLine($"找到符合條件的文本: {currentText}");
                                                    
                                                    // 檢查是否有下一個文本
                                                    if (i + 1 < ocrResults.Count)
                                                    {
                                                        var nextText = ocrResults[i + 1]?.Text ?? "";
                                                        if (!string.IsNullOrEmpty(nextText))
                                                        {
                                                            orderNumber = nextText.Trim();
                                                            Console.WriteLine($"從 PDF 中找到訂單號碼: {orderNumber}");
                                                            break;
                                                        }
                                                    }
                                                }
                                            }
                                            catch (Exception itemEx)
                                            {
                                                Console.WriteLine($"處理OCR項目時發生錯誤: {itemEx.Message}");
                                                continue;
                                            }
                                        }
                                        
                                        if (string.IsNullOrEmpty(orderNumber))
                                        {
                                            Console.WriteLine("未找到符合條件的文本或無法獲取訂單號，嘗試使用新的OCR結果處理方法");
                                            
                                            // 使用新的OCR結果處理方法
                                            try
                                            {
                                                var (bestOrderNumber, allMatches) = ProcessOCRResultsWithImmediateMatching(ocrResults.Cast<dynamic>().ToList(), 0.3);
                                                if (!string.IsNullOrEmpty(bestOrderNumber))
                                                {
                                                    orderNumber = bestOrderNumber;
                                                    Console.WriteLine($"使用新方法找到訂單號碼: {orderNumber}");
                                                }
                                            }
                                            catch (Exception newMethodEx)
                                            {
                                                Console.WriteLine($"使用新OCR處理方法時發生錯誤: {newMethodEx.Message}");
                                            }
                                        }
                                    }
                                }
                            }
                            catch (Exception jsonEx)
                            {
                                Console.WriteLine($"解析 JSON 結果時發生錯誤: {jsonEx.Message}");
                            }
                        }
                        else
                        {
                            Console.WriteLine("Python 腳本沒有輸出任何內容");
                        }
                    }
                }

                Console.WriteLine($"PDF 直接 OCR 處理完成: {Path.GetFileName(splitPdfFilePath)}");
                
                // 確保文件句柄完全釋放
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                
                // 等待一小段時間確保檔案句柄釋放
                await Task.Delay(200);
                
                // 使用 OCR 提取的訂單號碼重新命名 PDF 檔案
                string renamedFilePath = await RenamePdfFile_jacktest(Enums.TranspotChannel.全家, splitPdfFilePath, originalPdfFileName, orderNumber);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"轉換 PDF 為圖片時發生錯誤: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"轉換 PDF 為圖片時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 從已匹配的 OCR 結果中提取最佳訂單號碼
        /// </summary>
        /// <param name="filteredResults">已過濾和匹配的 OCR 結果</param>
        /// <returns>提取到的訂單號碼，如果未找到則返回 null</returns>
        private static string ExtractBestOrderNumberFromMatchedResults(List<(string text, double confidence, List<(string orderNumber, string description, int priority)> matchedOrders)> filteredResults)
        {
            try
            {
                LogOCRProcessing("INFO", $"開始從已匹配結果中提取最佳訂單號碼", $"總結果數: {filteredResults.Count}");
                
                // 收集所有匹配到的訂單號碼
                var allMatchedOrders = new List<(string orderNumber, string description, int priority, double confidence)>();
                
                foreach (var (text, confidence, matchedOrders) in filteredResults)
                {
                    foreach (var (orderNumber, description, priority) in matchedOrders)
                    {
                        allMatchedOrders.Add((orderNumber, description, priority, confidence));
                    }
                }
                
                if (allMatchedOrders.Count == 0)
                {
                    LogOCRProcessing("WARN", "沒有找到任何匹配的訂單號碼");
                    return null;
                }
                
                // 按優先級和信心度排序，選擇最佳結果
                var bestMatch = allMatchedOrders
                    .OrderBy(x => x.priority)  // 優先級越小越好
                    .ThenByDescending(x => x.confidence)  // 信心度越高越好
                    .First();
                
                LogOCRProcessing("SUCCESS", $"選擇最佳匹配", $"{bestMatch.description} = {bestMatch.orderNumber}, 優先級: {bestMatch.priority}, 信心度: {bestMatch.confidence:F3}");
                return bestMatch.orderNumber;
            }
            catch (Exception ex)
            {
                LogOCRProcessing("ERROR", $"從已匹配結果提取訂單號碼時發生錯誤", ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 處理 OCR 結果並立即進行訂單號碼匹配（新版本，推薦使用）
        /// </summary>
        /// <param name="ocrResults">OCR 識別結果</param>
        /// <param name="minConfidence">最小信心度閾值</param>
        /// <returns>處理結果，包含所有匹配到的訂單號碼和最佳選擇</returns>
        public static (string bestOrderNumber, List<(string orderNumber, string description, int priority, double confidence)> allMatches) ProcessOCRResultsWithImmediateMatching(List<dynamic> ocrResults, double minConfidence = 0.3)
        {
            try
            {
                LogOCRProcessing("INFO", $"開始處理 OCR 結果並立即進行匹配", $"總數: {ocrResults.Count}, 最小信心度: {minConfidence:F2}");
                
                // 過濾和匹配 OCR 結果
                var filteredResults = FilterAndCleanOCRResults(ocrResults, minConfidence);
                
                if (filteredResults.Count == 0)
                {
                    LogOCRProcessing("WARN", "沒有有效的 OCR 結果可供分析");
                    return (null, new List<(string, string, int, double)>());
                }
                
                // 收集所有匹配到的訂單號碼
                var allMatches = new List<(string orderNumber, string description, int priority, double confidence)>();
                
                foreach (var (text, confidence, matchedOrders) in filteredResults)
                {
                    foreach (var (orderNumber, description, priority) in matchedOrders)
                    {
                        allMatches.Add((orderNumber, description, priority, confidence));
                    }
                }
                
                // 選擇最佳訂單號碼
                string bestOrderNumber = null;
                if (allMatches.Count > 0)
                {
                    var bestMatch = allMatches
                        .OrderBy(x => x.priority)  // 優先級越小越好
                        .ThenByDescending(x => x.confidence)  // 信心度越高越好
                        .First();
                    
                    bestOrderNumber = bestMatch.orderNumber;
                    LogOCRProcessing("SUCCESS", $"選擇最佳訂單號碼", $"{bestMatch.description}: {bestOrderNumber}, 優先級: {bestMatch.priority}, 信心度: {bestMatch.confidence:F3}");
                }
                else
                {
                    LogOCRProcessing("WARN", "沒有找到任何匹配的訂單號碼");
                }
                
                LogOCRProcessing("INFO", $"OCR 結果處理完成", $"總匹配數: {allMatches.Count}, 最佳訂單號碼: {bestOrderNumber ?? "無"}");
                return (bestOrderNumber, allMatches);
            }
            catch (Exception ex)
            {
                LogOCRProcessing("ERROR", $"處理 OCR 結果時發生錯誤", ex.Message);
                return (null, new List<(string, string, int, double)>());
            }
        }

        /// <summary>
        /// 從 OCR 結果中提取訂單號碼（舊版本，保持向後兼容）
        /// </summary>
        /// <param name="ocrResults">OCR 識別結果</param>
        /// <returns>提取到的訂單號碼，如果未找到則返回 null</returns>
        private static string ExtractOrderNumberFromOCRResults(List<dynamic> ocrResults)
        {
            try
            {
                LogOCRProcessing("INFO", $"開始分析 OCR 結果（使用新流程）", $"總數: {ocrResults.Count}");
                
                // 使用新的過濾和匹配流程
                var filteredResults = FilterAndCleanOCRResults(ocrResults, 0.3);
                
                if (filteredResults.Count == 0)
                {
                    LogOCRProcessing("WARN", "沒有有效的 OCR 結果可供分析");
                    return null;
                }
                
                // 從已匹配的結果中提取最佳訂單號碼
                return ExtractBestOrderNumberFromMatchedResults(filteredResults);
            }
            catch (Exception ex)
            {
                LogOCRProcessing("ERROR", $"從 OCR 結果提取訂單號碼時發生錯誤", ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 預處理 OCR 文字，修正常見的識別錯誤
        /// </summary>
        /// <param name="text">原始 OCR 文字</param>
        /// <returns>處理後的文字</returns>
        private static string PreprocessOCRText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            string processedText = text;
            Console.WriteLine($"[OCR預處理] 原始文字: '{text}'");

            // 修正常見的 OCR 識別錯誤
            var corrections = new Dictionary<string, string>
            {
                // 蝦皮相關錯誤 - 擴展更多可能的識別錯誤
                { "级皮", "蝦皮" },           // 「蝦」被識別為「级」
                { "级皮訂單", "蝦皮訂單" },
                { "级皮訂單編號", "蝦皮訂單編號" },
                { "级皮訂單號碼", "蝦皮訂單號碼" },
                { "瑕皮", "蝦皮" },           // 「蝦」被識別為「瑕」
                { "瑕皮訂單", "蝦皮訂單" },
                { "瑕皮訂單編號", "蝦皮訂單編號" },
                { "瑕皮訂單號碼", "蝦皮訂單號碼" },
                { "暇皮", "蝦皮" },           // 「蝦」被識別為「暇」
                { "暇皮訂單", "蝦皮訂單" },
                { "暇皮訂單編號", "蝦皮訂單編號" },
                { "暇皮訂單號碼", "蝦皮訂單號碼" },
                { "假皮", "蝦皮" },           // 「蝦」被識別為「假」
                { "假皮訂單", "蝦皮訂單" },
                { "假皮訂單編號", "蝦皮訂單編號" },
                { "假皮訂單號碼", "蝦皮訂單號碼" },
                { "霞皮", "蝦皮" },           // 「蝦」被識別為「霞」
                { "霞皮訂單", "蝦皮訂單" },
                { "霞皮訂單編號", "蝦皮訂單編號" },
                { "霞皮訂單號碼", "蝦皮訂單號碼" },
                
                // 編號相關錯誤 - 擴展更多可能的識別錯誤
                { "编號", "編號" },           // 「編」被識別為「编」
                { "訂單编號", "訂單編號" },
                { "訂單号碼", "訂單號碼" },
                { "豪商编號", "豪商編號" },
                { "蝦皮訂單编號", "蝦皮訂單編號" },
                { "级皮訂單编號", "蝦皮訂單編號" },
                { "瑕皮訂單编號", "蝦皮訂單編號" },
                { "暇皮訂單编號", "蝦皮訂單編號" },
                { "假皮訂單编號", "蝦皮訂單編號" },
                { "霞皮訂單编號", "蝦皮訂單編號" },
                { "編号", "編號" },           // 「號」被識別為「号」
                { "訂單編号", "訂單編號" },
                { "訂單号碼", "訂單號碼" },
                { "豪商編号", "豪商編號" },
                
                // 訂單相關錯誤
                { "訂单", "訂單" },           // 「單」被識別為「单」
                { "訂单編號", "訂單編號" },
                { "訂单号碼", "訂單號碼" },
                { "蝦皮訂单", "蝦皮訂單" },
                { "级皮訂单", "蝦皮訂單" },
                { "瑕皮訂单", "蝦皮訂單" },
                { "暇皮訂单", "蝦皮訂單" },
                { "假皮訂单", "蝦皮訂單" },
                { "霞皮訂单", "蝦皮訂單" },
                
                // 豪商相關錯誤
                { "豪商", "豪商" },
                { "豪商編號", "豪商編號" },
                { "豪商编號", "豪商編號" },
                { "豪商編号", "豪商編號" },
                { "豪商编号", "豪商編號" },
                
                // 其他常見錯誤
                { "訂單編號", "訂單編號" },    // 確保使用正確的冒號
                { "訂單號碼", "訂單號碼" },
                { "豪商編號", "豪商編號" },
                
                // 數字和字母的常見錯誤
                { "O", "0" },  // 字母 O 被識別為數字 0
                { "I", "1" },  // 字母 I 被識別為數字 1
                { "S", "5" },  // 字母 S 被識別為數字 5
                { "B", "8" },  // 字母 B 被識別為數字 8
                { "l", "1" },  // 小寫字母 l 被識別為數字 1
                { "o", "0" },  // 小寫字母 o 被識別為數字 0
                
                // 標點符號錯誤
                { "：", ":" },  // 中文冒號轉英文冒號
                { "，", "," },  // 中文逗號轉英文逗號
                { "。", "." },  // 中文句號轉英文句號
                { "；", ";" },  // 中文分號轉英文分號
                
                // 移除多餘的空格和特殊字符
                { "  ", " " },   // 雙空格轉單空格
                { "\t", " " },   // Tab 轉空格
                { "\r", "" },    // 移除回車符
                { "\n", " " },   // 換行符轉空格
                { "　", " " },   // 全形空格轉半形空格
            };

            // 應用修正
            foreach (var correction in corrections)
            {
                if (processedText.Contains(correction.Key))
                {
                    string beforeReplace = processedText;
                    processedText = processedText.Replace(correction.Key, correction.Value);
                    if (beforeReplace != processedText)
                    {
                        Console.WriteLine($"[OCR預處理] 修正: '{correction.Key}' → '{correction.Value}'");
                    }
                }
            }

            // 移除前後空白
            processedText = processedText.Trim();

            // 移除多餘的連續空格
            while (processedText.Contains("  "))
            {
                processedText = processedText.Replace("  ", " ");
            }

            Console.WriteLine($"[OCR預處理] 處理後文字: '{processedText}'");
            return processedText;
        }

        /// <summary>
        /// 智能文字清理和格式化
        /// </summary>
        /// <param name="text">原始文字</param>
        /// <returns>清理和格式化後的文字</returns>
        private static string SmartTextCleaning(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            string cleanedText = text;
            Console.WriteLine($"[文字清理] 原始文字: '{cleanedText}'");

            // 1. 移除多餘的空白字符
            cleanedText = Regex.Replace(cleanedText, @"\s+", " ");

            // 2. 修正常見的標點符號錯誤
            cleanedText = cleanedText.Replace("：", ":")
                                   .Replace("，", ",")
                                   .Replace("。", ".")
                                   .Replace("；", ";")
                                   .Replace("！", "!")
                                   .Replace("？", "?");

            // 3. 修正常見的數字和字母混淆
            var numberLetterCorrections = new Dictionary<string, string>
            {
                { "O", "0" },  // 大寫 O 轉數字 0
                { "I", "1" },  // 大寫 I 轉數字 1
                { "S", "5" },  // 大寫 S 轉數字 5
                { "B", "8" },  // 大寫 B 轉數字 8
                { "l", "1" },  // 小寫 l 轉數字 1
                { "o", "0" },  // 小寫 o 轉數字 0
            };

            foreach (var correction in numberLetterCorrections)
            {
                // 只在特定上下文中進行替換，避免誤替換
                if (IsInOrderNumberContext(cleanedText, correction.Key))
                {
                    cleanedText = cleanedText.Replace(correction.Key, correction.Value);
                    Console.WriteLine($"[文字清理] 數字字母修正: '{correction.Key}' → '{correction.Value}'");
                }
            }

            // 4. 移除前後空白
            cleanedText = cleanedText.Trim();

            // 5. 移除多餘的連續空格
            while (cleanedText.Contains("  "))
            {
                cleanedText = cleanedText.Replace("  ", " ");
            }

            Console.WriteLine($"[文字清理] 清理後文字: '{cleanedText}'");
            return cleanedText;
        }

        /// <summary>
        /// 記錄 OCR 處理日誌
        /// </summary>
        /// <param name="level">日誌級別</param>
        /// <param name="message">日誌訊息</param>
        /// <param name="data">相關數據</param>
        private static void LogOCRProcessing(string level, string message, object data = null)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            string logMessage = $"[{timestamp}] [{level}] {message}";
            
            if (data != null)
            {
                logMessage += $" | 數據: {data}";
            }
            
            Console.WriteLine(logMessage);
            
            // 可以根據需要將日誌寫入文件
            // File.AppendAllText("ocr_processing.log", logMessage + Environment.NewLine);
        }

        /// <summary>
        /// 檢查字符是否在訂單號碼的上下文中（用於智能替換）
        /// </summary>
        /// <param name="text">文字內容</param>
        /// <param name="character">要檢查的字符</param>
        /// <returns>是否在訂單號碼上下文中</returns>
        private static bool IsInOrderNumberContext(string text, string character)
        {
            // 如果文字包含訂單相關關鍵字，則認為是訂單號碼上下文
            var orderKeywords = new[] { "訂單", "編號", "號碼", "蝦皮", "豪商", "7-11", "萊爾富", "店到店" };
            
            foreach (var keyword in orderKeywords)
            {
                if (text.Contains(keyword))
                {
                    return true;
                }
            }

            // 如果文字主要由數字和字母組成，也可能是訂單號碼
            if (Regex.IsMatch(text, @"^[A-Za-z0-9\s\-_\.:：]+$"))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 智能過濾和整理 OCR 結果，並立即進行訂單號碼模式匹配
        /// </summary>
        /// <param name="ocrResults">原始 OCR 結果</param>
        /// <param name="minConfidence">最小信心度閾值</param>
        /// <returns>過濾和整理後的 OCR 結果，包含匹配到的訂單號碼</returns>
        private static List<(string text, double confidence, List<(string orderNumber, string description, int priority)> matchedOrders)> FilterAndCleanOCRResults(List<dynamic> ocrResults, double minConfidence = 0.3)
        {
            var filteredResults = new List<(string text, double confidence, List<(string orderNumber, string description, int priority)> matchedOrders)>();
            
            LogOCRProcessing("INFO", $"開始過濾 {ocrResults.Count} 個 OCR 結果", $"最小信心度: {minConfidence:F2}");
            
            // 定義多種訂單號碼的正則表達式模式，按優先級排序
            var patterns = new List<(string pattern, string description, int priority)>
            {
                // 高優先級 - 蝦皮訂單編號（全家便利商店）- 處理 OCR 識別錯誤
                (@"蝦皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號", 1),
                (@"蝦皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼", 1),
                (@"级皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(OCR修正)", 1), // OCR 把「蝦」識別為「级」
                (@"级皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(OCR修正)", 1),
                (@"瑕皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(OCR修正)", 1), // OCR 把「蝦」識別為「瑕」
                (@"瑕皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(OCR修正)", 1),
                (@"暇皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(OCR修正)", 1), // OCR 把「蝦」識別為「暇」
                (@"暇皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(OCR修正)", 1),
                (@"假皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(OCR修正)", 1), // OCR 把「蝦」識別為「假」
                (@"假皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(OCR修正)", 1),
                (@"霞皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(OCR修正)", 1), // OCR 把「蝦」識別為「霞」
                (@"霞皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(OCR修正)", 1),
                (@"[蝦级瑕暇假霞]皮訂單編號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(模糊匹配)", 1), // 模糊匹配
                (@"[蝦级瑕暇假霞]皮訂單號碼[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單號碼(模糊匹配)", 1),
                
                // 編號 OCR 錯誤修正
                (@"蝦皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1), // 「編」被識別為「编」
                (@"级皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1),
                (@"瑕皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1),
                (@"暇皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1),
                (@"假皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1),
                (@"霞皮訂單编號[:：]\s*([A-Za-z0-9]+)", "蝦皮訂單編號(編號修正)", 1),
                (@"訂單编號[:：]\s*([A-Za-z0-9]+)", "訂單編號(編號修正)", 3),
                (@"豪商编號[:：]\s*([A-Za-z0-9]+)", "豪商編號(編號修正)", 2),
                
                // 高優先級 - 豪商編號
                (@"豪商編號[:：]\s*([A-Za-z0-9]+)", "豪商編號", 2),
                
                // 中優先級 - 一般訂單編號
                (@"訂單編號[:：]\s*([A-Za-z0-9]+)", "訂單編號", 3),
                (@"訂單號碼[:：]\s*([A-Za-z0-9]+)", "訂單號碼", 3),
                
                // 7-11
                (@"寄貨訂單編號[:：]\s*([A-Za-z0-9]+)", "7-11寄貨訂單編號", 4),
                (@"7[_-]?11.*?訂單編號[:：]\s*([A-Za-z0-9]+)", "7-11訂單編號", 4),
                
                // 萊爾富
                (@"萊爾富.*?訂單編號[:：]\s*([A-Za-z0-9]+)", "萊爾富訂單編號", 5),
                (@"萊爾富.*?訂單號碼[:：]\s*([A-Za-z0-9]+)", "萊爾富訂單號碼", 5),
                
                // 店到店
                (@"店到店.*?訂單編號[:：]\s*([A-Za-z0-9]+)", "店到店訂單編號", 6),
                (@"店到店.*?訂單號碼[:：]\s*([A-Za-z0-9]+)", "店到店訂單號碼", 6)
            };
            
            foreach (var result in ocrResults)
            {
                try
                {
                    string text = "";
                    double confidence = 0.0;
                    
                    if (result is OcrResult ocrResult)
                    {
                        text = ocrResult.Text ?? "";
                        confidence = ocrResult.Score;
                    }
                    else if (result is System.Text.Json.JsonElement jsonElement)
                    {
                        if (jsonElement.TryGetProperty("text", out var textElement))
                        {
                            text = textElement.GetString() ?? "";
                        }
                        // 嘗試讀取 "score" 或 "confidence" 屬性
                        if (jsonElement.TryGetProperty("score", out var scoreElement))
                        {
                            confidence = scoreElement.GetDouble();
                        }
                        else if (jsonElement.TryGetProperty("confidence", out var confidenceElement))
                        {
                            confidence = confidenceElement.GetDouble();
                        }
                    }
                    else
                    {
                        text = result?.ToString() ?? "";
                        confidence = 1.0; // 如果沒有信心度資訊，設為 100%
                    }

                    if (string.IsNullOrEmpty(text))
                        continue;

                    // 信心度過濾
                    if (confidence < minConfidence)
                    {
                        LogOCRProcessing("WARN", $"跳過低信心度結果", $"文字: '{text}', 信心度: {confidence:F3} < {minConfidence:F2}");
                        continue;
                    }

                    // 文字預處理和智能清理
                    string processedText = PreprocessOCRText(text);
                    processedText = SmartTextCleaning(processedText);
                    
                    // 長度過濾 - 太短或太長的文字可能不是有效的訂單資訊
                    if (processedText.Length < 3 || processedText.Length > 100)
                    {
                        LogOCRProcessing("WARN", $"跳過長度異常結果", $"文字: '{processedText}', 長度: {processedText.Length}");
                        continue;
                    }

                    // 內容過濾 - 跳過明顯無效的內容
                    if (IsInvalidOCRContent(processedText))
                    {
                        LogOCRProcessing("WARN", $"跳過無效內容", $"文字: '{processedText}'");
                        continue;
                    }

                    // 立即進行訂單號碼模式匹配
                    var matchedOrders = new List<(string orderNumber, string description, int priority)>();
                    
                    foreach (var (pattern, description, priority) in patterns)
                    {
                        var match = Regex.Match(processedText, pattern);
                        if (match.Success)
                        {
                            string orderNumber = match.Groups[1].Value.Trim();
                            
                            // 驗證訂單號碼格式
                            if (IsValidOrderNumber(orderNumber))
                            {
                                matchedOrders.Add((orderNumber, description, priority));
                                LogOCRProcessing("SUCCESS", $"立即匹配到訂單號碼", $"{description}: {orderNumber}, 信心度: {confidence:F3}, 優先級: {priority}");
                            }
                        }
                    }

                    filteredResults.Add((processedText, confidence, matchedOrders));
                    LogOCRProcessing("INFO", $"保留有效結果", $"文字: '{processedText}', 信心度: {confidence:F3}, 匹配到 {matchedOrders.Count} 個訂單號碼");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[OCR過濾] 處理結果時發生錯誤: {ex.Message}");
                }
            }
            
            // 統計所有匹配到的訂單號碼
            var allMatchedOrders = filteredResults.SelectMany(x => x.matchedOrders).ToList();
            LogOCRProcessing("INFO", $"過濾完成", $"保留 {filteredResults.Count} 個有效結果，總共匹配到 {allMatchedOrders.Count} 個訂單號碼");
            
            return filteredResults;
        }

        /// <summary>
        /// 檢查 OCR 內容是否為無效內容
        /// </summary>
        /// <param name="text">要檢查的文字</param>
        /// <returns>是否為無效內容</returns>
        private static bool IsInvalidOCRContent(string text)
        {
            if (string.IsNullOrEmpty(text))
                return true;

            // 檢查是否只包含特殊字符或數字
            if (Regex.IsMatch(text, @"^[^\w\u4e00-\u9fff]+$"))
                return true;

            // 檢查是否包含明顯的 OCR 錯誤模式
            var invalidPatterns = new[]
            {
                @"^[0-9\s\-_\.]+$",  // 只包含數字和分隔符
                @"^[a-zA-Z\s]+$",    // 只包含英文字母和空格
                @"^[^\w\u4e00-\u9fff]{3,}$", // 只包含特殊字符
                @"^.{1,2}$",         // 太短的文字
            };

            foreach (var pattern in invalidPatterns)
            {
                if (Regex.IsMatch(text, pattern))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 驗證訂單號碼格式是否有效
        /// </summary>
        /// <param name="orderNumber">訂單號碼</param>
        /// <returns>是否為有效的訂單號碼格式</returns>
        private static bool IsValidOrderNumber(string orderNumber)
        {
            if (string.IsNullOrEmpty(orderNumber))
                return false;

            // 移除空白字符
            orderNumber = orderNumber.Trim();

            // 檢查長度（一般訂單號碼在 8-20 位之間）
            if (orderNumber.Length < 8 || orderNumber.Length > 20)
                return false;

            // 檢查是否包含有效的字符（字母和數字）
            if (!Regex.IsMatch(orderNumber, @"^[A-Za-z0-9]+$"))
                return false;

            // 排除明顯無效的號碼（如純數字且過短）
            if (Regex.IsMatch(orderNumber, @"^\d{1,7}$"))
                return false;

            return true;
        }
    }
}
