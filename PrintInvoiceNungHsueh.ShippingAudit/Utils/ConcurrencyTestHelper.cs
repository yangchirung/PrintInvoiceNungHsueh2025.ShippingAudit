using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Threading;

namespace PrintInvoiceNungHsueh.ShippingAudit.Utils
{
    /// <summary>
    /// 並行處理測試輔助類別
    /// </summary>
    public static class ConcurrencyTestHelper
    {
        /// <summary>
        /// 測試並行處理的穩定性
        /// </summary>
        /// <param name="testFiles">測試檔案列表</param>
        /// <param name="maxConcurrency">最大並行數</param>
        /// <returns>測試結果統計</returns>
        public static async Task<(int successCount, int failureCount, List<string> failedFiles)> TestConcurrencyProcessing(
            List<string> testFiles, 
            int maxConcurrency = 2)
        {
            var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
            var tasks = new List<Task<bool>>();
            var failedFiles = new List<string>();
            var successCount = 0;
            var failureCount = 0;

            Console.WriteLine($"開始並行測試，檔案數: {testFiles.Count}, 最大並行數: {maxConcurrency}");

            foreach (var filePath in testFiles)
            {
                var task = TestSingleFileProcessing(filePath, semaphore);
                tasks.Add(task);
            }

            // 等待所有任務完成
            var results = await Task.WhenAll(tasks);

            // 統計結果
            foreach (var result in results)
            {
                if (result)
                {
                    successCount++;
                }
                else
                {
                    failureCount++;
                }
            }

            Console.WriteLine($"並行測試完成 - 成功: {successCount}, 失敗: {failureCount}");
            return (successCount, failureCount, failedFiles);
        }

        /// <summary>
        /// 測試單一檔案處理
        /// </summary>
        private static async Task<bool> TestSingleFileProcessing(string filePath, SemaphoreSlim semaphore)
        {
            await semaphore.WaitAsync();
            try
            {
                Console.WriteLine($"開始測試處理檔案: {Path.GetFileName(filePath)}");
                
                // 模擬處理時間
                await Task.Delay(1000 + new Random().Next(500, 2000));
                
                // 模擬隨機失敗（10%機率）
                bool success = new Random().NextDouble() > 0.1;
                
                if (success)
                {
                    Console.WriteLine($"成功處理檔案: {Path.GetFileName(filePath)}");
                }
                else
                {
                    Console.WriteLine($"處理失敗檔案: {Path.GetFileName(filePath)}");
                }
                
                return success;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"處理檔案 {Path.GetFileName(filePath)} 時發生錯誤: {ex.Message}");
                return false;
            }
            finally
            {
                semaphore.Release();
            }
        }

        /// <summary>
        /// 生成測試檔案列表
        /// </summary>
        public static List<string> GenerateTestFiles(int count)
        {
            var testFiles = new List<string>();
            var basePath = @"C:\temp\test_pdf_files";
            
            // 確保測試目錄存在
            if (!Directory.Exists(basePath))
            {
                Directory.CreateDirectory(basePath);
            }

            for (int i = 1; i <= count; i++)
            {
                var fileName = $"test_全家_{i:D3}_Page_001.pdf";
                var filePath = Path.Combine(basePath, fileName);
                testFiles.Add(filePath);
            }

            return testFiles;
        }
    }
}
