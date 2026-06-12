using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.Core;
using CsvHelper;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System.Windows;
using CsvHelper.Configuration;

namespace PrintInvoice.Batch
{
    /// <summary>
    /// 匯入結果資料模型
    /// </summary>
    public class ImportResultItem
    {
        public int RowNumber { get; set; }//序號
        public string FileName { get; set; }//批號(匯入檔案名稱)
        public string Status { get; set; }//檢核結果
        public string ErrorMessage { get; set; }//失敗原因
        public DateTime? Mas_Date { get; set; }//單據日期
        public string PickingOrderNumber { get; set; }
        public string StoreNumber { get; set; }
        public string StoreName { get; set; }
        public string ShopeeOrderNumber { get; set; }
        public string ShippingNumber { get; set; }
        public string Transpot { get; set; }//送貨方式
        public string Tax_Ref { get; set; }//客戶統一編號
        public string Remarks { get; set; }
        public string ProductBarcode { get; set; }
        public string ProductName { get; set; }
        public decimal? Price { get; set; }
        public int? Quantity { get; set; }
        public int? TaxRate { get; set; }
        public int? Item_Pk_No { get; set; }//識別序號
        public string Item_Remark { get; set; }//商品備註
        public string Cross_Border { get; set; }//是否跨境訂單
    }

    /// <summary>
    /// 統一的匯入資料模型 - 包含主檔和明細的所有欄位
    /// </summary>
    public class UnifiedImportModel
    {
        // 主檔欄位
        public string FileName { get; set; }           // 批號(匯入檔案名稱)
        public DateTime Mas_Date { get; set; }           // 單據日期
        public string Mas_No { get; set; }           // 揀貨單號
        public string Acc_Code { get; set; }         // 商店編號
        public string Acc_Name { get; set; }         // 商店名稱
        public string Cs_Ref { get; set; }           // 蝦皮訂單編號
        public string Our_Ref { get; set; }          // 寄件編號
        public string Transpot { get; set; }          // 送貨方式
        public string Tax_Ref { get; set; }          // 客戶統一編號
        public string Remark { get; set; }           // 備註
        
        // 明細欄位
        public string Stk_C { get; set; }            // 商品條碼
        public string Stk_Name { get; set; }         // 商品名稱
        public string Net_Price { get; set; }        // 售價
        public string Stk_Qty { get; set; }          // 數量
        public string Tax_Type { get; set; }         // 稅率別
        public string Item_Pk_No { get; set; }         // 識別序號
        public string Item_Remark { get; set; }         // 商品備註     
        public string PrintMark { get; set; }         // 是否列印紙本     
        public string IsDonated { get; set; }         // 是否為捐贈
        public string NpoBan { get; set; }         // 捐贈碼
        public string CarrierId { get; set; }         // 載具Id
        public string Cross_Border { get; set; }         // 是否跨境訂單 

        // 檢核結果
        public bool IsValid { get; set; } = true;
        public List<string> ValidationErrors { get; set; } = new List<string>();
    }

    public class ImportOrderData
    {
        static ImportOrderData()
        {
            // Register the encoding provider to support Big5
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            
            // Enable legacy timestamp behavior for Npgsql to handle local DateTime values
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        }

        //private readonly ShippingAuditContext _context;
        //private readonly string _SplitFtpFilePath;
        //private readonly string _bkDirectory;

        public ImportOrderData()
        {
        }

        public static async Task TestImportOrderData()
        {
            // 測試方法 - 可以根據需要實現具體邏輯
            System.Diagnostics.Debug.WriteLine("TestImportOrderData 方法被調用");
            await Task.CompletedTask;
        }

