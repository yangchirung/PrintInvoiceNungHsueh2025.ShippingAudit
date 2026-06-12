using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent.Entity;
using static PrintInvoice.Core.Enums;

namespace PrintInvoice.BusinessComponent.Services
{

    public class AllowanceService
    {
        private readonly ShippingAuditContext _context;

        public AllowanceService()
        {
            _context = new ShippingAuditContext();
        }

        /// <summary>
        /// 查詢已開立折讓與折讓作廢的資料
        /// </summary>
        /// <param name="allowanceDate">折讓日期</param>
        /// <param name="allowanceNo">折讓單號</param>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="orderNo">訂單號碼</param>
        /// <param name="shippingNo">出貨單號</param>
        /// <param name="allowanceVoid">折讓作廢狀態（全部/是/否）</param>
        /// <returns>查詢結果</returns>
        public List<AllowanceData> GetAllowanceBySearchCriteria(
            DateTime? allowanceDate = null,
            string allowanceNo = null,
            string invoiceNo = null,
            string orderNo = null,
            string shippingNo = null,
            string allowanceVoid = null,
            string uploadStatus = null)
        {
            var query = _context.PosInvoice.AsNoTracking()
                .Where(x => !string.IsNullOrEmpty(x.AllowanceNo) && x.AllowanceDate.HasValue)
                .Where(x => x.State == 4 || x.State == 5);

            if (allowanceDate.HasValue)
            {
                var startDate = allowanceDate.Value.Date;
                var endDate = startDate.AddDays(1);
                query = query.Where(x => x.AllowanceDate >= startDate && x.AllowanceDate < endDate);
            }
            if (!string.IsNullOrWhiteSpace(allowanceNo))
            {
                query = query.Where(x => x.AllowanceNo.Contains(allowanceNo));
            }
            if (!string.IsNullOrWhiteSpace(invoiceNo))
            {
                query = query.Where(x => x.InvoiceNo.Contains(invoiceNo));
            }
            if (!string.IsNullOrWhiteSpace(orderNo))
            {
                query = query.Where(x => x.OrderNo != null && x.OrderNo.Contains(orderNo));
            }
            if (!string.IsNullOrWhiteSpace(shippingNo))
            {
                query = query.Where(x => x.ShipmentNo != null && x.ShipmentNo.Contains(shippingNo));
            }
            if (!string.IsNullOrWhiteSpace(uploadStatus))
            {
                if (uploadStatus == "是")
                {
                    // 如果 uploadStatus = 是，根據 State 檢查對應的 UploadFileToBankPro 欄位是否有值
                    query = query.Where(x =>
                        (x.State == 1 && x.UploadFileToBankPro_1.HasValue) ||
                        (x.State == 2 && x.UploadFileToBankPro_2.HasValue) ||
                        (x.State == 4 && x.UploadFileToBankPro_4.HasValue) ||
                        (x.State == 5 && x.UploadFileToBankPro_5.HasValue)
                    );
                }
                else if (uploadStatus == "否")
                {
                    // 如果 uploadStatus = 否，根據 State 檢查對應的 UploadFileToBankPro 欄位是否為空值或null
                    query = query.Where(x =>
                        (x.State == 1 && !x.UploadFileToBankPro_1.HasValue) ||
                        (x.State == 2 && !x.UploadFileToBankPro_2.HasValue) ||
                        (x.State == 4 && !x.UploadFileToBankPro_4.HasValue) ||
                        (x.State == 5 && !x.UploadFileToBankPro_5.HasValue)
                    );
                }
            }
            if (!string.IsNullOrWhiteSpace(allowanceVoid))
            {
                if (allowanceVoid == "是")
                {
                    // 已作廢：有作廢日期
                    query = query.Where(x => x.CancelDate.HasValue);
                }
                else if (allowanceVoid == "否")
                {
                    // 未作廢：沒有作廢日期
                    query = query.Where(x => !x.CancelDate.HasValue);
                }
            }

            var result = query
                .OrderByDescending(x => x.AllowanceDate)
                .ThenByDescending(x => x.CreatedTime)
                .Select(x => new AllowanceData
                {
                    AllowanceNo = x.AllowanceNo,
                    AllowanceDate = x.AllowanceDate.Value,
                    AllowanceAmount = x.TotalAmt ?? 0,
                    InvoiceNo = x.InvoiceNo,
                    InvoiceDate = x.InvoiceDate,
                    AllowanceVoid = x.CancelDate.HasValue ? "是" : "否",
                    State = x.State.Value,
                    UploadFileToBankPro_1 = x.UploadFileToBankPro_1,
                    UploadFileToBankPro_2 = x.UploadFileToBankPro_2,
                    UploadFileToBankPro_4 = x.UploadFileToBankPro_4,
                    UploadFileToBankPro_5 = x.UploadFileToBankPro_5
                })
                .ToList();

            return result;
        }

