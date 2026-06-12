using System.Collections.Generic;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;
using System.Runtime.Intrinsics.Arm;

namespace PrintInvoice.BusinessComponent.Services
{
    public class PosInvoiceService
    {
        private readonly ShippingAuditContext _context;
        private readonly InvoiceRangeService _invoiceRangeService;

        public PosInvoiceService()
        {
            _context = new ShippingAuditContext();
            _invoiceRangeService = new InvoiceRangeService(_context);
        }

        /// <summary>
        /// 從資料庫取得當前日期時間
        /// </summary>
        /// <param name="context">資料庫上下文</param>
        /// <returns>資料庫的當前日期時間</returns>
        private async Task<DateTime> GetDatabaseCurrentDateTimeAsync(ShippingAuditContext context)
        {
            // 使用 ExecuteSqlRaw 查詢資料庫當前時間
            var connection = context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
            {
                await connection.OpenAsync();
            }
            
            try
            {
                var command = connection.CreateCommand();
                command.CommandText = "SELECT CURRENT_TIMESTAMP";
                var result = await command.ExecuteScalarAsync();
                
                if (result is DateTime dateTime)
                {
                    return dateTime;
                }
                
                // 如果結果不是 DateTime，嘗試轉換
                if (DateTime.TryParse(result?.ToString(), out var parsedDateTime))
                {
                    return parsedDateTime;
                }
                
                // 如果轉換失敗，回退到 DateTime.Now（不應該發生，但為了安全）
                return DateTime.Now;
            }
            finally
            {
                // 只有在我們打開連接時才關閉它
                if (!wasOpen && connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// 與開立發票時相同之明細合計金額（含運費／99901／99902 以出貨數計價之規則）。
        /// </summary>
        public static decimal SumOrderDetailInvoiceAmount(IReadOnlyList<OrderDetail> items)
        {
            if (items == null || items.Count == 0)
                return 0m;

            decimal sum = 0m;
            foreach (var item in items)
            {
                var qty = VirtualOrderDetailHelper.InvoiceQtyUseStkQty(item) ? item.Stk_Qty : item.Stk_Scanned_Qty;
                sum += (item.Net_Price ?? 0) * qty;
            }
            return sum;
        }

        /// <summary>
        /// 開立應稅和免稅發票
        /// </summary>
        /// <param name="context">外部傳入的資料庫上下文，用於 transaction 管理</param>
        /// <param name="orderM">主檔資料</param>
        /// <param name="taxedInvoiceData">應稅發票資料集</param>
        /// <param name="taxFreeInvoiceData">免稅發票資料集</param>
        /// <param name="shipmentNo">出貨單號</param>
        /// <param name="orderNo">訂單號碼</param>
        /// <returns>OfficialInvoiceNos：須配號且寫入 OrderM 之正式發票號；PrintInvoiceNos：含零元內部號，供列印明細／證明聯檔用</returns>
        public async Task<(bool Success, List<string> OfficialInvoiceNos, List<string> PrintInvoiceNos, string ErrorMessage)> CreateInvoicesAsync(
            ShippingAuditContext context,
            OrderM orderM,
            List<OrderDetail> taxedInvoiceData,
            List<OrderDetail> taxFreeInvoiceData,
            string shipmentNo,
            string mas_No)
        {
            var officialInvoiceNos = new List<string>();
            var printInvoiceNos = new List<string>();

            try
            {
                // 驗證輸入參數
                if (context == null)
                    return (false, officialInvoiceNos, printInvoiceNos, "資料庫上下文不能為空");

                if (string.IsNullOrEmpty(orderM.Cs_Ref))
                    return (false, officialInvoiceNos, printInvoiceNos, "訂單號碼不能為空");

                // 檢查是否有資料需要開立發票
                if ((taxedInvoiceData == null || taxedInvoiceData.Count == 0) &&
                    (taxFreeInvoiceData == null || taxFreeInvoiceData.Count == 0))
                {
                    return (false, officialInvoiceNos, printInvoiceNos, "沒有資料需要開立發票");
                }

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
                    // 開立應稅發票
                    if (taxedInvoiceData != null && taxedInvoiceData.Count > 0)
                    {
                        var taxedInvoiceResult = await CreateInvoiceAsync(context, orderM, taxedInvoiceData, shipmentNo, mas_No, true);
                        if (taxedInvoiceResult.Success)
                        {
                            printInvoiceNos.Add(taxedInvoiceResult.InvoiceNo);
                            if (taxedInvoiceResult.InvoiceTotalAmt != 0)
                                officialInvoiceNos.Add(taxedInvoiceResult.InvoiceNo);
                        }
                        else
                        {
                            if (transaction != null)
                            {
                                await transaction.RollbackAsync();
                            }
                            return (false, officialInvoiceNos, printInvoiceNos, $"開立應稅發票失敗: {taxedInvoiceResult.ErrorMessage}");
                        }
                    }

                    // 開立免稅發票
                    if (taxFreeInvoiceData != null && taxFreeInvoiceData.Count > 0)
                    {
                        var taxFreeInvoiceResult = await CreateInvoiceAsync(context, orderM, taxFreeInvoiceData, shipmentNo, mas_No, false);
                        if (taxFreeInvoiceResult.Success)
                        {
                            printInvoiceNos.Add(taxFreeInvoiceResult.InvoiceNo);
                            if (taxFreeInvoiceResult.InvoiceTotalAmt != 0)
                                officialInvoiceNos.Add(taxFreeInvoiceResult.InvoiceNo);
                        }
                        else
                        {
                            if (transaction != null)
                            {
                                await transaction.RollbackAsync();
                            }
                            return (false, officialInvoiceNos, printInvoiceNos, $"開立免稅發票失敗: {taxFreeInvoiceResult.ErrorMessage}");
                        }
                    }

                    // 只有在我們開始的 transaction 時才提交
                    if (transaction != null)
                    {
                        await transaction.CommitAsync();
                    }

                    return (true, officialInvoiceNos, printInvoiceNos, "發票開立成功");
                }
                catch (Exception ex)
                {
                    if (transaction != null)
                    {
                        await transaction.RollbackAsync();
                    }
                    return (false, officialInvoiceNos, printInvoiceNos, $"開立發票時發生錯誤: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                return (false, officialInvoiceNos, printInvoiceNos, $"處理發票開立時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 開立發票（應稅或免稅）
        /// </summary>
        /// <param name="context">資料庫上下文</param>
        /// <param name="orderM">主檔資料</param>
        /// <param name="items">商品資料</param>
        /// <param name="shipmentNo">出貨單號</param>
        /// <param name="orderNo">訂單號碼</param>
        /// <param name="isTaxed">是否為應稅發票</param>
        /// <returns>開立結果（InvoiceTotalAmt 為該張發票明細合計，供判斷是否為正式配號）</returns>
        private async Task<(bool Success, string InvoiceNo, string ErrorMessage, decimal InvoiceTotalAmt)> CreateInvoiceAsync(
            ShippingAuditContext context,
            OrderM orderM,
            List<OrderDetail> items,
            string shipmentNo,
            string mas_No,
            bool isTaxed)
        {
            try
            {                
                var orderNo = orderM.Cs_Ref;
                var buyerBan = orderM.Tax_Ref;
                var cross_border = orderM.Cross_Border;

                var totalAmt = SumOrderDetailInvoiceAmount(items);

                // 取得下一個發票號碼（須先算金額：本國零元不占用字軌／正式號碼）
                (string invoiceNo, string randomNumber, string errorMessage) invoiceResult = (string.Empty, string.Empty, string.Empty);

                if (!string.IsNullOrEmpty(cross_border) && cross_border == "跨境")
                {
                    invoiceResult.randomNumber = "9999";

                    // 查詢跨境訂單中最大的發票號碼
                    var maxInvoiceNo = await context.PosInvoice
                        .Where(x => x.Cross_Border == "跨境" && !string.IsNullOrEmpty(x.InvoiceNo))
                        .Select(x => x.InvoiceNo)
                        .ToListAsync();

                    if (maxInvoiceNo != null && maxInvoiceNo.Count > 0)
                    {
                        long maxNumber = 0;
                        foreach (var invNo in maxInvoiceNo)
                        {
                            if (long.TryParse(invNo, out long number))
                            {
                                if (number > maxNumber)
                                    maxNumber = number;
                            }
                        }

                        invoiceResult.invoiceNo = (maxNumber + 1).ToString("D10");
                    }
                    else
                    {
                        invoiceResult.invoiceNo = "0000000001";
                    }
                }
                else if ((string.IsNullOrEmpty(cross_border) || cross_border.ToLower() == "null") && totalAmt == 0)
                {
                    invoiceResult.randomNumber = "0000";

                    var maxInvoiceNo = await context.PosInvoice
                        .Where(x => x.Cross_Border == "零元" && !string.IsNullOrEmpty(x.InvoiceNo))
                        .Select(x => x.InvoiceNo)
                        .ToListAsync();

                    if (maxInvoiceNo != null && maxInvoiceNo.Count > 0)
                    {
                        long maxNumber = 0;
                        foreach (var invNo in maxInvoiceNo)
                        {
                            if (long.TryParse(invNo, out long number))
                            {
                                if (number > maxNumber)
                                    maxNumber = number;
                            }
                        }

                        invoiceResult.invoiceNo = (maxNumber + 1).ToString("D10");
                    }
                    else
                    {
                        invoiceResult.invoiceNo = "0000000001";
                    }
                }
                else if (string.IsNullOrEmpty(cross_border) || cross_border.ToLower() == "null")
                {
                    invoiceResult = await _invoiceRangeService.GetNextInvoiceNumberAsync(context);
                    if (string.IsNullOrEmpty(invoiceResult.invoiceNo))
                    {
                        var taxTypeText = isTaxed ? "應稅" : "免稅";
                        return (false, "", $"無法取得{taxTypeText}發票號碼: {invoiceResult.errorMessage}", totalAmt);
                    }
                }

                if (string.IsNullOrEmpty(invoiceResult.invoiceNo))
                {
                    var taxTypeText = isTaxed ? "應稅" : "免稅";
                    return (false, "", $"{taxTypeText}發票：無法產生發票號碼（請確認訂單來源設定）", totalAmt);
                }

                decimal taxAmt = 0;
                decimal salesAmt = 0;
                decimal freeTaxSalesAmt = 0;

                if (isTaxed)
                {
                    if (!string.IsNullOrEmpty(buyerBan))
                    {
                        // 應稅發票：計算稅額
                        salesAmt = Math.Round(totalAmt / 1.05m, 0, MidpointRounding.AwayFromZero);
                        taxAmt = totalAmt - salesAmt; // 稅率
                    }
                    else
                    {
                        salesAmt = totalAmt;
                    }
                }
                else
                {
                    // 免稅發票
                    freeTaxSalesAmt = totalAmt;
                }

                var printMark = orderM.PrintMark;
                var isDonated = string.IsNullOrEmpty(orderM.IsDonated) ? "" : orderM.IsDonated;
                var npoBan = orderM.NpoBan;
                var carrierType = "";
                //var carrierName = "";
                var carrierId1 = string.IsNullOrEmpty(orderM.CarrierId) ? "" : orderM.CarrierId;
                var carrierId2 = string.IsNullOrEmpty(orderM.CarrierId) ? "" : orderM.CarrierId;
                if (!string.IsNullOrEmpty(carrierId1))
                {
                    if (carrierId1.Length == 8)
                    {
                        carrierType = "3J0002";//手機條碼
                    }
                    else
                    {
                        carrierType = "CQ0001";//自然人憑證條碼
                    }
                }

                // 從資料庫取得當前日期時間
                var dbCurrentDateTime = await GetDatabaseCurrentDateTimeAsync(context);

                // 建立發票主檔
                var posInvoice = new PosInvoice
                {
                    InvoiceNo = invoiceResult.invoiceNo,
                    RandomNumber = invoiceResult.randomNumber,
                    InvoiceDate = dbCurrentDateTime,
                    BusinessDate = dbCurrentDateTime,
                    SellerBAN = Setting.SellerBan,
                    BuyerBAN = buyerBan,
                    OrderNo = orderNo,
                    Mas_No = mas_No,
                    ShipmentNo = shipmentNo,
                    TaxType = isTaxed ? "1" : "3", // 1=應稅, 3=免稅
                    TaxRate = isTaxed ? (decimal?)0.05 : 0,
                    SalesAmt = salesAmt,//isTaxed ? salesAmt : 0,
                    TaxAmt = taxAmt,
                    FreeTaxSalesAmt = freeTaxSalesAmt,//isTaxed ? 0 : totalAmt, // 免稅銷售額
                    TotalAmt = totalAmt,
                    ZeroTaxSalesAmt = 0,
                    State = 1,
                    ActionState = 1,
                    MainRemark = "** 退貨時請攜帶電子發票證明聯",
                    CreatedBy = Setting.Account,
                    CreatedTime = DateTime.Now,
                    UpdatedBy = Setting.Account,
                    UpdatedTime = DateTime.Now,
                    PrintMark = printMark,
                    DonateMark = isDonated,
                    NPOBAN = npoBan,
                    CarrierType = carrierType,
                    CarrierId1 = carrierId1,
                    CarrierId2 = carrierId2,
                    Cross_Border = (string.IsNullOrEmpty(cross_border) || cross_border.ToLower() == "null") && totalAmt == 0
                        ? "零元"
                        : cross_border,
                };

                context.PosInvoice.Add(posInvoice);
                await context.SaveChangesAsync();

                var sequenceNo = 0;
                var invoiceDetails = new List<PosInvoiceDetail>();
                var totalCalculatedTaxAmt = 0m; // 明細稅額加總
                var maxTotalAmtIndex = -1; // 最大 TotalAmt 的索引
                var maxTotalAmt = 0m; // 最大 TotalAmt 值

                // 第一階段：建立發票明細並計算稅額
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    var qty = VirtualOrderDetailHelper.InvoiceQtyUseStkQty(item) ? item.Stk_Qty : item.Stk_Scanned_Qty;
                    var itemTotalAmt = (item.Net_Price ?? 0) * qty;
                    decimal itemTaxAmt = 0;
                    decimal itemSalesAmt = 0;
                    decimal itemFreeTaxSalesAmt = 0;

                    if (isTaxed)
                    {
                        if (!string.IsNullOrEmpty(buyerBan))
                        {
                            // 應稅發票：計算稅額
                            itemSalesAmt = Math.Round(itemTotalAmt / 1.05m, 0, MidpointRounding.AwayFromZero);
                            itemTaxAmt = itemTotalAmt - itemSalesAmt; // 稅率
                            totalCalculatedTaxAmt += itemTaxAmt; // 累計明細稅額
                        }
                        else
                        {
                            itemSalesAmt = itemTotalAmt;
                        }                       
                    }
                    else
                    {
                        // 免稅商品
                        itemFreeTaxSalesAmt = itemTotalAmt;
                    }

                    // 記錄最大 TotalAmt 的索引
                    if (itemTotalAmt > maxTotalAmt)
                    {
                        maxTotalAmt = itemTotalAmt;
                        maxTotalAmtIndex = i;
                    }

                    sequenceNo++;
                    var posInvoiceDetail = new PosInvoiceDetail
                    {
                        SequenceNo = sequenceNo,
                        InvoiceNo = invoiceResult.invoiceNo,
                        InvoiceOid = posInvoice.OID,
                        ItemName = item.Stk_Name,
                        Qty = qty,
                        Unit = "個",
                        UnitPrice = item.Net_Price ?? 0,
                        SalesAmt = itemSalesAmt,
                        TaxAmt = itemTaxAmt,
                        FreeTaxSalesAmt = itemFreeTaxSalesAmt, // 免稅銷售額
                        TotalAmt = itemTotalAmt,
                        ZeroTaxSalesAmt = 0,
                        DiscountAmt = 0,
                        HealthyAmt = 0,
                        ItemID = item.Stk_C,
                        TaxType = isTaxed ? "1" : "3", // 1=應稅, 3=免稅
                        RelateNumber = "",
                        Remark = "",
                        CreatedBy = Setting.Account,
                        UpdatedBy = Setting.Account,
                        CreatedTime = DateTime.Now,
                        UpdatedTime = DateTime.Now
                    };

                    invoiceDetails.Add(posInvoiceDetail);
                }

                // 第二階段：檢核稅差並調整
                if (isTaxed && !string.IsNullOrEmpty(buyerBan))
                {
                    var taxDifference = taxAmt - totalCalculatedTaxAmt; // 主檔稅額 - 明細稅額加總
                    
                    if (Math.Abs(taxDifference) > 0.01m) // 如果有稅差（容許0.01的誤差）
                    {
                        if (maxTotalAmtIndex >= 0 && maxTotalAmtIndex < invoiceDetails.Count)
                        {
                            // 將稅差調整到 TotalAmt 最大的那一筆明細
                            var targetDetail = invoiceDetails[maxTotalAmtIndex];
                            targetDetail.TaxAmt += taxDifference;
                            
                            // 重新計算該明細的 SalesAmt（因為 TotalAmt = SalesAmt + TaxAmt）
                            targetDetail.SalesAmt = targetDetail.TotalAmt - targetDetail.TaxAmt;
                            
                            // 記錄調整資訊（可選）
                            targetDetail.Remark = $"稅差調整: {taxDifference:F2}";
                        }
                    }
                }

                // 第三階段：將所有明細加入資料庫
                foreach (var detail in invoiceDetails)
                {
                    context.PosInvoiceDetail.Add(detail);
                }

                await context.SaveChangesAsync();
                return (true, invoiceResult.invoiceNo, "", totalAmt);
            }
            catch (Exception ex)
            {
                var taxTypeText = isTaxed ? "應稅" : "免稅";
                return (false, "", $"開立{taxTypeText}發票時發生錯誤: {ex.Message}", 0m);
            }
        }

        /// <summary>
        /// 根據查詢條件搜尋 POS 發票資料
        /// </summary>
        /// <param name="invoiceDate">發票日期</param>
        /// <param name="invoiceNumber">發票號碼</param>
        /// <param name="sellerTaxId">賣方統編</param>
        /// <param name="orderNumber">訂單號碼</param>
        /// <param name="shippingNumber">出貨單號</param>
        /// <param name="invoiceStatus">發票狀態(發票開立、發票作廢、折讓開立)</param>
        /// <returns>查詢結果</returns>
        public async Task<List<PosInvoice>> GetPosInvoiceBySearchCriteriaAsync(
            DateTime? invoiceDate = null,
            string invoiceNumber = null,
            string sellerTaxId = null,
            string orderNumber = null,
            string shippingNumber = null,
            string invoiceStatus = null,
            string uploadStatus = null)
        {
            try
            {
                
                //var query = _context.PosInvoice.AsNoTracking().AsQueryable();

                // 以未限制狀態為基礎查詢，後續依發票狀態套用條件
                var query = _context.PosInvoice
                    .AsNoTracking()
                    .AsQueryable();


                // 根據發票日期篩選
                if (invoiceDate.HasValue)
                {
                    var startDate = invoiceDate.Value.Date;
                    var endDate = startDate.AddDays(1);
                    query = query.Where(x => x.InvoiceDate >= startDate && x.InvoiceDate < endDate);
                }

                // 根據發票號碼篩選
                if (!string.IsNullOrWhiteSpace(invoiceNumber))
                {
                    query = query.Where(x => x.InvoiceNo.Contains(invoiceNumber));
                }

                // 根據賣方統編篩選
                if (!string.IsNullOrWhiteSpace(sellerTaxId))
                {
                    query = query.Where(x => x.SellerBAN != null && x.SellerBAN.Contains(sellerTaxId));
                }

                // 根據訂單號碼篩選
                if (!string.IsNullOrWhiteSpace(orderNumber))
                {
                    query = query.Where(x => x.OrderNo != null && x.OrderNo.Contains(orderNumber));
                }

                // 根據出貨單號篩選
                if (!string.IsNullOrWhiteSpace(shippingNumber))
                {
                    query = query.Where(x => x.ShipmentNo != null && x.ShipmentNo.Contains(shippingNumber));
                }

                // 根據是否上傳篩選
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

                // 根據發票狀態篩選(發票開立、發票作廢、折讓開立)
                if (!string.IsNullOrWhiteSpace(invoiceStatus))
                {
                    if (invoiceStatus == "發票開立")
                    {
                        // 已開立且未作廢       
                        query = query.Where(x => x.State == 1
                                              //&& !_context.PosInvoice.Any(a => a.InvoiceNo == x.InvoiceNo
                                              //                              && (a.State == 4))
                                                                            );
                    }
                    else if (invoiceStatus == "發票作廢")
                    {
                        // 已作廢
                        //query = query.Where(x => x.State == 2 && x.CancelDate.HasValue);
                        query = query.Where(x => x.State == 2);
                    }
                    else if (invoiceStatus == "折讓開立")
                    {
                        // 折讓已開立
                        query = query.Where(x => x.State == 4);
                    }
                    //else if (invoiceStatus == "折讓作廢")
                    //{
                    //    // 折讓已開立
                    //    query = query.Where(x => x.State == 5);
                    //}
                }
                else
                {
                    // 預設顯示開立或作廢的發票（不含折讓）
                    query = query.Where(x => x.State == 1 || x.State == 2);
                }

                // 按發票日期降序排列
                var result = await query
                    .OrderByDescending(x => x.InvoiceDate)
                    .ThenByDescending(x => x.CreatedTime)
                    .ToListAsync();

                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢 POS 發票資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 根據查詢條件搜尋 POS 發票資料（同步版本）
        /// </summary>
        /// <param name="invoiceDate">發票日期</param>
        /// <param name="orderNumber">訂單號碼</param>
        /// <param name="shippingNumber">出貨單號</param>
        /// <param name="invoiceVoid">發票作廢狀態</param>
        /// <returns>查詢結果</returns>
        public List<PosInvoice> GetPosInvoiceBySearchCriteria(
            DateTime? invoiceDate = null,
            string invoiceNumber = null,
            string sellerTaxId = null,
            string orderNumber = null,
            string shippingNumber = null,
            string invoiceVoid = null)
        {
            try
            {
                var query = _context.PosInvoice.AsQueryable();

                // 根據發票日期篩選
                if (invoiceDate.HasValue)
                {
                    var startDate = invoiceDate.Value.Date;
                    var endDate = startDate.AddDays(1);
                    query = query.Where(x => x.InvoiceDate >= startDate && x.InvoiceDate < endDate);
                }

                // 根據發票號碼篩選
                if (!string.IsNullOrWhiteSpace(invoiceNumber))
                {
                    query = query.Where(x => x.InvoiceNo.Contains(invoiceNumber));
                }

                // 根據賣方統編篩選
                if (!string.IsNullOrWhiteSpace(sellerTaxId))
                {
                    query = query.Where(x => x.SellerBAN != null && x.SellerBAN.Contains(sellerTaxId));
                }

                // 根據訂單號碼篩選
                if (!string.IsNullOrWhiteSpace(orderNumber))
                {
                    query = query.Where(x => x.OrderNo != null && x.OrderNo.Contains(orderNumber));
                }

                // 根據出貨單號篩選
                if (!string.IsNullOrWhiteSpace(shippingNumber))
                {
                    query = query.Where(x => x.ShipmentNo != null && x.ShipmentNo.Contains(shippingNumber));
                }

                // 根據發票作廢狀態篩選
                if (!string.IsNullOrWhiteSpace(invoiceVoid) && invoiceVoid != "全部")
                {
                    if (invoiceVoid == "是")
                    {
                        // 已作廢：有作廢日期
                        query = query.Where(x => x.CancelDate.HasValue);
                    }
                    else if (invoiceVoid == "否")
                    {
                        // 未作廢：沒有作廢日期
                        query = query.Where(x => !x.CancelDate.HasValue);
                    }
                }

                // 按發票日期降序排列
                var result = query
                    .OrderByDescending(x => x.InvoiceDate)
                    .ThenByDescending(x => x.CreatedTime)
                    .ToList();

                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢 POS 發票資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 根據發票號碼查詢發票主檔和明細資料
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <returns>包含發票主檔和明細資料的元組</returns>
        public async Task<(PosInvoice Invoice, List<PosInvoiceDetail> Details)> GetInvoiceByInvoiceNoAsync(string invoiceNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    throw new ArgumentException("發票號碼不能為空");
                }

                // 查詢發票主檔
                //var invoice = await _context.PosInvoice
                //    .AsNoTracking()
                //    .FirstOrDefaultAsync(x => x.InvoiceNo == invoiceNo && x.State == 1);
                var invoice = await _context.PosInvoice
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.InvoiceNo == invoiceNo);

                if (invoice == null)
                {
                    return (null, new List<PosInvoiceDetail>());
                }

                // 查詢發票明細
                var details = await _context.PosInvoiceDetail
                    .AsNoTracking()
                    .Where(x => x.InvoiceNo == invoiceNo && x.InvoiceOid == invoice.OID)
                    .OrderBy(x => x.SequenceNo)
                    .ToListAsync();

                return (invoice, details);
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢發票資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 根據發票號碼查詢發票主檔和明細資料（同步版本）
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <returns>包含發票主檔和明細資料的元組</returns>
        public (PosInvoice Invoice, List<PosInvoiceDetail> Details) GetInvoiceByInvoiceNo(string invoiceNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    throw new ArgumentException("發票號碼不能為空");
                }

                // 查詢發票主檔
                var invoice = _context.PosInvoice
                    .AsNoTracking()
                    .FirstOrDefault(x => x.InvoiceNo == invoiceNo && x.State == 1);

                if (invoice == null)
                {
                    return (null, new List<PosInvoiceDetail>());
                }

                // 查詢發票明細
                var details = _context.PosInvoiceDetail
                    .AsNoTracking()
                    .Where(x => x.InvoiceNo == invoiceNo && x.InvoiceOid == invoice.OID)
                    .OrderBy(x => x.SequenceNo)
                    .ToList();

                return (invoice, details);
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢發票資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 作廢發票
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="loginAccount">系統登入帳號</param>
        /// <returns>作廢結果</returns>
        public async Task<(bool Success, string ErrorMessage)> VoidInvoiceAsync(string invoiceNo, string loginAccount)
        {
            return await VoidInvoiceAsync(invoiceNo, loginAccount, null);
        }

        /// <summary>
        /// 作廢發票（包含作廢原因）
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="loginAccount">系統登入帳號</param>
        /// <param name="cancelReason">作廢原因</param>
        /// <returns>作廢結果</returns>
        public async Task<(bool Success, string ErrorMessage)> VoidInvoiceAsync(string invoiceNo, string loginAccount, string cancelReason)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                if (string.IsNullOrWhiteSpace(loginAccount))
                {
                    return (false, "系統登入帳號不能為空");
                }

                // 查詢發票是否存在
                var invoice = await _context.PosInvoice
                    .FirstOrDefaultAsync(x => x.InvoiceNo == invoiceNo);

                if (invoice == null)
                {
                    return (false, $"找不到發票號碼為 {invoiceNo} 的發票");
                }

                // 檢查發票是否已經作廢
                if (invoice.CancelDate.HasValue)
                {
                    return (false, $"發票號碼 {invoiceNo} 已經作廢，無法重複作廢");
                }

                // 更新發票狀態
                invoice.State = 2;
                invoice.ActionState = 2;
                invoice.CancelDate = DateTime.Now;
                invoice.CancelRemark = cancelReason;
                invoice.UpdatedTime = DateTime.Now;
                invoice.UpdatedBy = loginAccount;

                // 儲存變更
                await _context.SaveChangesAsync();
                return (true, "發票作廢成功");
            }
            catch (Exception ex)
            {
                return (false, $"作廢發票時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 作廢發票（同步版本）
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="loginAccount">系統登入帳號</param>
        /// <returns>作廢結果</returns>
        public (bool Success, string ErrorMessage) VoidInvoice(string invoiceNo, string loginAccount)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                if (string.IsNullOrWhiteSpace(loginAccount))
                {
                    return (false, "系統登入帳號不能為空");
                }

                // 查詢發票是否存在
                var invoice = _context.PosInvoice
                    .FirstOrDefault(x => x.InvoiceNo == invoiceNo);

                if (invoice == null)
                {
                    return (false, $"找不到發票號碼為 {invoiceNo} 的發票");
                }

                // 檢查發票是否已經作廢
                if (invoice.CancelDate.HasValue)
                {
                    return (false, $"發票號碼 {invoiceNo} 已經作廢，無法重複作廢");
                }

                // 更新發票狀態
                invoice.State = 2;
                invoice.ActionState = 2;
                invoice.CancelDate = DateTime.Now;
                invoice.UpdatedTime = DateTime.Now;
                invoice.UpdatedBy = loginAccount;

                // 儲存變更
                _context.SaveChanges();

                return (true, "發票作廢成功");
            }
            catch (Exception ex)
            {
                return (false, $"作廢發票時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 重新列印發票
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="loginAccount">系統登入帳號</param>
        /// <returns>重新列印結果</returns>
        public async Task<(bool Success, string ErrorMessage)> ReprintInvoiceAsync(string invoiceNo, string loginAccount)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                if (string.IsNullOrWhiteSpace(loginAccount))
                {
                    return (false, "系統登入帳號不能為空");
                }

                // 查詢發票是否存在
                var invoice = await _context.PosInvoice
                    .FirstOrDefaultAsync(x => x.InvoiceNo == invoiceNo);

                if (invoice == null)
                {
                    return (false, $"找不到發票號碼為 {invoiceNo} 的發票");
                }

                // 檢查發票是否已經作廢
                if (invoice.CancelDate.HasValue)
                {
                    return (false, $"發票號碼 {invoiceNo} 已經作廢，無法重新列印");
                }

                // 更新發票的重新列印時間和操作者
                invoice.UpdatedTime = DateTime.Now;
                invoice.UpdatedBy = loginAccount;

                // 儲存變更
                await _context.SaveChangesAsync();

                // TODO: 在這裡可以添加實際的列印邏輯
                // 例如：呼叫印表機服務、生成列印檔案等

                return (true, "發票重新列印成功");
            }
            catch (Exception ex)
            {
                return (false, $"重新列印發票時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 重新列印發票（同步版本）
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="loginAccount">系統登入帳號</param>
        /// <returns>重新列印結果</returns>
        public (bool Success, string ErrorMessage) ReprintInvoice(string invoiceNo, string loginAccount)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrWhiteSpace(invoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                if (string.IsNullOrWhiteSpace(loginAccount))
                {
                    return (false, "系統登入帳號不能為空");
                }

                // 查詢發票是否存在
                var invoice = _context.PosInvoice
                    .FirstOrDefault(x => x.InvoiceNo == invoiceNo);

                if (invoice == null)
                {
                    return (false, $"找不到發票號碼為 {invoiceNo} 的發票");
                }

                // 檢查發票是否已經作廢
                if (invoice.CancelDate.HasValue)
                {
                    return (false, $"發票號碼 {invoiceNo} 已經作廢，無法重新列印");
                }

                // 更新發票的重新列印時間和操作者
                invoice.UpdatedTime = DateTime.Now;
                invoice.UpdatedBy = loginAccount;

                // 儲存變更
                _context.SaveChanges();

                // TODO: 在這裡可以添加實際的列印邏輯
                // 例如：呼叫印表機服務、生成列印檔案等

                return (true, "發票重新列印成功");
            }
            catch (Exception ex)
            {
                return (false, $"重新列印發票時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據訂單號碼和發票號碼查詢狀態為1的發票資料
        /// </summary>
        /// <param name="orderNo">訂單號碼（可選）</param>
        /// <param name="invoiceNo">發票號碼（可選）</param>
        /// <returns>符合條件的發票資料集</returns>
        public async Task<List<PosInvoice>> GetInvoicesForAllowanceAsync(string orderNo = null, string invoiceNo = null, DateTime? invoiceDate = null)
        {
            try
            {
                // 驗證輸入參數：至少需要輸入其中一個值
                if (string.IsNullOrWhiteSpace(orderNo) && string.IsNullOrWhiteSpace(invoiceNo) && string.IsNullOrWhiteSpace(invoiceDate.Value.ToString()))
                {
                    throw new ArgumentException("至少需要輸入其中一個值");
                }

                // 1.先查出 State = 1 的發票號碼
                // 2.然後這些發票號碼在 PosInvoice 都沒有出現過 State in(2) 的資料
                var query = _context.PosInvoice
                    .AsNoTracking()
                    .Where(x => x.State == 1 && x.Cross_Border != "跨境" && x.Cross_Border != "零元");

                // 根據輸入的參數動態添加查詢條件
                if (!string.IsNullOrWhiteSpace(orderNo))
                {
                    query = query.Where(x => x.OrderNo == orderNo);
                }

                if (!string.IsNullOrWhiteSpace(invoiceNo))
                {
                    query = query.Where(x => x.InvoiceNo == invoiceNo);
                }

                // 根據發票日期篩選
                if (invoiceDate.HasValue)
                {
                    var startDate = invoiceDate.Value.Date;
                    var endDate = startDate.AddDays(1);
                    query = query.Where(x => x.InvoiceDate >= startDate && x.InvoiceDate < endDate);
                }

                var invoices = await query
                    .OrderByDescending(x => x.CreatedTime)
                    .ToListAsync();

                return invoices;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢發票資料時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 新增折讓資料
        /// </summary>
        /// <param name="invoice">發票主檔資料</param>
        /// <param name="invoiceDetails">發票明細資料</param>
        /// <returns>新增結果，包含是否成功和失敗原因</returns>
        public async Task<(bool Success, string ErrorMessage)> CreateAllowanceAsync(PosInvoice invoice, List<PosInvoiceDetail> invoiceDetails)
        {
            try
            {
                // 驗證輸入參數
                if (invoice == null)
                {
                    return (false, "發票主檔資料不能為空");
                }

                if (invoiceDetails == null || invoiceDetails.Count == 0)
                {
                    return (false, "發票明細資料不能為空");
                }

                if (string.IsNullOrWhiteSpace(invoice.InvoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                // 檢查是否已經在 transaction 中
                var isInTransaction = _context.Database.CurrentTransaction != null;
                IDbContextTransaction transaction = null;

                // 只有在沒有現有 transaction 時才開始新的 transaction
                if (!isInTransaction)
                {
                    transaction = await _context.Database.BeginTransactionAsync();
                }

                try
                {
                    //// 檢查發票是否已經存在(發票作廢，折讓開立，折讓作廢)
                    //var existingInvoice = await _context.PosInvoice
                    //    .FirstOrDefaultAsync(x => x.InvoiceNo == invoice.InvoiceNo &&
                    //                                (x.State == 2 || x.State == 4 || x.State == 5));

                    //if (existingInvoice != null)
                    //{
                    //    if (transaction != null)
                    //    {
                    //        await transaction.RollbackAsync();
                    //    }
                    //    return (false, $"發票號碼 {invoice.InvoiceNo} 已存在，無法重複新增");
                    //}

                    // 設定折讓相關資訊
                    //invoice.AllowanceNo = Setting.MachineNo + DateTime.Now.ToString("yyyyMMddHHmmssfff");
                    invoice.State = 4;
                    invoice.ActionState = 4;
                    invoice.AllowanceDate = DateTime.Now;
                    invoice.BusinessDate = DateTime.Now;
                    invoice.UpdatedTime = DateTime.Now;
                    invoice.UpdatedBy = invoice.UpdatedBy ?? invoice.CreatedBy;
                    
                    // 重置 OID 以避免主鍵衝突
                    invoice.OID = 0;

                    // 新增發票主檔
                    _context.PosInvoice.Add(invoice);
                    await _context.SaveChangesAsync();

                    // 新增發票明細
                    foreach (var detail in invoiceDetails)
                    {
                        // 設定折讓相關欄位
                        detail.UpdatedTime = DateTime.Now;
                        detail.UpdatedBy = detail.UpdatedBy ?? detail.CreatedBy;
                        
                        // 重置 OID 以避免主鍵衝突
                        detail.OID = 0;
                        detail.InvoiceOid = invoice.OID;

                        // 如果有折讓金額，可以設定相關欄位
                        // 這裡可以根據業務需求調整

                        _context.PosInvoiceDetail.Add(detail);
                    }

                    // 儲存變更
                    await _context.SaveChangesAsync();

                    // 根據勾選的資料列寫入 OrderDetail
                    await WriteSelectedItemsToOrderDetailAsync(invoice, invoiceDetails);

                    // 只有在我們開始的 transaction 時才提交
                    if (transaction != null)
                    {
                        await transaction.CommitAsync();
                    }

                    // 產生折讓開立的txt檔案
                    try
                    {
                        var fileExportService = new FileExportService();
                        string filePath = await fileExportService.GenerateTxtFileAsync(UploadFileType.Pos_Allowance, Setting.SellerBan, invoice.InvoiceNo, invoice.AllowanceNo);
                    }
                    catch (Exception ex)
                    {
                        // 記錄錯誤但不中斷流程
                        System.Diagnostics.Debug.WriteLine($"產生折讓開立txt檔案失敗: {ex.Message}");
                    }

                    return (true, "折讓資料新增成功");
                }
                catch (Exception ex)
                {
                    if (transaction != null)
                    {
                        await transaction.RollbackAsync();
                    }
                    return (false, $"新增折讓資料時發生錯誤: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                return (false, $"處理折讓資料新增時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據勾選的資料列寫入 OrderDetail
        /// </summary>
        /// <param name="invoice">發票主檔資料</param>
        /// <param name="invoiceDetails">勾選的發票明細資料</param>
        private async Task WriteSelectedItemsToOrderDetailAsync(PosInvoice invoice, List<PosInvoiceDetail> invoiceDetails)
        {
            try
            {
                // 根據發票號碼找到對應的 OrderM
                var orderM = await _context.OrderM
                    .FirstOrDefaultAsync(o => o.InvoiceNos != null && o.InvoiceNos.Contains(invoice.InvoiceNo));

                if (orderM == null)
                {
                    // 如果找不到對應的 OrderM，記錄警告但不中斷流程
                    System.Diagnostics.Debug.WriteLine($"找不到發票號碼 {invoice.InvoiceNo} 對應的 OrderM");
                    return;
                }

                // 為每個勾選的明細項目建立 OrderDetail 記錄
                foreach (var detail in invoiceDetails)
                {
                    // 檢查是否已經存在相同的 OrderDetail 記錄
                    var existingOrderDetail = await _context.OrderDetail
                        .FirstOrDefaultAsync(od => od.OrderMId == orderM.Id && 
                                                  od.Stk_C == detail.ItemID &&
                                                  od.Stk_Name == detail.ItemName);

                    if (existingOrderDetail == null)
                    {
                        // 如果不存在，建立新的 OrderDetail 記錄
                        var newOrderDetail = new OrderDetail
                        {
                            OrderMId = orderM.Id,
                            Stk_C = detail.ItemID ?? "",
                            Stk_Name = detail.ItemName ?? "",
                            Net_Price = detail.UnitPrice,
                            Stk_Qty = (int)(detail.Qty ?? 0),
                            Tax_Type = detail.TaxType == "1" ? 1 : 3, // 1=應稅, 3=免稅
                            Item_Pk_No = 0, // 可以根據需要設定
                            Item_Remark = detail.Remark ?? "",
                            Stk_Scanned_Qty = 0, // 折讓項目初始掃描數量為0
                            CreatedBy = invoice.UpdatedBy ?? "System",
                            CreatedTime = DateTime.Now
                        };

                        _context.OrderDetail.Add(newOrderDetail);
                    }
                    else
                    {
                        // 如果已存在，更新相關欄位
                        existingOrderDetail.Net_Price = detail.UnitPrice;
                        existingOrderDetail.Stk_Qty = (int)(detail.Qty ?? 0);
                        existingOrderDetail.Tax_Type = detail.TaxType == "1" ? 1 : 3;
                        existingOrderDetail.Item_Remark = detail.Remark ?? "";
                        existingOrderDetail.UpdatedBy = invoice.UpdatedBy ?? "System";
                        existingOrderDetail.UpdatedTime = DateTime.Now;

                        _context.Entry(existingOrderDetail).State = EntityState.Modified;
                    }
                }

                // 儲存變更
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // 記錄錯誤但不中斷流程
                System.Diagnostics.Debug.WriteLine($"寫入 OrderDetail 時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 根據發票號碼和狀態更新 PosInvoice 的上傳時間欄位
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <param name="status">狀態 (1, 2, 4, 5)</param>
        /// <returns>更新結果，包含是否成功和錯誤訊息</returns>
        public async Task<(bool Success, string ErrorMessage)> UpdateUploadFileToBankProAsync(string invoiceNo, int status)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrEmpty(invoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                // 只處理狀態 1, 2, 4, 5
                if (status != 1 && status != 2 && status != 4 && status != 5)
                {
                    return (false, $"狀態值 {status} 不需要更新");
                }

                // 查詢 PosInvoice
                var posInvoice = await _context.PosInvoice
                    .Where(x => x.State == status && x.InvoiceNo == invoiceNo)
                    .OrderByDescending(x => x.CreatedTime)
                    .FirstOrDefaultAsync();

                if (posInvoice == null)
                {
                    LogService.Instance.LogInfo("PosInvoiceService", $"找不到對應的 PosInvoice: State={status}, InvoiceNo={invoiceNo}");
                    return (false, $"找不到對應的 PosInvoice: State={status}, InvoiceNo={invoiceNo}");
                }

                // 根據狀態更新對應欄位
                DateTime currentTime = DateTime.Now;
                switch (status)
                {
                    case 1:
                        posInvoice.UploadFileToBankPro_1 = currentTime;
                        break;
                    case 2:
                        posInvoice.UploadFileToBankPro_2 = currentTime;
                        break;
                    case 4:
                        posInvoice.UploadFileToBankPro_4 = currentTime;
                        break;
                    case 5:
                        posInvoice.UploadFileToBankPro_5 = currentTime;
                        break;
                }

                // 儲存變更
                await _context.SaveChangesAsync();
                LogService.Instance.LogInfo("PosInvoiceService", $"成功更新 PosInvoice: InvoiceNo={invoiceNo}, State={status}, UploadFileToBankPro_{status}={currentTime}");
                
                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("PosInvoiceService", $"更新 PosInvoice 時發生錯誤: {ex.Message}", ex);
                return (false, $"更新 PosInvoice 時發生錯誤: {ex.Message}");
            }
        }
           
    }
}