        public async Task<(int successCount, int validationOkCount, int validationNgCount, List<ImportResultItem> results)> ImportOrderDataFromFile(string filePath)
        {
            // Enable legacy timestamp behavior for Npgsql to handle local DateTime values
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            
            int successCount = 0;
            int validationOkCount = 0;
            int validationNgCount = 0;
            List<ImportResultItem> results = new List<ImportResultItem>();
            
            try
            {
                // 檢查檔案是否存在
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException("找不到指定的檔案", filePath);
                }

                // 步驟1: 讀取所有資料到統一的資料集
                var unifiedData = await ReadAllDataToUnifiedModel(filePath);
                
                // 步驟2: 對統一資料集進行完整檢核
                var validatedData = await ValidateUnifiedData(unifiedData, filePath);
                
                // 步驟3: 統計檢核結果
                validationOkCount = validatedData.Count(x => x.IsValid);
                validationNgCount = validatedData.Count(x => !x.IsValid);
                
                // 步驟4: 轉換為前端顯示用的結果格式
                results = ConvertToImportResults(validatedData);
                
                // 步驟5: 只有當所有資料都檢核通過時才進行資料庫匯入
                if (validationNgCount == 0)
                {
                    // 只取出檔名 (不含路徑)
                    var fileName = Path.GetFileName(filePath);
                    successCount = await ImportValidatedDataToDatabase(validatedData, fileName);
                }
                else
                {
                    // 如果有檢核失敗的資料，不進行資料庫匯入
                    successCount = 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"匯入訂單資料時發生錯誤: {ex.Message}", ex);
            }
            
            return (successCount, validationOkCount, validationNgCount, results);
        }

        /// <summary>
        /// 步驟1: 讀取所有資料到統一的資料模型
        /// </summary>
        private async Task<List<UnifiedImportModel>> ReadAllDataToUnifiedModel(string filePath)
        {
            var unifiedData = new List<UnifiedImportModel>();
            
            // 使用 Big5 編碼讀取 CSV 檔案
            using (var reader = new StreamReader(filePath, Encoding.GetEncoding("big5")))
            {
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HeaderValidated = null,
                    MissingFieldFound = null,
                    HasHeaderRecord = true
                };
                
                using var csv = new CsvReader(reader, config);
                csv.Context.RegisterClassMap<UnifiedImportModelMap>();
                var records = csv.GetRecords<UnifiedImportModel>().ToList();
                unifiedData = records;
                //// 去重處理 - 根據揀貨單號和商品條碼組合去重
                //unifiedData = records
                //    .GroupBy(x => new { x.Mas_No, x.Stk_C })
                //    .Select(g => g.First())
                //    .ToList();
            }
            
