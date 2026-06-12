using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.Core;
using static PrintInvoice.BusinessComponent.Utility.InvoiceUtility;
using System.Windows.Shapes;

namespace PrintInvoice.BusinessComponent.Services
{
    public class OrderMService
    {
        private readonly ShippingAuditContext _context;

        public OrderMService()
        {
            _context = new ShippingAuditContext();
        }

        public OrderMService(ShippingAuditContext context)
        {
            _context = context;
        }

        public async Task<(OrderM OrderM, List<OrderDetail> OrderDetails)> GetOrderByMasNoAsync(string masNo, bool scanning)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            // 使用 AsNoTracking() 確保每次都從資料庫重新查詢，避免快取問題
            var orderM = await _context.OrderM
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Mas_No == masNo);

            if (orderM == null)
            {
                return (null, null);
            }
            
            // 排除運費與虛擬收入品項(99901/99902)：無實體條碼
            List<OrderDetail> orderDetails = await _context.OrderDetail
                .AsNoTracking()
                .Where(od => od.OrderMId == orderM.Id && !(od.Stk_C != null && od.Stk_C.Length >= 3 && od.Stk_C.Length < 7 && od.Stk_C.Substring(0, 3) == "999" && ((od.Stk_Name != null && od.Stk_Name.Contains("運費")) || od.Stk_C == "99901" || od.Stk_C == "99902")))
                .OrderByDescending(od => od.UpdatedTime)
                .ToListAsync();
            
            //出貨稽核商品刷讀中...
            if (scanning)
            {
                // 將 Stk_Qty = Stk_Scanned_Qty 的資料列移到最後
                var completedItems = orderDetails.Where(od => od.Stk_Qty == od.Stk_Scanned_Qty).ToList();
                var incompleteItems = orderDetails.Where(od => od.Stk_Qty != od.Stk_Scanned_Qty).ToList();

                // 合併：未完成的項目在前，已完成的項目在後
                orderDetails = incompleteItems.Concat(completedItems).ToList();
            }

