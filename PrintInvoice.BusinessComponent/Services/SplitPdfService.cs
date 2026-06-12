using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using PrintInvoice.Core;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// SplitPdf 查詢結果模型
    /// </summary>
    public class SplitPdfQueryResult
    {
        /// <summary>
        /// 拆解日期
        /// </summary>
        public DateTime SplitDate { get; set; }

        /// <summary>
        /// 通路
        /// </summary>
        public string TranspotChannel { get; set; }

        public string OriginalFileName { get; set; }

        public string SplitFileName { get; set; }

        /// <summary>
        /// 總筆數
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// 成功筆數 (Result = Y)
        /// </summary>
        public int SuccessCount { get; set; }

        /// <summary>
        /// 失敗筆數 (Result = N)
        /// </summary>
        public int FailureCount { get; set; }
    }

    /// <summary>
    /// SplitPdf 詳細查詢結果模型 (用於 GetSplitPdfStatistics_2Async)
    /// </summary>
    public class SplitPdfDetailResult
    {
        /// <summary>
        /// Id
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 拆解日期
        /// </summary>
        public DateTime SplitDate { get; set; }

        /// <summary>
        /// 通路
        /// </summary>
        public string TranspotChannel { get; set; }

        /// <summary>
        /// 原始檔名
        /// </summary>
        public string OriginalFileName { get; set; }

        /// <summary>
        /// 拆解後訂單號碼檔名
        /// </summary>
        public string SplitFileName { get; set; }

        /// <summary>
        /// 拆解結果 (Y/N)
        /// </summary>
        public string Result { get; set; }

        /// <summary>
        /// 客戶參考號
        /// </summary>
        public string Cs_Ref { get; set; }

        /// <summary>
        /// 檔案路徑
        /// </summary>
        public string FilePath { get; set; }
    }

    /// <summary>
    /// 託運單拆解與揀貨單匯入統計結果模型
    /// </summary>
    public class ShippingAuditStatisticsResult
    {
        /// <summary>
        /// 匯入日期 (OrderM.CreatedTime)
        /// </summary>
        public DateTime ImportDate { get; set; }

        /// <summary>
        /// 拆解日期 (SplitPdf.SplitDate)
        /// </summary>
        public DateTime SplitDate { get; set; }

        /// <summary>
        /// 通路
        /// </summary>
        public string TranspotChannel { get; set; }

        /// <summary>
        /// 總筆數
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// 成功筆數 (Cs_Ref 不為空)
        /// </summary>
        public int SuccessCount { get; set; }

        /// <summary>
        /// 失敗筆數 (Cs_Ref 為空)
        /// </summary>
        public int FailureCount { get; set; }
    }

    /// <summary>
    /// 託運單拆解與揀貨單匯入詳細結果模型
    /// </summary>
    public class ShippingAuditDetailResult
    {
        /// <summary>
        /// 訂單號碼 (Cs_Ref)
        /// </summary>
        public string Cs_Ref { get; set; }

        /// <summary>
        /// 託運單檔名 (SplitFileName)
        /// </summary>
        public string SplitFileName { get; set; }

        /// <summary>
        /// 檔案路徑 (FilePath)
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 總筆數
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// 成功筆數
        /// </summary>
        public int SuccessCount { get; set; }

        /// <summary>
        /// 失敗筆數
        /// </summary>
        public int FailureCount { get; set; }
    }
    public class SplitPdfService : IDisposable
    {
        private readonly ShippingAuditContext _context;
        private bool _disposed = false;
        private const int MaxRetryCount = 3;
        private const int RetryDelayMs = 1000;

        public SplitPdfService()
        {
            _context = new ShippingAuditContext();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _context?.Dispose();
                _disposed = true;
            }
        }

        /// <summary>
        /// 執行帶重試的資料庫操作
        /// </summary>
        private async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation)
        {
            var lastException = new Exception();
            
            for (int i = 0; i <= MaxRetryCount; i++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    
                    // 檢查是否為暫時性錯誤
                    if (IsTransientException(ex) && i < MaxRetryCount)
                    {
                        await Task.Delay(RetryDelayMs * (i + 1)); // 指數退避
                        continue;
                    }
                    
                    throw;
                }
            }
            
            throw lastException;
        }

        /// <summary>
        /// 檢查是否為暫時性錯誤
        /// </summary>
        private bool IsTransientException(Exception ex)
        {
            // PostgreSQL 暫時性錯誤
            if (ex is NpgsqlException npgsqlEx)
            {
                // 連線相關錯誤
                switch (npgsqlEx.SqlState)
                {
                    case "08000": // 連線異常
                    case "08003": // 連線不存在
                    case "08006": // 連線失敗
                    case "08001": // 無法建立連線
                    case "08004": // 連線被拒絕
                    case "08007": // 連線異常終止
                        return true;
                }
            }
            
            // Entity Framework 暫時性錯誤
            if (ex is RetryLimitExceededException)
                return true;
                
            // 網路相關錯誤
            if (ex is TimeoutException || ex is TaskCanceledException)
                return true;
                
            // 包含暫時性錯誤關鍵字的訊息
            var message = ex.Message.ToLower();
            return message.Contains("timeout") || 
                   message.Contains("connection") || 
                   message.Contains("network") ||
                   message.Contains("transient");
        }

        //            "SplitDate"         timestamp NOT NULL DEFAULT now(),
        //"OriginalFileName"     varchar(100)  NOT NULL,
        //"SplitFileName"     varchar(100)  NOT NULL,
        //"TranspotChannel"     varchar(20)  NOT NULL,
        //"Cs_Ref"     varchar(30)  NOT NULL,
        //"Result"     varchar(1)  NOT NULL,
        //"FilePath"     varchar(200)  NOT NULL,

        //SplitDate / OriginalFileName / SplitFileName / TranspotChannel / Cs_Ref / Result / FilePath

        /// <summary>
        /// 新增或更新 SplitPdf 記錄
        /// </summary>
        /// <param name="splitDate">分割日期</param>
        /// <param name="originalFileName">原始檔案名稱</param>
        /// <param name="splitFileName">分割檔案名稱</param>
        /// <param name="transpotChannel">通路</param>
        /// <param name="cs_Ref">客戶參考號</param>
        /// <param name="result">結果</param>
        /// <param name="filePath">檔案路徑</param>
        /// <returns>操作是否成功</returns>
        public async Task<bool> UpsertSplitPdfAsync(DateTime splitDate, string originalFileName, string splitFileName, 
            string transpotChannel, string cs_Ref, string result, string filePath)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                using (var context = new ShippingAuditContext())
                {
                    try
                    {
                        // 檢查是否已存在相同的 SplitDate、Cs_Ref、splitFileName 組合
                        var existingRecord = await context.SplitPdf
                            .FirstOrDefaultAsync(x => x.SplitDate.Date == splitDate.Date 
                                                        && x.Cs_Ref == cs_Ref 
                                                        && x.SplitFileName == splitFileName);

                        if (existingRecord == null)
                        {
                            // 如果不存在，則新增記錄
                            var newRecord = new SplitPdf
                            {
                                SplitDate = splitDate,
                                OriginalFileName = originalFileName,
                                SplitFileName = splitFileName,
                                TranspotChannel = transpotChannel,
                                Cs_Ref = cs_Ref,
                                Result = result,
                                FilePath = filePath,
                                CreatedBy = "System", // 可以根據實際需求調整
                                CreatedTime = DateTime.Now,
                                UpdatedBy = "System", // 可以根據實際需求調整
                                UpdatedTime = DateTime.Now
                            };

                            context.SplitPdf.Add(newRecord);
                        }
                        else
                        {
                            // 如果已存在，則更新記錄
                            existingRecord.OriginalFileName = originalFileName;
                            existingRecord.SplitFileName = splitFileName;
                            existingRecord.TranspotChannel = transpotChannel;
                            existingRecord.Result = result;
                            existingRecord.FilePath = filePath;
                            existingRecord.UpdatedBy = "System"; // 可以根據實際需求調整
                            existingRecord.UpdatedTime = DateTime.Now;

                            context.SplitPdf.Update(existingRecord);
                        }

                        // 儲存變更
                        await context.SaveChangesAsync();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        // 記錄詳細錯誤日誌
                        var errorMessage = $"Error in UpsertSplitPdfAsync: {ex.Message}";
                        if (ex.InnerException != null)
                        {
                            errorMessage += $"\nInner Exception: {ex.InnerException.Message}";
                        }
                        LogService.Instance.LogError("SplitPdfService", errorMessage, ex);
                        
                        // 如果是暫時性錯誤，重新拋出以觸發重試機制
                        if (IsTransientException(ex))
                        {
                            throw;
                        }
                        
                        return false;
                    }
                }
            });
        }

        /// <summary>
        /// 查詢 SplitPdf 統計資料
        /// </summary>
        /// <param name="splitDate">拆解日期</param>
        /// <param name="transpotChannel">通路 (允許空值，表示全部)</param>
        /// <returns>按拆解日期和通路分組的統計資料</returns>
        public async Task<List<SplitPdfQueryResult>> GetSplitPdfStatisticsAsync(DateTime splitDate, string transpotChannel, string cs_ref)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                try
                {
                    var query = _context.SplitPdf
                        .Where(x => x.SplitDate.Date == splitDate.Date);

                    // 如果指定了通路，則加入通路篩選條件
                    if (!string.IsNullOrEmpty(transpotChannel))
                    {
                        query = query.Where(x => x.TranspotChannel == transpotChannel);
                    }

                    if (!string.IsNullOrEmpty(cs_ref))
                    {
                        query = query.Where(x => x.Cs_Ref.Contains(cs_ref));
                    }

                    var result = await query
                        .GroupBy(x => new { x.SplitDate.Date, x.TranspotChannel })
                        .Select(g => new SplitPdfQueryResult
                        {
                            SplitDate = g.Key.Date,
                            TranspotChannel = g.Key.TranspotChannel,
                            TotalCount = g.Count(),
                            SuccessCount = g.Count(x => x.Result == "Y"),
                            FailureCount = g.Count(x => x.Result == "N")
                        })
                        .OrderBy(x => x.SplitDate)
                        .ThenBy(x => x.TranspotChannel)
                        .ToListAsync();

                    return result;
                }
                catch (Exception ex)
                {
                    // 記錄詳細錯誤日誌
                    var errorMessage = $"Error in GetSplitPdfStatisticsAsync: {ex.Message}";
                    if (ex.InnerException != null)
                    {
                        errorMessage += $"\nInner Exception: {ex.InnerException.Message}";
                    }
                    LogService.Instance.LogError("SplitPdfService", errorMessage);
                    
                    // 如果是暫時性錯誤，重新拋出以觸發重試機制
                    if (IsTransientException(ex))
                    {
                        throw;
                    }
                    
                    return new List<SplitPdfQueryResult>();
                }
            });
        }

        /// <summary>
        /// 查詢 SplitPdf 統計資料
        /// </summary>
        /// <param name="splitDate">拆解日期</param>
        /// <param name="transpotChannel">通路 (允許空值，表示全部)</param>
        /// <returns>按拆解日期和通路和原始檔名分組的統計資料</returns>
        public async Task<List<SplitPdfQueryResult>> GetSplitPdfStatistics_1Async(DateTime splitDate, string transpotChannel, string cs_ref)
        {
            try
            {
                var query = _context.SplitPdf
                    .Where(x => x.SplitDate.Date == splitDate.Date);

                query = query.Where(x => x.TranspotChannel == transpotChannel);

                if (!string.IsNullOrEmpty(cs_ref))
                {                    
                    query = query.Where(x => x.Cs_Ref.Contains(cs_ref));
                }

                var result = await query
                    .GroupBy(x => new { x.SplitDate.Date, x.TranspotChannel, x.OriginalFileName })
                    .Select(g => new SplitPdfQueryResult
                    {
                        SplitDate = g.Key.Date,
                        TranspotChannel = g.Key.TranspotChannel,
                        OriginalFileName = g.Key.OriginalFileName,
                        TotalCount = g.Count(),
                        SuccessCount = g.Count(x => x.Result == "Y"),
                        FailureCount = g.Count(x => x.Result == "N")
                    })
                    .OrderBy(x => x.SplitDate)
                    .ThenBy(x => x.TranspotChannel)
                    .ToListAsync();

                return result;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in GetSplitPdfStatisticsAsync: {ex.Message}", ex);
                return new List<SplitPdfQueryResult>();
            }
        }

        /// <summary>
        /// 查詢 SplitPdf 詳細資料
        /// </summary>
        /// <param name="splitDate">拆解日期</param>
        /// <param name="transpotChannel">通路</param>
        /// <param name="originalFileName">原始檔名</param>
        /// <returns>拆解後訂單號碼檔名和拆解結果的詳細資料集</returns>
        public async Task<List<SplitPdfDetailResult>> GetSplitPdfStatistics_2Async(DateTime splitDate, string transpotChannel, string originalFileName, string cs_ref)
        {
            try
            {
                var query = _context.SplitPdf
                    .Where(x => x.SplitDate.Date == splitDate.Date);

                // 篩選通路
                if (!string.IsNullOrEmpty(transpotChannel))
                {
                    query = query.Where(x => x.TranspotChannel == transpotChannel);
                }

                // 篩選原始檔名
                if (!string.IsNullOrEmpty(originalFileName))
                {
                    query = query.Where(x => x.OriginalFileName == originalFileName);
                }

                if (!string.IsNullOrEmpty(cs_ref))
                {                    
                    query = query.Where(x => x.Cs_Ref.Contains(cs_ref));
                }

                var result = await query
                    .Select(x => new SplitPdfDetailResult
                    {
                        Id = x.Id,
                        SplitDate = x.SplitDate,
                        TranspotChannel = x.TranspotChannel,
                        OriginalFileName = x.OriginalFileName,
                        SplitFileName = x.SplitFileName,  // 拆解後訂單號碼檔名
                        Result = x.Result,                // 拆解結果
                        Cs_Ref = x.Cs_Ref,
                        FilePath = x.FilePath
                    })
                    .OrderBy(x => x.Result)
                    .ThenBy(x => x.SplitDate)
                    .ThenBy(x => x.TranspotChannel)
                    .ThenBy(x => x.OriginalFileName)
                    .ThenBy(x => x.SplitFileName)
                    .ToListAsync();

                return result;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in GetSplitPdfStatistics_2Async: {ex.Message}", ex);
                return new List<SplitPdfDetailResult>();
            }
        }

        /// <summary>
        /// 根據 ID 刪除 SplitPdf 記錄
        /// </summary>
        /// <param name="id">要刪除的記錄 ID</param>
        /// <returns>操作是否成功</returns>
        public async Task<bool> DeleteSplitPdfByIdAsync(int id)
        {
            try
            {
                var record = await _context.SplitPdf.FindAsync(id);
                if (record == null)
                {
                    return false; // 記錄不存在
                }

                _context.SplitPdf.Remove(record);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in DeleteSplitPdfByIdAsync: {ex.Message}", ex);
                return false;
            }
        }

        /// <summary>
        /// 根據 ID 更新 SplitPdf 記錄
        /// </summary>
        /// <param name="id">記錄 ID</param>
        /// <param name="splitFileName">拆解後訂單號碼檔名</param>
        /// <param name="oldCs_Ref">原始訂單號碼</param>
        /// <param name="newCs_Ref">新訂單號碼</param>
        /// <param name="filePath">檔案路徑</param>
        /// <param name="result">結果 (預設為 Y)</param>
        /// <returns>操作是否成功</returns>
        public async Task<bool> UpdateSplitPdfByIdAsync(int id, string splitFileName, string oldCs_Ref, string newCs_Ref, string filePath, string result = "Y")
        {
            try
            {
                //非管理者角色，無權限修改此類資料
                if (Setting.AccountType != Enums.AccountTypeEnum.Admin)
                    return false;

                var record = await _context.SplitPdf.Where(x => x.Id == id && x.Cs_Ref == oldCs_Ref).FirstOrDefaultAsync();
                if (record == null)
                {
                    return false; // 記錄不存在
                }

                // 更新欄位
                record.SplitFileName = splitFileName;
                record.Cs_Ref = newCs_Ref;
                record.FilePath = filePath;
                record.Result = result;
                record.UpdatedBy = Setting.Account; // 可以根據實際需求調整
                record.UpdatedTime = DateTime.Now;

                _context.SplitPdf.Update(record);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in UpdateSplitPdfByIdAsync: {ex.Message}", ex);
                return false;
            }
        }

        /// <summary>
        /// 查詢託運單拆解與揀貨單匯入統計資料
        /// </summary>
        /// <param name="splitDate">託運單拆解日期</param>
        /// <param name="importDate">揀貨單匯入日期</param>
        /// <param name="transpotChannel">通路 (允許空值，表示全部)</param>
        /// <param name="orderNumber">訂單號碼 (允許空值，表示全部)</param>
        /// <returns>按匯入日期、拆解日期和通路分組的統計資料</returns>
        public async Task<List<ShippingAuditStatisticsResult>> GetShippingAuditStatisticsAsync(DateTime splitDate, DateTime importDate, string transpotChannel = null, string cs_ref = null)
        {
            try
            {
                // 查詢 OrderM 資料，並使用子查詢檢查 SplitPdf 中的 Cs_Ref
                var query = from orderM in _context.OrderM
                           where orderM.CreatedTime.HasValue && orderM.CreatedTime.Value.Date == importDate.Date
                           select new
                           {
                               ImportDate = orderM.CreatedTime.Value,
                               TranspotChannel = orderM.TranspotChannel,
                               Cs_Ref = orderM.Cs_Ref,
                               // 子查詢：檢查 SplitPdf 中是否存在對應的 Cs_Ref
                               SplitPdfCs_Ref = _context.SplitPdf
                                   .Where(sp => sp.TranspotChannel == orderM.TranspotChannel
                                           && sp.Cs_Ref == orderM.Cs_Ref
                                           && sp.SplitDate.Date == splitDate.Date)
                                   .Select(sp => sp.Cs_Ref)
                                   .FirstOrDefault()
                           };

                // 如果指定了通路，則加入通路篩選條件
                if (!string.IsNullOrEmpty(transpotChannel))
                {
                    query = query.Where(x => x.TranspotChannel == transpotChannel);
                }
                else
                {
                    // 如果 transpotChannel 是空值，排除賣家宅配
                    //query = query.Where(x => x.TranspotChannel != "賣家宅配");
                }

                // 如果指定了訂單號碼，則加入訂單號碼篩選條件
                if (!string.IsNullOrEmpty(cs_ref))
                {
                    query = query.Where(x => x.Cs_Ref.Contains(cs_ref));
                }

                // 執行查詢並產生臨時資料集
                var tempData = await query.ToListAsync();

                // 產生資料集_tmp
                var tempResults = tempData.Select(x => new
                {
                    ImportDate = x.ImportDate,
                    SplitDate = splitDate, // 使用參數的拆解日期
                    TranspotChannel = x.TranspotChannel,
                    TotalCount = 1,
                    // 成功筆數：SplitPdf 中的 Cs_Ref 不為空，則為 1，否則為 0
                    SuccessCount = string.IsNullOrEmpty(x.SplitPdfCs_Ref) ? 0 : 1,
                    // 失敗筆數：SplitPdf 中的 Cs_Ref 為空，則為 1，否則為 0
                    FailureCount = string.IsNullOrEmpty(x.SplitPdfCs_Ref) ? 1 : 0
                }).ToList();

                // 按匯入日期、拆解日期、通路分組並統計
                var result = tempResults
                    .GroupBy(x => new { ImportDate = x.ImportDate.Date, SplitDate = x.SplitDate.Date, x.TranspotChannel })
                    .Select(g => new ShippingAuditStatisticsResult
                    {
                        ImportDate = g.Key.ImportDate,
                        SplitDate = g.Key.SplitDate,
                        TranspotChannel = g.Key.TranspotChannel,
                        TotalCount = g.Sum(x => x.TotalCount),
                        SuccessCount = g.Sum(x => x.SuccessCount),
                        FailureCount = g.Sum(x => x.FailureCount)
                    })
                    .OrderBy(x => x.ImportDate)
                    .ThenBy(x => x.SplitDate)
                    .ThenBy(x => x.TranspotChannel)
                    .ToList();

                return result;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in GetShippingAuditStatisticsAsync: {ex.Message}", ex);
                return new List<ShippingAuditStatisticsResult>();
            }
        }

        /// <summary>
        /// 根據訂單號碼和系統日查詢託運單PDF路徑
        /// </summary>
        /// <param name="csRef">訂單號碼</param>
        /// <param name="splitDate">系統日</param>
        /// <returns>PDF檔案路徑，如果找不到則返回null</returns>
        public async Task<string> GetShippingLabelPdfPathAsync(string csRef, DateTime splitDate)
        {
            #pragma warning disable CS8603 // 可能有 Null 參考傳回。
            return await ExecuteWithRetryAsync(async () =>
            {
                try
                {
                    var filePath = await _context.SplitPdf
                        .Where(x => x.Cs_Ref == csRef 
                                //&& x.SplitDate.Date == splitDate.Date 
                                && x.Result == "Y")
                        .Select(x => x.FilePath)
                        .FirstOrDefaultAsync();

                    if (string.IsNullOrEmpty(filePath))
                    {
                        throw new Exception($"訂單號碼 ({csRef}) 沒有對應的託運單PDF");
                    }

                    // 修復路徑替換問題
                    string newFilePath;
                    if (!string.IsNullOrEmpty(Setting.SplitPdfFilePath) && !string.IsNullOrEmpty(Setting.SplitPdfSharedFolder))
                    {
                        // 標準化路徑分隔符，避免反斜線問題
                        string normalizedOriginalPath = Setting.SplitPdfFilePath.Replace('/', '\\').TrimEnd('\\');
                        string normalizedSharedPath = Setting.SplitPdfSharedFolder.Replace('/', '\\').TrimEnd('\\');
                        string normalizedFilePath = filePath.Replace('/', '\\');

                        newFilePath = normalizedFilePath.Replace(normalizedOriginalPath, normalizedSharedPath);

                        // 清理路徑中的雙反斜線問題
                        newFilePath = CleanPath(@newFilePath);
                    }
                    else
                    {
                        newFilePath = filePath;
                    }


                    return newFilePath;
                }
                catch (Exception ex)
                {
                    // 記錄詳細錯誤日誌
                    var errorMessage = $"Error in GetShippingLabelPdfPathAsync: {ex.Message}";
                    if (ex.InnerException != null)
                    {
                        errorMessage += $"\nInner Exception: {ex.InnerException.Message}";
                    }
                    LogService.Instance.LogError("SplitPdfService", errorMessage);
                    
                    // 如果是暫時性錯誤，重新拋出以觸發重試機制
                    if (IsTransientException(ex))
                    {
                        throw;
                    }
                    
                    return null;
                }
            });
            #pragma warning restore CS8603 // 可能有 Null 參考傳回。
        }

        private string CleanPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;

            // 將所有的 "\\" 正規化成單一個反斜線（除了前導的開頭兩個）
            string fixedPath = @"\" + Regex.Replace(path, @"(?<!^)(\\\\)", @"\");

            return fixedPath;

            // 移除路徑前綴的 @ 符號
            //string cleanPath = path.TrimStart('@');

            //// 對於 UNC 路徑，確保只有開頭的雙反斜線
            //if (cleanPath.StartsWith(@"\\"))
            //{
            //    // 移除開頭的 \\，然後清理中間的雙反斜線，最後重新加上 \\
            //    string withoutPrefix = cleanPath.Substring(2);
            //    // 將多個連續的反斜線替換為單個反斜線
            //    string normalized = System.Text.RegularExpressions.Regex.Replace(withoutPrefix, "\\", @"\");
            //    return @"\\" + normalized;
            //}
            //else
            //{
            //    // 對於本地路徑，清理多個連續的反斜線
            //    return System.Text.RegularExpressions.Regex.Replace(cleanPath, "\\", @"\");
            //}
        }

        /// <summary>
        /// 查詢託運單拆解與揀貨單匯入詳細資料
        /// </summary>
        /// <param name="splitDate">託運單拆解日期</param>
        /// <param name="importDate">揀貨單匯入日期</param>
        /// <param name="transpotChannel">通路 (不可為空值)</param>
        /// <param name="cs_ref">訂單號碼</param>
        /// <returns>詳細資料集</returns>
        public async Task<List<ShippingAuditDetailResult>> GetShippingAuditDetailAsync(DateTime splitDate, DateTime importDate, string transpotChannel, string cs_ref)
        {
            try
            {
                // 驗證參數
                if (string.IsNullOrEmpty(transpotChannel))
                {
                    throw new ArgumentException("通路參數不可為空值", nameof(transpotChannel));
                }

                // 查詢資料
                var query = from orderM in _context.OrderM
                           where orderM.CreatedTime.HasValue && orderM.CreatedTime.Value.Date == importDate.Date
                           && orderM.TranspotChannel == transpotChannel
                            select new
                           {
                               Cs_Ref = orderM.Cs_Ref,
                               TranspotChannel = orderM.TranspotChannel,
                               // 子查詢：取得 SplitPdf 中的 SplitFileName 和 FilePath
                               SplitPdfData = _context.SplitPdf
                                   .Where(sp => sp.TranspotChannel == orderM.TranspotChannel
                                           && sp.Cs_Ref == orderM.Cs_Ref
                                           && sp.SplitDate.Date == splitDate.Date)
                                   .Select(sp => new { sp.SplitFileName, sp.FilePath })
                                   .FirstOrDefault()
                           };

                if (!string.IsNullOrEmpty(cs_ref))
                {
                    query = query.Where(x => x.Cs_Ref.Contains(cs_ref));
                }

                // 執行查詢並產生臨時資料集
                var tempData = await query.ToListAsync();

                // 產生資料集_tmp
                var tempResults = tempData.Select(x => new ShippingAuditDetailResult
                {
                    Cs_Ref = x.Cs_Ref,
                    SplitFileName = x.SplitPdfData?.SplitFileName ?? string.Empty,
                    FilePath = x.SplitPdfData?.FilePath ?? string.Empty,
                    TotalCount = 1,
                    // 成功筆數：SplitFileName 不為空，則為 1，否則為 0
                    SuccessCount = string.IsNullOrEmpty(x.SplitPdfData?.SplitFileName) ? 0 : 1,
                    // 失敗筆數：SplitFileName 為空，則為 1，否則為 0
                    FailureCount = string.IsNullOrEmpty(x.SplitPdfData?.SplitFileName) ? 1 : 0
                }).ToList();

                return tempResults;
            }
            catch (Exception ex)
            {
                // 記錄錯誤日誌（可以根據實際需求調整）
                LogService.Instance.LogError("SplitPdfService", $"Error in GetShippingAuditDetailAsync: {ex.Message}", ex);
                return new List<ShippingAuditDetailResult>();
            }
        }
    }
}