            return unifiedData;
        }

        /// <summary>
        /// 步驟2: 對統一資料集進行完整檢核
        /// </summary>
        private async Task<List<UnifiedImportModel>> ValidateUnifiedData(List<UnifiedImportModel> data, string filePath)
        {
            // 批量查詢：先收集所有揀貨單號，一次性查詢資料庫
            var masNoList = data.Where(x => !string.IsNullOrWhiteSpace(x.Mas_No))
                               .Select(x => x.Mas_No)
                               .Distinct()
                               .ToList();
            
            HashSet<string> existingMasNos = new HashSet<string>();
            if (masNoList.Any())
            {
                using (var context = new ShippingAuditContext())
                {
                    existingMasNos = context.OrderM
                        .AsNoTracking()
                        .Where(o => masNoList.Contains(o.Mas_No))
                        .Select(o => o.Mas_No)
                        .ToHashSet();
                }
            }

            var fileName = Path.GetFileName(filePath);            
            foreach (var item in data)
            {
                item.FileName = fileName;

                var errors = new List<string>();
                
                // 1. 檢核所有必要欄位是否有值
                if (string.IsNullOrWhiteSpace(item.Mas_No))
                    errors.Add("揀貨單號不能為空");
                else
                {
                    if (string.IsNullOrWhiteSpace(item.Mas_Date.ToString()))
                        errors.Add("單據日期不能為空");

                    // 檢核揀貨單號是否重複（使用記憶體中的HashSet查詢）
                    if (existingMasNos.Contains(item.Mas_No))
                    {
                        errors.Add("揀貨單號重複");
                        // 如果有重複，跳過此筆資料的其他欄位檢核，直接進行下一筆
                        item.IsValid = false;
                        item.ValidationErrors = errors;
                        continue; // 跳過此筆資料的其他檢核
                    }
                }                

                if (string.IsNullOrWhiteSpace(item.Acc_Code))
                    errors.Add("商店編號不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Acc_Name))
                    errors.Add("商店名稱不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Cs_Ref))
                    errors.Add("蝦皮訂單編號不能為空");
                    
                //if (string.IsNullOrWhiteSpace(item.Our_Ref))
                //    errors.Add("寄件編號不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Transpot))
                    errors.Add("送貨方式不能為空");

                if (string.IsNullOrWhiteSpace(item.PrintMark))
                    errors.Add("是否列印紙本不能為空");

                if ("Y,N".IndexOf(item.PrintMark.ToUpper()) < 0)
                    errors.Add("是否列印紙本必須等於Y/N");

                //載具
                if (item.PrintMark.ToUpper() == "N")
                {
                    if (item.IsDonated?.ToUpper() == "Y")
                    {
                        //捐贈碼
                        if (string.IsNullOrWhiteSpace(item.NpoBan))
                        {
                            errors.Add("捐贈碼不能為空");
                        }
                        else
                        {
                            string npoBan = item.NpoBan.Trim();
                            // 檢核長度：3~7
                            if (npoBan.Length < 3 || npoBan.Length > 7)
                            {
                                errors.Add("捐贈碼長度必須為3~7碼");
                            }
                            // 檢核是否為純數字
                            else if (!npoBan.All(char.IsDigit))
                            {
                                errors.Add("捐贈碼必須是純數字");
                            }
                        }
                    }
                    else 
                    {
                        //手機條碼
                        if (!string.IsNullOrWhiteSpace(item.CarrierId))
                        {
                            string carrierId = item.CarrierId.Trim();
                            if (carrierId.Length == 8)
                            {
                                // 檢核總長度為8碼 (手機條碼)
                                // 檢核第一碼必須是 /
                                if (carrierId[0] != '/')
                                {
                                    errors.Add("手機條碼第一碼必須是 /");
                                }

                                // 檢核其他7碼必須是允許的字元
                                string allowedChars = "0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZ+-.";
                                for (int i = 1; i < carrierId.Length; i++)
                                {
                                    if (allowedChars.IndexOf(carrierId[i]) < 0)
                                    {
                                        errors.Add($"手機條碼第{i + 1}碼必須是以下字元之一: 0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZ +-.");
                                        break; // 找到第一個錯誤就跳出
                                    }
                                }
                            }
                            else if (carrierId.Length == 16)
                            {
                                //自然人憑證
                                // 檢核前兩碼必須是英文字母大寫
                                if (!char.IsLetter(carrierId[0]) || !char.IsUpper(carrierId[0]))
                                {
                                    errors.Add("自然人憑證第1碼必須是大寫英文字母");
                                }
                                if (!char.IsLetter(carrierId[1]) || !char.IsUpper(carrierId[1]))
                                {
                                    errors.Add("自然人憑證第2碼必須是大寫英文字母");
                                }

                                // 檢核後14碼必須是純數字
                                for (int i = 2; i < carrierId.Length; i++)
                                {
                                    if (!char.IsDigit(carrierId[i]))
                                    {
                                        errors.Add($"自然人憑證第{i + 1}碼必須是數字");
                                        break; // 找到第一個錯誤就跳出
                                    }
                                }
                            }
                            else
                            {
                                errors.Add("手機條碼長度必須為8碼，自然人憑證長度必須為16碼");
                            }
                        }
                    }              
                }


                if (string.IsNullOrWhiteSpace(item.Stk_C))
                    errors.Add("商品條碼不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Stk_Name))
                    errors.Add("商品名稱不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Net_Price))
                    errors.Add("售價不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Stk_Qty))
                    errors.Add("數量不能為空");
                    
                if (string.IsNullOrWhiteSpace(item.Tax_Type))
                    errors.Add("稅率別不能為空");

                // 2. 檢核數值欄位格式
                if (!string.IsNullOrWhiteSpace(item.Net_Price))
                {
                    if (!decimal.TryParse(item.Net_Price, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
                    {
                        errors.Add("售價必須是數字");
                    }
                    else if (price < 0)
                    {
                        errors.Add("售價不能為負數");
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.Stk_Qty))
                {
                    if (!int.TryParse(item.Stk_Qty, NumberStyles.Any, CultureInfo.InvariantCulture, out int qty))
                    {
                        errors.Add("數量必須是整數");
                    }
                    else if (qty <= 0)
                    {
                        errors.Add("數量必須大於0");
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.Tax_Type))
                {
                    //OUTTAX1(應稅)、OUTTAX2(免稅)
                    if (item.Tax_Type != "OUTTAX1" && item.Tax_Type != "OUTTAX2")
                    {
                        errors.Add("商品稅別必須是 OUTTAX1 或 OUTTAX2");
                    }
                }

                // 3. 檢核商品條碼格式
                //if (!string.IsNullOrWhiteSpace(item.Stk_C))
                //{
                //    // 檢查是否包含科學符號
                //    if (item.Stk_C.Contains('e') || item.Stk_C.Contains('E') || 
                //        item.Stk_C.Contains('+') || item.Stk_C.Contains('-'))
                //    {
                //        if (double.TryParse(item.Stk_C, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
                //        {
                //            string normalizedBarcode = result.ToString("F0", CultureInfo.InvariantCulture);
                //            if (normalizedBarcode != item.Stk_C)
                //            {
                //                errors.Add("商品條碼不能是科學符號格式");
                //            }
                //        }
                //        else
                //        {
                //            errors.Add("商品條碼不能是科學符號格式");
                //        }
                //    }
                //}

                // 設定檢核結果
                item.IsValid = errors.Count == 0;
                item.ValidationErrors = errors;
            }
            
            return data;
        }

        /// <summary>
        /// 步驟3: 轉換為前端顯示用的結果格式
        /// </summary>
        private List<ImportResultItem> ConvertToImportResults(List<UnifiedImportModel> validatedData)
        {
            var results = new List<ImportResultItem>();
            int rowNumber = 1;
            
            foreach (var item in validatedData)
            {
                var resultItem = new ImportResultItem
                {
                    RowNumber = rowNumber++,
                    Status = item.IsValid ? "成功" : "失敗",
                    ErrorMessage = string.Join("; ", item.ValidationErrors),
                    FileName = item.FileName,
                    Mas_Date = item.Mas_Date,
                    PickingOrderNumber = item.Mas_No,
                    StoreNumber = item.Acc_Code,
                    StoreName = item.Acc_Name,
                    ShopeeOrderNumber = item.Cs_Ref,
                    ShippingNumber = item.Our_Ref,
                    Transpot = item.Transpot,
                    Tax_Ref = item.Tax_Ref,
                    Remarks = item.Remark,
                    ProductBarcode = item.Stk_C,
                    ProductName = item.Stk_Name,
                    Price = decimal.TryParse(item.Net_Price, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) ? price : null,
                    Quantity = int.TryParse(item.Stk_Qty, NumberStyles.Any, CultureInfo.InvariantCulture, out int qty) ? qty : null,
                    TaxRate = int.TryParse(item.Tax_Type, NumberStyles.Any, CultureInfo.InvariantCulture, out int tax) ? tax : null,
                    Item_Pk_No = int.TryParse(item.Item_Pk_No, NumberStyles.Any, CultureInfo.InvariantCulture, out int pk_No) ? pk_No : null,
                    Item_Remark = item.Item_Remark,
                    Cross_Border = item.Cross_Border
                };
                
                results.Add(resultItem);
            }
            
            return results;
        }

        /// <summary>
        /// 步驟4: 將檢核通過的資料匯入資料庫
        /// </summary>
        private async Task<int> ImportValidatedDataToDatabase(List<UnifiedImportModel> validatedData, string fileName)
        {
            var validData = validatedData.Where(x => x.IsValid).ToList();
            if (!validData.Any())
                return 0;

            ShippingAuditContext _context = new ShippingAuditContext();
            
            // 清除 Entity Framework 快取
            _context.ChangeTracker.Clear();
            
            // 開始交易
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 按揀貨單號分組，先處理主檔
                var orderMGroups = validData
                    .GroupBy(x => new { x.Mas_Date, x.Mas_No, x.Acc_Code, x.Acc_Name, x.Cs_Ref, x.Our_Ref, x.Transpot, x.Tax_Ref, x.Remark })
                    .Select(g => g.First())
                    .ToList();

                // 匯入訂單主檔
                foreach (var orderM in orderMGroups)
                {
                    var transpotChannel = orderM.Transpot?.Trim();
                    if (transpotChannel.Contains("7-ELEVEN", StringComparison.CurrentCulture) 
                        || transpotChannel.Contains("7ELEVEN", StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.Seven_Eleven.ToString();
                    }
                    else if (transpotChannel.Contains(Enums.TranspotChannel.全家.ToString(), StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.全家.ToString();
                    }
                    else if (transpotChannel.Contains(Enums.TranspotChannel.萊爾富.ToString(), StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.萊爾富.ToString();
                    }
                    else if (transpotChannel.Contains(Enums.TranspotChannel.蝦皮店到店.ToString(), StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.蝦皮店到店.ToString();
                    }
                    else if (transpotChannel.Contains(Enums.TranspotChannel.店到家宅配.ToString(), StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.店到家宅配.ToString();
                    }
                    else if (transpotChannel.Contains(Enums.TranspotChannel.賣家宅配.ToString(), StringComparison.CurrentCulture))
                    {
                        transpotChannel = Enums.TranspotChannel.賣家宅配.ToString();
                    }

                    var newOrderM = new OrderM
                    {
                        Mas_Date = orderM.Mas_Date,
                        FileName = fileName,
                        Mas_No = orderM.Mas_No,
                        Acc_Code = orderM.Acc_Code.Trim(),
                        Acc_Name = orderM.Acc_Name?.Trim(),
                        Cs_Ref = orderM.Cs_Ref?.Trim(),
                        Our_Ref = orderM.Our_Ref?.Trim(),
                        Transpot = orderM.Transpot?.Trim(),
                        TranspotChannel = transpotChannel,
                        Tax_Ref = orderM.Tax_Ref?.Trim(),
                        Remark = orderM.Remark?.Trim(),
                        ErpFeedBack_Status = "N",
                        CreatedBy = Setting.Account,
                        CreatedTime = DateTime.Now,
                        UpdatedBy = Setting.Account,
                        UpdatedTime = DateTime.Now,
                        PrintMark = orderM.PrintMark?.Trim(),
                        IsDonated = orderM.IsDonated?.Trim(),
                        NpoBan = orderM.NpoBan?.Trim(),
                        CarrierId = orderM.CarrierId?.Trim(),
                        Cross_Border = (orderM.Cross_Border == null || orderM.Cross_Border.ToLower() == "null") ? "" : orderM.Cross_Border.Trim()
                    };

                    _context.OrderM.Add(newOrderM);
                }

                await _context.SaveChangesAsync();

                // 匯入訂單明細
                foreach (var item in validData)
                {
                    var orderM = await _context.OrderM.FirstOrDefaultAsync(o => o.Mas_No == item.Mas_No);
                    if (orderM != null)
                    {
                        decimal? netPrice = null;
                        if (decimal.TryParse(item.Net_Price, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
                        {
                            netPrice = price;
                        }

                        int stkQty = 0;
                        if (int.TryParse(item.Stk_Qty, NumberStyles.Any, CultureInfo.InvariantCulture, out int qty))
                        {
                            stkQty = qty;
                        }

                        int taxType = 1;
                        if (item.Tax_Type == "OUTTAX1")
                        {
                            taxType = 1;
                        }
                        else if (item.Tax_Type == "OUTTAX2")
                        {
                            taxType = 3;
                        }

                        int item_Pk_No = 0;
                        if (int.TryParse(item.Item_Pk_No, NumberStyles.Any, CultureInfo.InvariantCulture, out int pk_no))
                        {
                            item_Pk_No = pk_no;
                        }

                        // 處理商品條碼
                        string stkC = item.Stk_C?.Trim() ?? string.Empty;
                        if (!string.IsNullOrWhiteSpace(stkC))
                        {
                            if (double.TryParse(stkC, NumberStyles.Float, CultureInfo.InvariantCulture, out double barcodeValue))
                            {
                                stkC = barcodeValue.ToString("F0", CultureInfo.InvariantCulture);
                            }
                        }

                        var newOrderDetail = new OrderDetail
                        {
                            OrderMId = orderM.Id,
                            Stk_C = stkC,
                            Stk_Name = item.Stk_Name?.Trim().Replace("|", "_").Replace("｜", "_"), //替換半形和全形豎線
                            Net_Price = netPrice,
                            Stk_Qty = stkQty,
                            Tax_Type = taxType,
                            Item_Pk_No = item_Pk_No,
                            Item_Remark = item.Item_Remark?.Trim().Replace("|", "_").Replace("｜", "_"), //替換半形和全形豎線
                            CreatedBy = Setting.Account,
                            CreatedTime = DateTime.Now,
                            UpdatedBy = Setting.Account,
                            UpdatedTime = DateTime.Now,
                        };

                        _context.OrderDetail.Add(newOrderDetail);
                    }
                }

                await _context.SaveChangesAsync();

                // 提交交易
                await transaction.CommitAsync();

                return validData.Count;
            }
            catch (Exception ex)
            {
                // 發生錯誤時回滾交易
                await transaction.RollbackAsync();
                throw;
            }
            finally
            {
                await _context.DisposeAsync();
            }
        }

        /// <summary>
        /// 檢核訂單主檔資料
        /// </summary>
        /// <param name="orderM">訂單主檔資料</param>
        /// <returns>(是否檢核通過, 錯誤訊息)</returns>
        private (bool isValid, string errorMessage) ValidateOrderM(OrderMImportModel orderM)
        {
            var errors = new List<string>();

            // 調試輸出：顯示輸入資料
            System.Diagnostics.Debug.WriteLine($"=== 開始檢核主檔揀貨單號: {orderM.Mas_No} ===");
            System.Diagnostics.Debug.WriteLine($"商店編號: '{orderM.Acc_Code}'");
            System.Diagnostics.Debug.WriteLine($"商店名稱: '{orderM.Acc_Name}'");
            System.Diagnostics.Debug.WriteLine($"蝦皮訂單編號: '{orderM.Cs_Ref}'");
            System.Diagnostics.Debug.WriteLine($"寄件編號: '{orderM.Our_Ref}'");
            System.Diagnostics.Debug.WriteLine($"備註: '{orderM.Remark}'");

            // 檢查所有必要欄位是否有值
            if (string.IsNullOrWhiteSpace(orderM.Mas_No))
            {
                errors.Add("揀貨單號不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 揀貨單號不能為空");
            }
            
            if (string.IsNullOrWhiteSpace(orderM.Acc_Code))
            {
                errors.Add("商店編號不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 商店編號不能為空");
            }
            
            if (string.IsNullOrWhiteSpace(orderM.Acc_Name))
            {
                errors.Add("商店名稱不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 商店名稱不能為空");
            }
            
            if (string.IsNullOrWhiteSpace(orderM.Cs_Ref))
            {
                errors.Add("蝦皮訂單編號不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 蝦皮訂單編號不能為空");
            }
            
            if (string.IsNullOrWhiteSpace(orderM.Our_Ref))
            {
                errors.Add("寄件編號不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 寄件編號不能為空");
            }
            
            if (string.IsNullOrWhiteSpace(orderM.Remark))
            {
                errors.Add("備註不能為空");
                System.Diagnostics.Debug.WriteLine("添加錯誤: 備註不能為空");
            }

            // 調試輸出：顯示收集到的錯誤數量
            string finalErrorMessage = string.Join("; ", errors);
            System.Diagnostics.Debug.WriteLine($"主檔揀貨單號: {orderM.Mas_No}, 錯誤數量: {errors.Count}, 錯誤訊息: {finalErrorMessage}");
            System.Diagnostics.Debug.WriteLine($"=== 結束檢核主檔揀貨單號: {orderM.Mas_No} ===");

            return (errors.Count == 0, finalErrorMessage);
        }

        /// <summary>
        /// 檢核訂單明細資料
        /// </summary>
        /// <param name="orderDetail">訂單明細資料</param>
        /// <returns>(是否檢核通過, 錯誤訊息)</returns>
        //private (bool isValid, string errorMessage) ValidateOrderDetail(OrderDetailImportModel orderDetail)
        //{
        //    var errors = new List<string>();

        //    // 調試輸出：顯示輸入資料
        //    System.Diagnostics.Debug.WriteLine($"=== 開始檢核揀貨單號: {orderDetail.Mas_No} ===");
        //    System.Diagnostics.Debug.WriteLine($"商品條碼: '{orderDetail.Stk_C}'");
        //    System.Diagnostics.Debug.WriteLine($"商品名稱: '{orderDetail.Stk_Name}'");
        //    System.Diagnostics.Debug.WriteLine($"售價: '{orderDetail.Net_Price}'");
        //    System.Diagnostics.Debug.WriteLine($"數量: '{orderDetail.Stk_Qty}'");
        //    System.Diagnostics.Debug.WriteLine($"稅率: '{orderDetail.Tax_Type}'");

        //    // 1. 檢查必要欄位是否有值
        //    if (string.IsNullOrWhiteSpace(orderDetail.Mas_No))
        //    {
        //        errors.Add("揀貨單號不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 揀貨單號不能為空");
        //    }
            
        //    if (string.IsNullOrWhiteSpace(orderDetail.Stk_C))
        //    {
        //        errors.Add("商品條碼不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 商品條碼不能為空");
        //    }
            
        //    if (string.IsNullOrWhiteSpace(orderDetail.Stk_Name))
        //    {
        //        errors.Add("商品名稱不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 商品名稱不能為空");
        //    }
            
        //    if (string.IsNullOrWhiteSpace(orderDetail.Net_Price))
        //    {
        //        errors.Add("售價不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 售價不能為空");
        //    }
            
        //    if (string.IsNullOrWhiteSpace(orderDetail.Stk_Qty))
        //    {
        //        errors.Add("數量不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 數量不能為空");
        //    }
            
        //    if (string.IsNullOrWhiteSpace(orderDetail.Tax_Type))
        //    {
        //        errors.Add("稅率不能為空");
        //        System.Diagnostics.Debug.WriteLine("添加錯誤: 稅率不能為空");
        //    }

        //    // 2. 檢查售價是否為數字（只有在售價不為空時才檢查）
        //    if (!string.IsNullOrWhiteSpace(orderDetail.Net_Price))
        //    {
        //        if (!decimal.TryParse(orderDetail.Net_Price, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
        //        {
        //            errors.Add("售價必須是數字");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 售價必須是數字");
        //        }
        //        else if (price < 0)
        //        {
        //            errors.Add("售價不能為負數");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 售價不能為負數");
        //        }
        //    }

        //    // 3. 檢查數量是否為數字（只有在數量不為空時才檢查）
        //    if (!string.IsNullOrWhiteSpace(orderDetail.Stk_Qty))
        //    {
        //        if (!int.TryParse(orderDetail.Stk_Qty, NumberStyles.Any, CultureInfo.InvariantCulture, out int qty))
        //        {
        //            errors.Add("數量必須是整數");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 數量必須是整數");
        //        }
        //        else if (qty <= 0)
        //        {
        //            errors.Add("數量必須大於0");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 數量必須大於0");
        //        }
        //    }

        //    // 4. 檢查稅率是否為0或5（只有在稅率不為空時才檢查）
        //    if (!string.IsNullOrWhiteSpace(orderDetail.Tax_Type))
        //    {
        //        if (!int.TryParse(orderDetail.Tax_Type, NumberStyles.Any, CultureInfo.InvariantCulture, out int taxType))
        //        {
        //            errors.Add("稅率必須是數字");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 稅率必須是數字");
        //        }
        //        else if (taxType != 3 && taxType != 1)
        //        {
        //            errors.Add("稅率必須是3(免稅)或1(應稅)");
        //            System.Diagnostics.Debug.WriteLine("添加錯誤: 稅率必須是0(免稅)或5(應稅)");
        //        }
        //    }

        //    // 5. 檢查商品條碼是否為科學符號（只有在商品條碼不為空時才檢查）
        //    if (!string.IsNullOrWhiteSpace(orderDetail.Stk_C))
        //    {
        //        // 檢查是否包含科學符號 (e, E, +, -)
        //        if (orderDetail.Stk_C.Contains('e') || orderDetail.Stk_C.Contains('E') || 
        //            orderDetail.Stk_C.Contains('+') || orderDetail.Stk_C.Contains('-'))
        //        {
        //            // 進一步檢查是否為科學記號格式
        //            if (double.TryParse(orderDetail.Stk_C, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
        //            {
        //                // 如果是科學記號，轉換為一般格式
        //                string normalizedBarcode = result.ToString("F0", CultureInfo.InvariantCulture);
        //                if (normalizedBarcode != orderDetail.Stk_C)
        //                {
        //                    errors.Add("商品條碼不能是科學符號格式");
        //                    System.Diagnostics.Debug.WriteLine("添加錯誤: 商品條碼不能是科學符號格式");
        //                }
        //            }
        //            else
        //            {
        //                // 如果無法解析為數字，也視為科學符號錯誤
        //                errors.Add("商品條碼不能是科學符號格式");
        //                System.Diagnostics.Debug.WriteLine("添加錯誤: 商品條碼不能是科學符號格式");
        //            }
        //        }
        //    }

        //    // 調試輸出：顯示收集到的錯誤數量
        //    string finalErrorMessage = string.Join("; ", errors);
        //    System.Diagnostics.Debug.WriteLine($"揀貨單號: {orderDetail.Mas_No}, 錯誤數量: {errors.Count}, 錯誤訊息: {finalErrorMessage}");
        //    System.Diagnostics.Debug.WriteLine($"=== 結束檢核揀貨單號: {orderDetail.Mas_No} ===");

        //    return (errors.Count == 0, finalErrorMessage);
        //}
     }

    // CSV匯入模型類別
    public class OrderMImportModel
    {
        public string Mas_No { get; set; }
        public string Acc_Code { get; set; }
        public string Acc_Name { get; set; }
        public string Cs_Ref { get; set; }
        public string Our_Ref { get; set; }
        public string Remark { get; set; }
    }

    public class OrderDetailImportModel
    {
        public string Mas_No { get; set; }
        public string Stk_C { get; set; }
        public string Stk_Name { get; set; }
        public string Net_Price { get; set; }
        public string Stk_Qty { get; set; }  // Changed to string to handle the conversion
        public string Tax_Type { get; set; }  // Changed to string to handle the conversion
    }

    public sealed class OrderMImportModelMap : ClassMap<OrderMImportModel>
    {
        public OrderMImportModelMap()
        {
            Map(m => m.Mas_No).Name("揀貨單號");
            Map(m => m.Acc_Code).Name("商店編號");
            Map(m => m.Acc_Name).Name("商店名稱");
            Map(m => m.Cs_Ref).Name("蝦皮訂單編號");
            Map(m => m.Our_Ref).Name("寄件編號");
            Map(m => m.Remark).Name("備註");
        }
    }

    public sealed class OrderDetailImportModelMap : ClassMap<OrderDetailImportModel>
    {
        //public OrderDetailImportModelMap()
        //{
        //    Map(m => m.Mas_No).Name("揀貨單號");
        //    Map(m => m.Stk_C).Name("商品條碼");
        //    Map(m => m.Stk_Name).Name("商品名稱");
        //    Map(m => m.Net_Price).Name("售價").TypeConverterOption.NumberStyles(NumberStyles.Any);
        //    Map(m => m.Stk_Qty).Name("數量").TypeConverterOption.NumberStyles(NumberStyles.Any);
        //    Map(m => m.Tax_Type).Name("稅率(3免稅;1應稅)").TypeConverterOption.NumberStyles(NumberStyles.Any);
        //}
    }

    /// <summary>
    /// 統一資料模型的 CSV 映射
    /// </summary>
    public sealed class UnifiedImportModelMap : ClassMap<UnifiedImportModel>
    {
        public UnifiedImportModelMap()
        {
            Map(m => m.Mas_Date).Name("MAS_DATE");//單據日期
            Map(m => m.Mas_No).Name("MAS_NO");//揀貨單號
            Map(m => m.Acc_Code).Name("ACC_CODE");//商店編號
            Map(m => m.Acc_Name).Name("ACC_NAME");//商店名稱
            Map(m => m.Cs_Ref).Name("CS_REF");//蝦皮訂單編號
            Map(m => m.Our_Ref).Name("OUR_REF");//寄件編號
            Map(m => m.Transpot).Name("TRANSPOT");//送貨方式
            Map(m => m.Tax_Ref).Name("TAX_REF");//客戶統一編號
            Map(m => m.Remark).Name("MAS_REMARK");//備註
            Map(m => m.Stk_C).Name("STK_C");//商品條碼
            Map(m => m.Stk_Name).Name("STK_NAME");//商品名稱
            Map(m => m.Net_Price).Name("NET_PRICE").TypeConverterOption.NumberStyles(NumberStyles.Any);//售價
            Map(m => m.Stk_Qty).Name("STK_QTY").TypeConverterOption.NumberStyles(NumberStyles.Any);//數量
            Map(m => m.Tax_Type).Name("TAX_CODE").TypeConverterOption.NumberStyles(NumberStyles.Any);//稅率(3免稅;1應稅) -> OUTTAX1 (應稅) / OUTTAX2 (免稅)
            Map(m => m.Item_Pk_No).Name("ITEM_PK_NO");//識別序號
            Map(m => m.Item_Remark).Name("ITEM_REMARK");//商品備註
            Map(m => m.PrintMark).Name("PRINTMARK");//是否列印紙本
            Map(m => m.IsDonated).Name("ISDONATED");//是否捐贈
            Map(m => m.NpoBan).Name("NPOBAN");//捐贈碼
            Map(m => m.CarrierId).Name("CARRIER_ID");//載具ID
            Map(m => m.Cross_Border).Name("Cross_Border");//是否跨境訂單
        }
    }
}
