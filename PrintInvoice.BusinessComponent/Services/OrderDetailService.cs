using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace PrintInvoice.BusinessComponent.Services
{
    public class OrderDetailService
    {
        private readonly ShippingAuditContext _context;

          public OrderDetailService()
        {
            _context = new ShippingAuditContext();
        }

        public OrderDetailService(ShippingAuditContext context)
        {
            _context = context;
        }

        /// <summary>
        /// 更新運費與虛擬品項(99901/99902)的掃描數量（無實體條碼，比照運費於完成出貨時自動帶滿）
        /// </summary>
        /// <param name="context">資料庫上下文，用於交易</param>
        /// <param name="orderMId">訂單主檔 Id</param>
        /// <returns>更新是否成功</returns>
        public async Task<bool> UpdateShippingFeeScannedQtyAsync(ShippingAuditContext context, int orderMId)
        {
            try
            {
                // 開始交易
                // 檢查是否已經在 transaction 中
                var isInTransaction = context.Database.CurrentTransaction != null;
                IDbContextTransaction transaction = null;

                // 只有在沒有現有 transaction 時才開始新的 transaction
                if (!isInTransaction)
                {
                    transaction = await context.Database.BeginTransactionAsync();
                }

                try
                {
                    var details = await context.OrderDetail
                        .Where(od => od.OrderMId == orderMId)
                        .ToListAsync();

                    var virtualLines = details.Where(VirtualOrderDetailHelper.IsNoBarcodeScanLine).ToList();
                    if (virtualLines.Count == 0)
                    {
                        return true;
                    }

                    foreach (var line in virtualLines)
                    {
                        line.Stk_Scanned_Qty = line.Stk_Qty;
                        line.UpdatedTime = DateTime.Now;
                        line.UpdatedBy = "System";
                    }

                    // 儲存變更
                    await context.SaveChangesAsync();                 
                    return true;
                }
                catch (Exception)
                {
                    // 發生錯誤時回滾交易
                    //await transaction.RollbackAsync();
                    //throw;
                    return false;
                }
            }
            catch (Exception ex)
            {
                // 記錄錯誤或重新拋出
                //throw new Exception($"更新運費掃描數量時發生錯誤: {ex.Message}", ex);
                return false;
            }
        }
        
    }
}
