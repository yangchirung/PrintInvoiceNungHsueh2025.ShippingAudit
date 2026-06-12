using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PrintInvoice.Core;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{
    public class InvoiceRangeService
    {
        private readonly ShippingAuditContext _context;

        public InvoiceRangeService(ShippingAuditContext context)
        {
            _context = context;
        }

        /// <summary>
        /// 新增發票號碼範圍
        /// </summary>
        public async Task<InvoiceRange> CreateAsync(InvoiceRange invoiceRange)
        {
            // 驗證發票號碼格式和規則
            await ValidateInvoiceRangeAsync(invoiceRange);

            invoiceRange.CreatedTime = DateTime.Now;
            invoiceRange.UpdatedTime = DateTime.Now;
            invoiceRange.IsActive = true;

            _context.InvoiceRange.Add(invoiceRange);
            await _context.SaveChangesAsync();

            return invoiceRange;
        }

        /// <summary>
        /// 驗證發票號碼範圍
        /// </summary>
        private async Task ValidateInvoiceRangeAsync(InvoiceRange invoiceRange)
        {
            // 1. 發票起始號碼與發票結束號碼必須是8碼的數字
            //if (!IsValidInvoiceNumber(invoiceRange.InvoiceStart) || !IsValidInvoiceNumber(invoiceRange.InvoiceEnd))
            //{
            //    throw new ArgumentException("發票起始號碼與發票結束號碼必須是8碼的數字");
            //}

            //// 2. 發票起始號碼必須是 00 或 50 結束，發票結束號碼必須是 49 或 99 結束
            //if (!IsValidStartNumber(invoiceRange.InvoiceStart))
            //{
            //    throw new ArgumentException("發票起始號碼必須是 00 或 50 結束");
            //}

            //if (!IsValidEndNumber(invoiceRange.InvoiceEnd))
            //{
            //    throw new ArgumentException("發票結束號碼必須是 49 或 99 結束");
            //}

            //// 3. 安全庫存量不可大於 (發票起始號碼 - 發票結束號碼)
            //if (!IsValidSafetyQuantity(invoiceRange.InvoiceStart, invoiceRange.InvoiceEnd, invoiceRange.SafetyQty))
            //{
            //    throw new ArgumentException("安全庫存量不可大於發票號碼範圍的數量");
            //}

            // 4. 需與 InvoiceRange 內的資料比對，相同年度，相同字軌的發票起始號碼與發票結束號碼不可重複
            if (await HasOverlappingRangeAsync(invoiceRange))
            {
                throw new InvalidOperationException("相同年度、相同字軌的發票號碼範圍不可重複");
            }
        }

        /// <summary>
        /// 檢查發票號碼是否為8碼數字
        /// </summary>
        private bool IsValidInvoiceNumber(string invoiceNumber)
        {
            if (string.IsNullOrEmpty(invoiceNumber) || invoiceNumber.Length != 8)
                return false;

            return invoiceNumber.All(char.IsDigit);
        }

        /// <summary>
        /// 檢查發票起始號碼是否以00或50結束
        /// </summary>
        private bool IsValidStartNumber(string startNumber)
        {
            if (string.IsNullOrEmpty(startNumber) || startNumber.Length < 2)
                return false;

            string lastTwoDigits = startNumber.Substring(startNumber.Length - 2);
            return lastTwoDigits == "00" || lastTwoDigits == "50";
        }

        /// <summary>
        /// 檢查發票結束號碼是否以49或99結束
        /// </summary>
        private bool IsValidEndNumber(string endNumber)
        {
            if (string.IsNullOrEmpty(endNumber) || endNumber.Length < 2)
                return false;

            string lastTwoDigits = endNumber.Substring(endNumber.Length - 2);
            return lastTwoDigits == "49" || lastTwoDigits == "99";
        }

        /// <summary>
        /// 檢查安全庫存量是否合理
        /// </summary>
        private bool IsValidSafetyQuantity(string startNumber, string endNumber, int safetyQty)
        {
            if (!long.TryParse(startNumber, out long start) || !long.TryParse(endNumber, out long end))
                return false;

            long rangeCount = end - start + 1;
            return safetyQty <= rangeCount;
        }

        /// <summary>
        /// 檢查是否有重疊的發票號碼範圍
        /// </summary>
        private async Task<bool> HasOverlappingRangeAsync(InvoiceRange newRange)
        {
            // 取得字軌（前兩個字元）
            string track = newRange.InvoiceStart.Substring(0, 2);
            
            // 查詢相同年度、相同字軌的現有範圍
            var existingRanges = await _context.InvoiceRange
                .Where(r => r.Year == newRange.Year && 
                           r.InvoiceStart.StartsWith(track) &&
                           r.IsActive)
                .ToListAsync();

            foreach (var existing in existingRanges)
            {
                if (IsOverlapping(newRange.InvoiceStart.Replace(track,""), newRange.InvoiceEnd.Replace(track, ""), 
                                 existing.InvoiceStart.Replace(track, ""), existing.InvoiceEnd.Replace(track, "")))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 檢查兩個發票號碼範圍是否重疊
        /// </summary>
        private bool IsOverlapping(string start1, string end1, string start2, string end2)
        {
            if (!long.TryParse(start1, out long s1) || !long.TryParse(end1, out long e1) ||
                !long.TryParse(start2, out long s2) || !long.TryParse(end2, out long e2))
                return false;

            // 檢查重疊：一個範圍的開始小於等於另一個範圍的結束，且一個範圍的結束大於等於另一個範圍的開始
            return s1 <= e2 && e1 >= s2;
        }

        /// <summary>
        /// 修改發票號碼範圍
        /// </summary>
        public async Task<InvoiceRange> UpdateAsync(InvoiceRange invoiceRange)
        {
            var existingRange = await _context.InvoiceRange.FindAsync(invoiceRange.Id);
            if (existingRange == null)
            {
                throw new KeyNotFoundException($"找不到ID為 {invoiceRange.Id} 的發票號碼範圍");
            }

            //if (existingRange.IsActive)
            //{
            //    throw new InvalidOperationException("已使用的發票號碼範圍不能修改");
            //}

            // 更新欄位資料
            existingRange.Year = invoiceRange.Year;
            existingRange.StartMonth = invoiceRange.StartMonth;
            existingRange.EndMonth = invoiceRange.EndMonth;
            existingRange.InvoiceStart = invoiceRange.InvoiceStart;
            existingRange.InvoiceEnd = invoiceRange.InvoiceEnd;
            existingRange.InvoiceLast = invoiceRange.InvoiceLast;
            existingRange.InvoiceType = invoiceRange.InvoiceType;
            existingRange.SafetyQty = invoiceRange.SafetyQty;
            existingRange.UseQty = invoiceRange.UseQty;
            existingRange.IsActive = invoiceRange.IsActive;
            existingRange.Memo = invoiceRange.Memo;
            existingRange.UpdatedBy = invoiceRange.UpdatedBy;
            existingRange.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return existingRange;
        }

        /// <summary>
        /// 根據年度和月份查詢發票號碼範圍
        /// </summary>
        /// <param name="year">年度</param>
        /// <param name="month">月份選項 (1-6)</param>
        /// <returns>符合條件的發票號碼範圍列表</returns>
        public async Task<List<InvoiceRange>> GetByYearAndMonthAsync(int? year, int? month, bool isEnabled)
        {
            var query = _context.InvoiceRange.AsQueryable();
            query = query.Where(r => r.IsActive == isEnabled);

            if (year.HasValue)
            {
                query = query.Where(r => r.Year == year.Value);
            }

            if (month.HasValue && month.Value > 0)
            {
                // 根據月份選項計算月份範圍
                int startMonth, endMonth;
                switch (month.Value)
                {
                    case 1:
                        startMonth = 1;
                        endMonth = 2;
                        break;
                    case 2:
                        startMonth = 3;
                        endMonth = 4;
                        break;
                    case 3:
                        startMonth = 5;
                        endMonth = 6;
                        break;
                    case 4:
                        startMonth = 7;
                        endMonth = 8;
                        break;
                    case 5:
                        startMonth = 9;
                        endMonth = 10;
                        break;
                    case 6:
                        startMonth = 11;
                        endMonth = 12;
                        break;
                    default:
                        startMonth = 1;
                        endMonth = 12;
                        break;
                }
                
                query = query.Where(r => r.StartMonth <= endMonth && r.EndMonth >= startMonth);
            }

            return await query.OrderBy(r => r.Year)
                            .ThenBy(r => r.StartMonth)
                            .ThenBy(r => r.InvoiceStart)
                            .ToListAsync();
        }

        /// <summary>
        /// 根據ID查詢發票號碼範圍
        /// </summary>
        /// <param name="id">發票號碼範圍ID</param>
        /// <returns>發票號碼範圍資料</returns>
        public async Task<InvoiceRange> GetByIdAsync(int id)
        {
            return await _context.InvoiceRange.FindAsync(id);
        }

        /// <summary>
        /// 取得系統日當期發票區間統計資訊
        /// </summary>
        /// <returns>包含總數量、已使用數量、最後安全存量的統計資訊</returns>
        public async Task<(int TotalQuantity, int UsedQuantity, int LastSafetyQty)> GetCurrentPeriodStatisticsAsync()
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            var currentDate = DateTime.Now;
            var currentYear = currentDate.Year;
            var currentMonth = currentDate.Month;

            // 查詢符合條件的發票區間：Year = 系統年，系統月 between StartMonth and EndMonth，IsActive = 1
            var currentPeriodRanges = await _context.InvoiceRange
                 .AsNoTracking()
                .Where(r => r.Year == currentYear && 
                           r.StartMonth <= currentMonth && 
                           r.EndMonth >= currentMonth && 
                           r.IsActive)
                .OrderBy(r => r.InvoiceEnd)
                .ToListAsync();

            if (!currentPeriodRanges.Any())
            {
                return (0, 0, 0);
            }

            // 1. 計算所有發票區間的總數量
            int totalQuantity = 0;
            foreach (var range in currentPeriodRanges)
            {
                if (int.TryParse(range.InvoiceStart.Substring(2,8), out int start) && 
                    int.TryParse(range.InvoiceEnd.Substring(2,8), out int end))
                {
                    totalQuantity += (end - start + 1);
                }
            }

            // 2. 計算已使用的發票數量加總
            int usedQuantity = currentPeriodRanges.Sum(r => r.UseQty);

            // 3. 取得最後一組發票區間的安全存量
            var lastRange = currentPeriodRanges.Last();
            int lastSafetyQty = lastRange.SafetyQty;

            return (totalQuantity, usedQuantity, lastSafetyQty);
        }

        /// <summary>
        /// 取得下一個發票號碼 (改良版 - 使用 NOWAIT + 重試機制)
        /// </summary>
        public async Task<(string InvoiceNumber, string RandomCode, string ErrorMessage)> 
            GetNextInvoiceNumberAsync(ShippingAuditContext context, int maxRetries = 3)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var currentYear = DateTime.Now.Year;
                    var currentMonth = DateTime.Now.Month;
                    
                    var existingTransaction = context.Database.CurrentTransaction;
                    IDbContextTransaction transaction = null;
                    
                    if (existingTransaction == null)
                    {
                        transaction = await context.Database.BeginTransactionAsync();
                    }
                    
                    try
                    {
                        // ✅ 改用 NOWAIT 取代 SKIP LOCKED
                        var invoiceRange = await context.InvoiceRange
                            .FromSqlRaw(@"
                                SELECT * FROM ""InvoiceRange"" 
                                WHERE ""Year"" = {0} 
                                AND ""StartMonth"" <= {1} 
                                AND ""EndMonth"" >= {1} 
                                AND ""IsActive"" = {2} 
                                AND (""InvoiceLast"" IS NULL OR ""InvoiceLast"" = '' OR ""InvoiceLast"" != ""InvoiceEnd"") 
                                ORDER BY ""InvoiceEnd"" 
                                FOR UPDATE NOWAIT", 
                                currentYear, currentMonth, true)
                            .FirstOrDefaultAsync();

                        if (invoiceRange == null)
                        {
                            if (transaction != null)
                            {
                                await transaction.RollbackAsync();
                            }
                            return (null, null, "沒有可用的發票號碼區間");
                        }

                        // 計算下一個發票號碼
                        string nextInvoiceNo = CalculateNextInvoiceNumber(invoiceRange);
                        
                        // 檢查重複 (雙重驗證)
                        var existingInvoice = await context.PosInvoice
                            .Where(p => p.InvoiceNo == nextInvoiceNo)
                            .Select(p => new { p.InvoiceNo })
                            .FirstOrDefaultAsync();
                        
                        if (existingInvoice != null)
                        {
                            if (transaction != null)
                            {
                                await transaction.RollbackAsync();
                            }
                            
                            // ✅ 記錄異常日誌
                            LogService.Instance.LogError("InvoiceRangeService", 
                                $"發現重複發票號碼: {nextInvoiceNo}");
                            
                            return (null, null, $"發票號碼 {existingInvoice.InvoiceNo} 重複開立");
                        }

                        // 更新發票範圍
                        invoiceRange.InvoiceLast = nextInvoiceNo;
                        invoiceRange.UseQty++;
                        invoiceRange.UpdatedBy = "System";
                        invoiceRange.UpdatedTime = DateTime.Now;

                        await context.SaveChangesAsync();

                        // 生成四碼隨機碼
                        var random = new Random();
                        var randomCode = random.Next(1000, 10000).ToString();

                        if (transaction != null)
                        {
                            await transaction.CommitAsync();
                        }

                        // ✅ 記錄成功日誌
                        LogService.Instance.LogInfo("InvoiceRangeService", 
                            $"成功取得發票號碼: {nextInvoiceNo} (區間: {invoiceRange.InvoiceStart}~{invoiceRange.InvoiceEnd}, 嘗試次數: {attempt})");

                        return (nextInvoiceNo, randomCode, null);
                    }
                    catch (Exception ex1)
                    {
                        if (transaction != null)
                        {
                            await transaction.RollbackAsync();
                        }
                        
                        // 檢查是否為鎖定衝突錯誤
                        if (ex1.Message.Contains("could not obtain lock") || 
                            ex1.Message.Contains("55P03"))
                        {
                            if (attempt < maxRetries)
                            {
                                // ✅ 記錄重試日誌
                                LogService.Instance.LogWarning("InvoiceRangeService", 
                                    $"發票取號鎖定衝突,準備重試 (第 {attempt}/{maxRetries} 次)");
                                
                                // 指數退避: 50ms, 100ms, 150ms
                                await Task.Delay(50 * attempt);
                                continue; // 重試
                            }
                        }
                        
                        return (null, null, ex1.Message);
                    }
                    finally
                    {
                        if (transaction != null)
                        {
                            await transaction.DisposeAsync();
                        }
                    }
                }
                catch (Exception ex2)
                {
                    LogService.Instance.LogError("InvoiceRangeService", 
                        $"發票取號外部錯誤 (第 {attempt} 次嘗試)", ex2);
                    
                    if (attempt == maxRetries)
                    {
                        return (null, null, $"取號失敗: {ex2.Message}");
                    }
                }
            }
            
            return (null, null, "取號失敗: 超過最大重試次數");
        }

        /// <summary>
        /// 計算下一個發票號碼 (提取邏輯)
        /// </summary>
        private string CalculateNextInvoiceNumber(InvoiceRange invoiceRange)
        {
            if (string.IsNullOrEmpty(invoiceRange.InvoiceLast))
            {
                return invoiceRange.InvoiceStart;
            }
            
            if (invoiceRange.InvoiceEnd == invoiceRange.InvoiceLast)
            {
                throw new InvalidOperationException("當前區間已用盡,需要取得下一組區間");
            }
            
            if (invoiceRange.InvoiceLast.Length >= 8)
            {
                var last8Digits = invoiceRange.InvoiceLast.Substring(invoiceRange.InvoiceLast.Length - 8);
                if (long.TryParse(last8Digits, out long last8Number))
                {
                    var next8Number = last8Number + 1;
                    var next8Digits = next8Number.ToString("D8");
                    var prefix = invoiceRange.InvoiceLast.Substring(0, invoiceRange.InvoiceLast.Length - 8);
                    return prefix + next8Digits;
                }
            }
            
            throw new InvalidOperationException("發票號碼格式錯誤");
        }
    }
}