        /// <summary>
        /// 根據折讓單號查詢折讓詳細資料
        /// </summary>
        /// <param name="allowanceNo">折讓單號</param>
        /// <returns>折讓詳細資料</returns>
        public (PosInvoice Allowance, List<PosInvoiceDetail> Details) GetAllowanceDetailByAllowanceNo(string allowanceNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(allowanceNo))
                {
                    throw new ArgumentException("折讓單號不能為空");
                }

                // 查詢折讓主檔
                var allowance = _context.PosInvoice
                    .AsNoTracking()
                    .FirstOrDefault(x => x.AllowanceNo == allowanceNo && (x.State == 4 || x.State == 5));

                if (allowance == null)
                {
                    return (null, new List<PosInvoiceDetail>());
                }

                // 查詢折讓明細
                var details = _context.PosInvoiceDetail
                    .AsNoTracking()
                    .Where(x => x.InvoiceOid == allowance.OID)
                    .OrderBy(x => x.SequenceNo)
                    .ToList();

                return (allowance, details);
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢折讓詳細資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 作廢折讓單
        /// </summary>
        /// <param name="allowanceNo">折讓單號</param>
        /// <param name="cancelRemark">作廢原因</param>
        /// <returns>是否成功</returns>
        public bool VoidAllowance(string allowanceNo, string cancelRemark)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(allowanceNo))
                {
                    throw new ArgumentException("折讓單號不能為空");
                }

                // 查詢折讓主檔
                var allowance = _context.PosInvoice
                    .FirstOrDefault(x => x.AllowanceNo == allowanceNo && (x.State == 4 || x.State == 5));

                if (allowance == null)
                {
                    throw new Exception($"找不到折讓單號 {allowanceNo} 的資料");
                }

                // 檢查是否已經作廢
                if (allowance.CancelDate.HasValue)
                {
                    throw new Exception($"折讓單號 {allowanceNo} 已經作廢");
                }

                // 更新作廢資訊
                allowance.State = 5;
                allowance.CancelDate = DateTime.Now;
                allowance.CancelRemark = cancelRemark;
                allowance.UpdatedBy = PrintInvoice.Core.Setting.Account ?? "SYSTEM";
                allowance.UpdatedTime = DateTime.Now;

                // 儲存變更
                _context.SaveChanges();

                //// 產生折讓作廢的txt檔案
                //try
                //{
                //    var fileExportService = new FileExportService();
                //    string filePath = fileExportService.GenerateTxtFileAsync(UploadFileType.Pos_AllowanceDelete, Setting.SellerBan, allowance.InvoiceNo, allowanceNo).Result;
                //}
                //catch (Exception ex)
                //{
                //    // 記錄錯誤但不中斷流程
                //    System.Diagnostics.Debug.WriteLine($"產生折讓作廢txt檔案失敗: {ex.Message}");
                //}

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"作廢折讓單時發生錯誤: {ex.Message}", ex);
            }
        }

    }
}