            return (orderM, orderDetails);
        }

        public List<OrderM> GetOrdersBySearchCriteria(string machineNo = null, string status = null, 
            string cs_Ref = null, string mas_No = null, 
            DateTime? startDate = null, DateTime? endDate = null)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            var query = _context.OrderM.AsNoTracking();

            if (!string.IsNullOrEmpty(machineNo))
            {
                query = query.Where(o => o.Ship_Device == machineNo || o.Excp_Device == machineNo);
            }

            //{ "", "未出貨", "部份出貨", "全部出貨", "異常處理送出", "已刪單" }
            if (!string.IsNullOrEmpty(status))
            {
                if (status == "未出貨")
                {
                    query = query.Where(o => o.Status == null ||
                                            o.Status == Enums.OrderStatus.ScanningMasNo.ToString() ||
                                            o.Status == Enums.OrderStatus.ScanningProductPart.ToString() ||
                                            o.Status == Enums.OrderStatus.ScanningProductAll.ToString());
                }
                else if (status == "部份出貨")
                {
                    query = query.Where(o => o.Status == Enums.OrderStatus.FinishPart.ToString());
                }
                else if (status == "全部出貨")
                {
                    query = query.Where(o => o.Status == Enums.OrderStatus.FinishAll.ToString());
                }
                else if (status == "異常處理送出")
                {
                    query = query.Where(o => o.Status == Enums.OrderStatus.AbnormalSend.ToString());
                }
                else if (status == "已刪單")
                {
                    query = query.Where(o => o.Status == Enums.OrderStatus.Deleted.ToString());
                }
            }

            if (!string.IsNullOrEmpty(cs_Ref))
            {
                query = query.Where(o => o.Cs_Ref.Contains(cs_Ref));
            }

            if (!string.IsNullOrEmpty(mas_No))
            {
                query = query.Where(o => o.Mas_No.Contains(mas_No));
            }

            if (startDate.HasValue)
            {
                query = query.Where(o => o.CreatedTime >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(o => o.CreatedTime <= endDate.Value.AddDays(1));
            }

            var result = query.OrderBy(o => o.UpdatedTime).ToList();
            foreach (var item in result)
            {
                if (item.Status == Enums.OrderStatus.FinishAll.ToString())
                {
                    item.Status = "全部出貨";
                }
                else if (item.Status == Enums.OrderStatus.FinishPart.ToString())
                {
                    item.Status = "部份出貨";
                }
                else if (item.Status == Enums.OrderStatus.AbnormalSend.ToString())
                {
                    item.Status = "異常處理送出";
                }
                else if (item.Status == Enums.OrderStatus.Deleted.ToString())
                {
                    item.Status = "已刪單";
                }
                else
                {
                    item.Status = "未出貨";
                }
            }
            return result;            
        }

        public List<OrderM> GetOrderMByMasNo(string masNo)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            return _context.OrderM
                .AsNoTracking()
                .Where(od => od.Mas_No == masNo)
                .ToList();
        }

        public List<OrderDetail> GetOrderDetailsByOrderMId(int orderMId)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            return _context.OrderDetail
                .AsNoTracking()
                .Where(od => od.OrderMId == orderMId)
                .ToList();
        }

        public List<OrderDetail> GetOrderDetailsForFeedBackByQueryCriteria(int orderMId)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            return _context.OrderDetail
                .AsNoTracking()
                .Where(od => od.OrderMId == orderMId)
                .Where(od => _context.OrderM
                    .AsNoTracking()
                    .Where(om => om.Id == orderMId)
                    .Any(om => om.Status == Enums.OrderStatus.Deleted.ToString() ||
                               om.Status == Enums.OrderStatus.FinishPart.ToString() ||
                               om.Status == Enums.OrderStatus.FinishAll.ToString()))
                .ToList();
        }

        //查詢 : 異常處理送出的資料，以及未出貨資料 ( for 刪單 )
        public List<OrderM> GetOrdersBySearchAbnormalSend(string machineNo = null, string status = null,
        string cs_Ref = null, string mas_No = null,
        DateTime? startDate = null, DateTime? endDate = null)
        {
            // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
            _context.ChangeTracker.Clear();

            var query = _context.OrderM.AsNoTracking();

            if (!string.IsNullOrEmpty(machineNo))
            {
                query = query.Where(o => o.Excp_Device == machineNo);
            }

            //{ "", "未出貨", "異常處理送出"}

            if (!string.IsNullOrEmpty(status))
            {
                if (status == "未出貨")
                {
                    query = query.Where(o => o.Status == null ||
                                            o.Status == Enums.OrderStatus.ScanningMasNo.ToString() ||
                                            o.Status == Enums.OrderStatus.ScanningProductPart.ToString() ||
                                            o.Status == Enums.OrderStatus.ScanningProductAll.ToString());
                }
                else if (status == "異常處理送出")
                {
                    query = query.Where(o => o.Status == Enums.OrderStatus.AbnormalSend.ToString());
                }
            }
            else
            {
                //未出貨 -> for 刪除
                //異常處理送出 -> 異常處理
                query = query.Where(o => o.Status == null ||
                                        o.Status == Enums.OrderStatus.ScanningMasNo.ToString() ||
                                        o.Status == Enums.OrderStatus.ScanningProductPart.ToString() ||
                                        o.Status == Enums.OrderStatus.ScanningProductAll.ToString() ||
                                        o.Status == Enums.OrderStatus.AbnormalSend.ToString());
            }

            if (!string.IsNullOrEmpty(cs_Ref))
            {
                query = query.Where(o => o.Cs_Ref.Contains(cs_Ref));
            }

            if (!string.IsNullOrEmpty(mas_No))
            {
                query = query.Where(o => o.Mas_No.Contains(mas_No));
            }

            if (startDate.HasValue)
            {
                query = query.Where(o => o.CreatedTime >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(o => o.CreatedTime <= endDate.Value.AddDays(1));
            }

            var result = query.OrderBy(o => o.UpdatedTime).ToList();
            foreach (var item in result)
            {
                if (item.Status == Enums.OrderStatus.FinishAll.ToString())
                {
                    item.Status = "全部出貨";
                }
                else if (item.Status == Enums.OrderStatus.FinishPart.ToString())
                {
                    item.Status = "部份出貨";
                }
                else if (item.Status == Enums.OrderStatus.AbnormalSend.ToString())
                {
                    item.Status = "異常處理送出";
                }
                else if (item.Status == Enums.OrderStatus.Deleted.ToString())
                {
                    item.Status = "已刪單";
                }
                else
                {
                    item.Status = "未出貨";
                }
            }
            return result;
        }

        /// <summary>
        /// 更新訂單狀態為稽核異常
        /// </summary>
        /// <param name="orderId">訂單ID</param>
        public void UpdateOrderStatusToAbnormal(int orderId)
        {
            try
            {
                var order = _context.OrderM.Find(orderId);
                if (order != null)
                {
                    order.Status = Enums.OrderStatus.AbnormalSend.ToString();
                    order.UpdatedTime = DateTime.Now;
                    _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"更新訂單狀態為稽核異常時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 刪除訂單 (標記為已刪單)
        /// </summary>
        /// <param name="orderId">訂單ID</param>
        public void DeleteOrder(int orderId, string excp_Remark)
        {
            try
            {
                var order = _context.OrderM.Find(orderId);
                if (order != null)
                {
                    // 更新訂單狀態為已刪單，而不是真正刪除資料
                    order.Cancel_Device = Setting.MachineNo;
                    order.Cancel_Staff = Setting.Account;
                    order.Cancel_Complete_Time = DateTime.Now;
                    order.Status = Enums.OrderStatus.Deleted.ToString();
                    order.Excp_Remark = excp_Remark;
                    order.UpdatedTime = DateTime.Now;
                    _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"標記訂單為已刪單時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據揀貨單號查詢兩個資料集
        /// </summary>
        /// <param name="masNo">揀貨單號</param>
        /// <returns>包含兩個資料集的元組：(稅率5%資料集, 免稅資料集)</returns>
        public async Task<(List<OrderDetail> TaxedItems, List<OrderDetail> TaxFreeItems)> GetOrderDetailsByTaxTypeAsync(string masNo)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 先查詢訂單主檔
                var orderM = await _context.OrderM
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.Mas_No == masNo);

                if (orderM == null)
                {
                    return (new List<OrderDetail>(), new List<OrderDetail>());
                }

                // 查詢所有明細資料（含運費／99901／99902，即使掃描數量為 0）
                var allOrderDetails = await _context.OrderDetail
                .AsNoTracking()
                    .Where(od => od.OrderMId == orderM.Id && (od.Stk_Scanned_Qty > 0 || (od.Stk_C != null && od.Stk_C.Length >= 3 && od.Stk_C.Length < 7 && od.Stk_C.Substring(0, 3) == "999" && ((od.Stk_Name != null && od.Stk_Name.Contains("運費")) || od.Stk_C == "99901" || od.Stk_C == "99902"))))
                    .ToListAsync();

                // 應稅發票明細：應稅書品 + 運費(強制應稅) + 99901(銷貨收入應稅)；99902 僅入免稅發票
                var taxedItems = allOrderDetails
                    .Where(od => VirtualOrderDetailHelper.IsShippingFeeLine(od)
                        || VirtualOrderDetailHelper.Is99901(od)
                        || (od.Tax_Type == 1 && !VirtualOrderDetailHelper.Is99902(od)))
                    .ToList();

                // 免稅發票明細：免稅書品 + 99902(銷貨收入免稅)；99901 僅入應稅發票
                var taxFreeItems = allOrderDetails
                    .Where(od => VirtualOrderDetailHelper.Is99902(od)
                        || (od.Tax_Type == 3 && !VirtualOrderDetailHelper.Is99901(od)))
                    .ToList();

                return (taxedItems, taxFreeItems);
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢訂單明細時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據查詢條件查詢 OrderDetail 資料
        /// </summary>
        /// <param name="machineNo">機台號碼</param>
        /// <param name="orderStatus">單據狀態</param>
        /// <param name="orderNo">訂單號碼</param>
        /// <param name="pickingNo">揀貨單號</param>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="stkC">商品條碼</param>
        /// <param name="startDate">單據匯入日期(起)</param>
        /// <param name="endDate">單據匯入日期(迄)</param>
        /// <returns>符合條件的 OrderDetail 清單</returns>
        public async Task<List<FeedbackCsvRow>> GetOrderDetailsForFeedBackByQueryCriteriaAsync(
            string machineNo = null, 
            string orderStatus = null, 
            string orderNo = null, 
            string pickingNo = null, 
            string invoiceNo = null, 
            string stkC = null, 
            DateTime? startDate = null, 
            DateTime? endDate = null)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 建立查詢，從 OrderDetail 開始，並包含 OrderM 資料
                var query = _context.OrderDetail
                    .AsNoTracking()
                    .Include(od => od.OrderM)
                    .AsQueryable();

                // 根據機台號碼篩選
                if (!string.IsNullOrEmpty(machineNo))
                {
                    query = query.Where(od => od.OrderM.Ship_Device == machineNo || od.OrderM.Excp_Device == machineNo);
                }

                // 根據單據狀態篩選
                if (!string.IsNullOrEmpty(orderStatus))
                {
                    if (orderStatus == "部份出貨")
                    {
                        query = query.Where(od => od.OrderM.Status == Enums.OrderStatus.FinishPart.ToString());
                    }
                    else if (orderStatus == "全部出貨")
                    {
                        query = query.Where(od => od.OrderM.Status == Enums.OrderStatus.FinishAll.ToString());
                    }
                    else if (orderStatus == "已刪單")
                    {
                        query = query.Where(od => od.OrderM.Status == Enums.OrderStatus.Deleted.ToString());
                    }                    
                }
                else
                {
                    query = query.Where(od => od.OrderM.Status == Enums.OrderStatus.FinishPart.ToString() ||
                                            od.OrderM.Status == Enums.OrderStatus.FinishAll.ToString() ||
                                            od.OrderM.Status == Enums.OrderStatus.Deleted.ToString());
                }

                // 根據訂單號碼篩選 (Cs_Ref)
                if (!string.IsNullOrEmpty(orderNo))
                {
                    query = query.Where(od => od.OrderM.Cs_Ref.Contains(orderNo));
                }

                // 根據揀貨單號篩選 (Mas_No)
                if (!string.IsNullOrEmpty(pickingNo))
                {
                    query = query.Where(od => od.OrderM.Mas_No.Contains(pickingNo));
                }

                // 根據發票號碼篩選 (InvoiceNos)
                if (!string.IsNullOrEmpty(invoiceNo))
                {
                    query = query.Where(od => od.OrderM.InvoiceNos.Contains(invoiceNo));
                }

                // 根據商品條碼篩選
                if (!string.IsNullOrEmpty(stkC))
                {
                    query = query.Where(od => od.Stk_C.Contains(stkC));
                }

                // 根據單據匯入日期範圍篩選
                if (startDate.HasValue)
                {
                    query = query.Where(od => od.OrderM.CreatedTime >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(od => od.OrderM.CreatedTime <= endDate.Value.AddDays(1));
                }

                // 執行查詢並排序
                var result = await query
                    .OrderByDescending(od => od.OrderM.CreatedTime)
                    .ThenByDescending(od => od.UpdatedTime)
                    .ToListAsync();

                // 呼叫 InvoiceUtility.GenerateFeedbackCsvRows
                var csvRows = GenerateFeedbackCsvRows(result);
          
                return csvRows;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢 OrderDetail 資料時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據單據匯入日期範圍取得訂單統計資料
        /// </summary>
        /// <param name="startDate">單據匯入日期(起)</param>
        /// <param name="endDate">單據匯入日期(迄)</param>
        /// <returns>包含四個統計數值的匿名物件</returns>
        public async Task<object> GetOrderStatisticsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 調整結束日期，包含整天的資料
                var adjustedEndDate = endDate.AddDays(1);

                // 建立查詢基礎
                var query = _context.OrderM
                    .AsNoTracking()
                    .Where(o => o.CreatedTime >= startDate && o.CreatedTime < adjustedEndDate);

                // 1. 取得匯入訂單數 : OrderM.count()
                var totalOrderCount = await query.CountAsync();

                // 2. 完成訂單數 : OrderM.Status in (FinishFull,FinishPart)
                var completedOrderCount = await query
                    .Where(o => o.Status == Enums.OrderStatus.FinishAll.ToString() || 
                               o.Status == Enums.OrderStatus.FinishPart.ToString())
                    .CountAsync();

                // 3. 取消訂單數 : OrderM.Status in (Deleted)
                var cancelledOrderCount = await query
                    .Where(o => o.Status == Enums.OrderStatus.Deleted.ToString())
                    .CountAsync();

                // 4. 未完成訂單數 : OrderM.Status = '' or null
                var incompleteOrderCount = await query
                    .Where(o => string.IsNullOrEmpty(o.Status))
                    .CountAsync();

                // 回傳包含四個統計數值的匿名物件
                return new
                {
                    取得匯入訂單數 = totalOrderCount,
                    完成訂單數 = completedOrderCount,
                    取消訂單數 = cancelledOrderCount,
                    未完成訂單數 = incompleteOrderCount
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"取得訂單統計資料時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據單據匯入日期範圍取得運輸統計資料
        /// </summary>
        /// <param name="startDate">單據匯入日期(起)</param>
        /// <param name="endDate">單據匯入日期(迄)</param>
        /// <returns>運輸統計資料集</returns>
        public async Task<List<TransportStatisticsResult>> GetTransportStatisticsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 調整結束日期，包含整天的資料
                var adjustedEndDate = endDate.AddDays(1);

                // 建立查詢基礎
                var query = _context.OrderM
                    .AsNoTracking()
                    .Where(o => o.CreatedTime >= startDate && o.CreatedTime < adjustedEndDate
                                && (o.Status == Enums.OrderStatus.FinishAll.ToString() || 
                               o.Status == Enums.OrderStatus.FinishPart.ToString()));

                // 1. 先依據 TranspotChannel Group，取得加總數，[TranspotChannel，加總數量]兩個欄位成為一個資料集A
                var datasetA = await query
                    .Where(o => !string.IsNullOrEmpty(o.TranspotChannel))
                    .GroupBy(o => o.TranspotChannel)
                    .Select(g => new { TranspotChannel = g.Key, TotalCount = g.Count() })
                    .ToListAsync();

                // 建立最終結果資料集C
                var datasetC = new List<TransportStatisticsResult>();

                // 2. 在依序在[資料集A] 之內，迴圈處理
                foreach (var itemA in datasetA)
                {
                    // 2.1 取出資料集A.資料列.[TranspotChannel]
                    // select Transpot，count(*) where TranspotChannel = 資料集A.資料列.[TranspotChannel]
                    // 取出[Transpot，加總數量]兩個欄位成為資料集B
                    var datasetB = await query
                        .Where(o => o.TranspotChannel == itemA.TranspotChannel && !string.IsNullOrEmpty(o.Transpot))
                        .GroupBy(o => o.Transpot)
                        .Select(g => new { Transpot = g.Key, Count = g.Count() })
                        .ToListAsync();

                    // 2.2 資料集B 先放入資料集C，再放入資料集A.資料列.[TranspotChannel，加總數量]
                    //foreach (var itemB in datasetB)
                    //{
                    //    datasetC.Add(new TransportStatisticsResult
                    //    {
                    //        Transpot = itemB.Transpot,
                    //        TranspotCount = itemB.Count.ToString()
                    //    });
                    //}
                    // 2.3 資料集A.資料列.[TranspotChannel，加總數量] 放入資料集C
                    datasetC.Add(new TransportStatisticsResult
                    {
                        Transpot = itemA.TranspotChannel,// + " 小計",
                        TranspotCount = itemA.TotalCount.ToString()
                    });
                    //datasetC.Add(new TransportStatisticsResult
                    //{
                    //    Transpot = "",
                    //    TranspotCount = ""
                    //});
                }

                // 3. 資料集C 最後一筆資料，[Transpot，加總數量] 改為 "總計"
                var totalCount = datasetA.Sum(item => item.TotalCount);
                datasetC.Add(new TransportStatisticsResult
                {
                    Transpot = "總計",
                    TranspotCount = totalCount.ToString()
                });

                return datasetC;
            }
            catch (Exception ex)
            {
                throw new Exception($"取得運輸統計資料時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據 Mas_No 更新 OrderM 的 ErpFeedBack_Status 為 'Y'
        /// </summary>
        /// <param name="masNo">訂單號碼</param>
        /// <returns>更新是否成功</returns>
        public async Task<bool> UpdateErpFeedBackStatusAsync(string masNo)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 查詢指定的訂單
                var orderM = await _context.OrderM
                    .FirstOrDefaultAsync(o => o.Mas_No == masNo);

                if (orderM == null)
                {
                    return false; // 找不到指定的訂單
                }

                // 更新 ErpFeedBack_Status 為 'Y'
                orderM.ErpFeedBack_Status = "Y";
                orderM.UpdatedTime = DateTime.Now;

                // 儲存變更到資料庫
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"更新 ErpFeedBack_Status 時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據單據匯入日期範圍查詢訂單資料
        /// </summary>
        /// <param name="startDate">單據匯入日期(起)</param>
        /// <param name="endDate">單據匯入日期(迄)</param>
        /// <returns>訂單資料集</returns>
        public async Task<List<OrderDataResult>> GetOrderDataByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                // 清除 Entity Framework 的快取，確保從資料庫重新取得最新資料
                _context.ChangeTracker.Clear();

                // 1. 先取回 UserAccount 這個資料集來備用
                var userAccounts = await _context.UserAccount
                    .AsNoTracking()
                    .ToDictionaryAsync(ua => ua.Account, ua => ua.AccountName);

                var query = from om in _context.OrderM
                           join od in _context.OrderDetail on om.Id equals od.OrderMId
                           where om.CreatedTime >= startDate && om.CreatedTime <= endDate
                           select new
                           {
                               om.Mas_No,
                               om.Status,
                               om.ErpFeedBack_Status,
                               om.Acc_Code,
                               om.Acc_Name,
                               od.Stk_C,
                               od.Stk_Name,
                               od.Stk_Qty,
                               om.Cs_Ref,
                               om.Our_Ref,
                               om.Transpot,
                               om.Ship_Staff,
                               om.Cancel_Staff
                           };

                var results = await query.AsNoTracking().ToListAsync();

                // 在記憶體中處理 Staff 欄位的邏輯，避免在 expression tree 中使用 out 參數
                var orderDataResults = results.Select((r, index) => new OrderDataResult
                {
                    RowNumber = index + 1, // 保留原始序號（用於其他用途）
                    Mas_No = r.Mas_No,
                    Status = r.Status == "FinishAll" || r.Status == "FinishPart" ? "已完成" : 
                                r.Status == "Deleted" ? "取消" : "未完成",
                    ErpFeedBack_Status = r.ErpFeedBack_Status == "Y" ? "已回傳" : "未回傳",
                    Acc_Code = r.Acc_Code,
                    Acc_Name = r.Acc_Name,
                    Stk_C = r.Stk_C,
                    Stk_Name = r.Stk_Name,
                    Stk_Qty = r.Stk_Qty,
                    Cs_Ref = r.Cs_Ref,
                    Our_Ref = r.Our_Ref,
                    Transopt = r.Transpot,
                    Staff = r.Status == "FinishAll" || r.Status == "FinishPart" ? 
                                 (userAccounts.TryGetValue(r.Ship_Staff, out var shipStaffName) ? shipStaffName : r.Ship_Staff) : 
                                 r.Status == "Deleted" ? 
                                 (userAccounts.TryGetValue(r.Cancel_Staff, out var cancelStaffName) ? cancelStaffName : r.Cancel_Staff) : ""
                                 }).ToList();
                
                return orderDataResults;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢訂單資料時發生錯誤: {ex.Message}");
            }
        }

        
    }

    /// <summary>
    /// 運輸統計結果模型
    /// </summary>
    public class TransportStatisticsResult
    {
        public string Transpot { get; set; }
        public string TranspotCount { get; set; }
    }

    /// <summary>
    /// 訂單資料查詢結果模型
    /// </summary>
    public class OrderDataResult
    {
        public int RowNumber { get; set; }
        public string Mas_No { get; set; }
        public string Status { get; set; }
        public string ErpFeedBack_Status { get; set; }
        public string Acc_Code { get; set; }
        public string Acc_Name { get; set; }
        public string Stk_C { get; set; }
        public string Stk_Name { get; set; }
        public int Stk_Qty { get; set; }
        public string Cs_Ref { get; set; }
        public string Our_Ref { get; set; }
        public string Transopt { get; set; }
        public string Staff { get; set; }
        
        /// <summary>
        /// 動態序號 - 用於在 DataGrid 中顯示連續的序號
        /// </summary>
        public int DisplayRowNumber { get; set; }
    }
}
