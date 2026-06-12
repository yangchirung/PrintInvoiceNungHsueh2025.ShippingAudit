using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{

    public class PickingErrorReasonService
    {
        private readonly ShippingAuditContext _context;

        public PickingErrorReasonService()
        {
            _context = new ShippingAuditContext();
        }

        /// <summary>
        /// 取得啟用的揀貨錯誤原因清單
        /// </summary>
        /// <returns>啟用的錯誤原因資料集</returns>
        public async Task<List<PickingErrorReason>> GetActiveErrorReasonsAsync()
        {
            return await _context.PickingErrorReason
                .Where(x => x.IsActive == true)
                .Select(x => new PickingErrorReason
                {
                    ReasonCode = x.ReasonCode,
                    ReasonDescription = x.ReasonDescription,
                    IsActive = x.IsActive
                })
                .ToListAsync();
        }

        /// <summary>
        /// 取得啟用的揀貨錯誤原因清單 (同步版本)
        /// </summary>
        /// <returns>啟用的錯誤原因資料集</returns>
        public List<PickingErrorReason> GetActiveErrorReasons()
        {
            return _context.PickingErrorReason
                .Where(x => x.IsActive == true)
                .Select(x => new PickingErrorReason
                {
                    ReasonCode = x.ReasonCode,
                    ReasonDescription = x.ReasonDescription,
                    IsActive = x.IsActive
                })
                .ToList();
        }

    }

}
