using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.Core;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using static PrintInvoice.Core.Enums;
using Microsoft.VisualBasic;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// 檔案匯出服務
    /// 
    /// 功能說明：
    /// 本服務提供依序處理多個發票號碼並產生對應txt檔案的功能。
    /// 支援四種檔案類型：發票開立、發票作廢、折讓開立、折讓作廢。
    /// 
    /// 主要方法：
    /// 1. GenerateMultipleTxtFilesAsync() - 依序產生多個發票的txt檔案
    /// 2. ProcessInvoiceCreationFilesAsync() - 處理發票開立後的檔案產生
    /// 
    /// 使用範例：
    /// 
    /// 範例1：基本使用
    /// // 假設您有 invoiceResult.InvoiceNos 包含多個發票號碼
    /// var fileExportService = new FileExportService();
    /// 
    /// // 依序產生發票開立的txt檔案
    /// List<string> generatedFiles = await fileExportService.GenerateMultipleTxtFilesAsync(
    ///     UploadFileType.Pos_Invoice, 
    ///     Setting.SellerBan, 
    ///     invoiceResult.InvoiceNos
    /// );
    /// 
    /// // 檢查產生的檔案數量
    /// Console.WriteLine($"成功產生 {generatedFiles.Count} 個檔案");
    /// foreach (string filePath in generatedFiles)
    /// {
    ///     Console.WriteLine($"檔案路徑: {filePath}");
    /// }
    /// 
    /// 範例2：整合到發票開立流程
    /// // 在發票開立成功後，自動產生txt檔案
    /// var invoiceResult = await _posInvoiceService.CreateInvoicesAsync(...);
    /// 
    /// if (invoiceResult.Success && invoiceResult.InvoiceNos.Count > 0)
    /// {
    ///     try
    ///     {
    ///         var fileExportService = new FileExportService();
    ///         List<string> generatedFiles = await fileExportService.ProcessInvoiceCreationFilesAsync(invoiceResult);
    ///         
    ///         // 記錄產生的檔案
    ///         foreach (string filePath in generatedFiles)
    ///         {
    ///             System.Diagnostics.Debug.WriteLine($"已產生發票檔案: {filePath}");
    ///         }
    ///     }
    ///     catch (Exception ex)
    ///     {
    ///         // 檔案產生失敗不影響主要業務流程
    ///         System.Diagnostics.Debug.WriteLine($"產生發票檔案失敗: {ex.Message}");
    ///     }
    /// }
    /// 
    /// 範例3：處理不同類型的檔案
    /// // 發票作廢
    /// List<string> voidFiles = await fileExportService.GenerateMultipleTxtFilesAsync(
    ///     UploadFileType.Pos_InvoiceDelete, 
    ///     Setting.SellerBan, 
    ///     invoiceNos
    /// );
    /// 
    /// // 折讓開立
    /// List<string> allowanceFiles = await fileExportService.GenerateMultipleTxtFilesAsync(
    ///     UploadFileType.Pos_Allowance, 
    ///     Setting.SellerBan, 
    ///     invoiceNos, 
    ///     allowanceNo
    /// );
    /// 
    /// 檔案命名規則：
    /// - 發票開立/折讓開立: {posBan}-Pos-C0401-{yyyyMMdd-HHmmss-fff}-{invoiceNo}-{state}.txt
    /// - 發票作廢/折讓作廢: {posBan}-Pos-Delete-{yyyyMMdd-HHmmss-fff}-{invoiceNo}-{state}.txt
    /// 
    /// 檔案內容格式：
    /// - 主檔記錄 (M開頭): 包含發票基本資訊
    /// - 明細檔記錄 (D開頭): 包含商品明細資訊（僅開立時）
    /// - 使用管線分隔符號 (|) 分隔各欄位
    /// 
    /// 錯誤處理：
    /// - 個別發票檔案產生失敗不會影響其他發票的處理
    /// - 所有錯誤都會被記錄到 Debug 輸出中
    /// - 檔案產生失敗不會中斷主要業務流程
    /// </summary>
    public class FileExportService
    {
        private readonly ShippingAuditContext _context;

        public FileExportService()
        {
            _context = new ShippingAuditContext();
        }

        /// <summary>
        /// 產生發票開立、發票作廢、折讓開立、折讓作廢的txt檔案
        /// </summary>
        /// <param name="ftpType">檔案類型</param>
        /// <param name="invoiceNo">發票號碼</param>
        /// <returns>檔案路徑</returns>
        public async Task<string> GenerateTxtFileAsync(UploadFileType ftpType, string posBan, string invoiceNo, string allowanceNo)
        {
            try
            {
                var state = 0;
                switch (ftpType)
                {
                    case UploadFileType.Pos_Invoice:
                        state = 1;
                        break;
                    case UploadFileType.Pos_InvoiceDelete:
                        state = 2;
                        break;
                    case UploadFileType.Pos_Allowance:
                        state = 4;
                        break;
                    case UploadFileType.Pos_AllowanceDelete:
                        state = 5;
                        break;
                }
                // 取得發票主檔資料
                PosInvoice invoice;
                if (state == 5)
                {
                    // 折讓作廢時，使用 AllowanceNo 查詢
                    invoice = await _context.PosInvoice
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(x => x.AllowanceNo == allowanceNo && x.State == state);
                }
                else
                {
                    // 發票開立(1)、發票作廢(2)、折讓開立(4)時，使用 InvoiceNo 查詢
                    invoice = await _context.PosInvoice
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(x => x.InvoiceNo == invoiceNo && x.State == state);
                }

                if (invoice == null)
                {
                    string searchField = state == 5 ? "折讓號碼" : "發票號碼";
                    string searchValue = state == 5 ? allowanceNo : invoiceNo;
                    throw new Exception($"找不到{searchField}: {searchValue}");
                }

                if (!string.IsNullOrEmpty(invoice.Cross_Border) && (invoice.Cross_Border == "跨境" || invoice.Cross_Border == "零元"))
                {
                    // 跨境：真實憑證在蝦皮；零元：僅內部序號明細聯，皆不產生金財通上傳檔
                    return "";
                }

                // 取得發票明細資料
                var invoiceDetails = await _context.PosInvoiceDetail
                    .AsNoTracking()
                    .Where(x => x.InvoiceNo == invoiceNo && x.InvoiceOid == invoice.OID)
                    .OrderBy(x => x.SequenceNo)
                    .ToListAsync();

                // 建立檔案路徑
                string fileName = "";

                switch (ftpType)
                {
                    case UploadFileType.Pos_Invoice:
                    case UploadFileType.Pos_Allowance:
                        fileName = string.Format("{0}-Pos-C0401-{1}-{2}-{3}.tmp", posBan, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"), invoiceNo, state);
                        break;
                    case UploadFileType.Pos_InvoiceDelete:
                    case UploadFileType.Pos_AllowanceDelete:
                        fileName = string.Format("{0}-Pos-Delete-{1}-{2}-{3}.tmp", posBan, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"), invoiceNo, state);
                        break;
                }

                string filePath = Path.Combine(Setting.FtpFilePath, fileName);

                // 產生檔案內容
                StringBuilder strBuilder = new StringBuilder();
                DoComposeTxt_POS_ToFtp(ftpType, invoice, invoiceDetails, strBuilder, false);

                // 寫入檔案 (.tmp)
                await File.WriteAllTextAsync(filePath, strBuilder.ToString(), Encoding.UTF8);

                // 確保檔案完整寫入後，改寫副檔名為 .txt
                string txtFilePath = filePath.Replace(".tmp", ".txt");
                File.Move(filePath, txtFilePath);

                return txtFilePath;
            }
            catch (Exception ex)
            {
                throw new Exception($"產生txt檔案失敗: {ex.Message}", ex);
            }
        }
    
        /// <summary>
        /// 串組列印字串
        /// </summary>
        /// <param name="fpType">檔案類型</param>
        /// <param name="invoice">發票主檔</param>
        /// <param name="invoiceDetails">發票明細</param>
        /// <param name="strBuilder">字串建構器</param>
        /// <param name="blnAppendLine">是否附加換行</param>
        private static void DoComposeTxt_POS_ToFtp(UploadFileType fpType, PosInvoice invoice, List<PosInvoiceDetail> invoiceDetails, StringBuilder strBuilder, bool blnAppendLine)
        {
            try
            {
                #region 串組列印字串

                string strSeparate = "|";

                #region 主檔字串
                if (blnAppendLine)
                {
                    strBuilder.AppendLine();
                }

                strBuilder.Append("M" + strSeparate);
                strBuilder.Append(invoice.State + strSeparate);
                strBuilder.Append(invoice.SellerBAN + strSeparate);
                strBuilder.Append(invoice.StoreCode + strSeparate);
                strBuilder.Append(invoice.StoreName + strSeparate);
                strBuilder.Append(invoice.RegisterCode + strSeparate);
                if (fpType == UploadFileType.Pos_Allowance || fpType == UploadFileType.Pos_AllowanceDelete)
                {
                    //折讓開立、折讓作廢
                    strBuilder.Append(invoice.AllowanceNo + strSeparate);
                }
                else
                {
                    //發票開立、發票作廢
                    strBuilder.Append(invoice.OrderNo + strSeparate);
                }
                strBuilder.Append(invoice.InvoiceNo + strSeparate);

                if (fpType == UploadFileType.Pos_AllowanceDelete)
                {
                    //折讓作廢
                    if (invoice.AllowanceDate.HasValue)
                    {
                        strBuilder.Append(invoice.AllowanceDate.Value.ToString("yyyy/MM/dd HH:mm:ss") + strSeparate);
                    }
                    else
                    {
                        strBuilder.Append(strSeparate);
                    }
                }
                else
                {
                    //發票開立、發票作廢、折讓開立
                    strBuilder.Append(invoice.InvoiceDate.ToString("yyyy/MM/dd HH:mm:ss") + strSeparate);
                }
                //發票作廢、折讓作廢
                if (fpType == UploadFileType.Pos_InvoiceDelete || fpType == UploadFileType.Pos_AllowanceDelete)
                {
                    //作廢 ；發票開立/折讓
                    if (invoice.CancelDate.HasValue)
                    {
                        strBuilder.Append(invoice.CancelDate.Value.ToString("yyyy/MM/dd HH:mm:ss") + strSeparate);
                    }
                    else
                    {
                        strBuilder.Append(strSeparate);
                    }

                    strBuilder.Append(invoice.BuyerBAN);
                }
                else if (fpType == UploadFileType.Pos_Invoice || fpType == UploadFileType.Pos_Allowance)
                {
                    //發票開立/折讓開立

                    if (invoice.AllowanceDate.HasValue)
                    {
                        strBuilder.Append(invoice.AllowanceDate.Value.ToString("yyyy/MM/dd HH:mm:ss") + strSeparate);
                    }
                    else
                    {
                        strBuilder.Append(strSeparate);
                    }
                    strBuilder.Append(invoice.BuyerBAN + strSeparate);
                    strBuilder.Append(invoice.PrintMark + strSeparate);
                    strBuilder.Append(invoice.MemberId + strSeparate);
                    strBuilder.Append(invoice.CheckNo + strSeparate);
                    strBuilder.Append(invoice.GroupMark + strSeparate);
                    strBuilder.Append(invoice.SalesAmt + strSeparate);
                    strBuilder.Append(invoice.FreeTaxSalesAmt + strSeparate);
                    strBuilder.Append(invoice.ZeroTaxSalesAmt + strSeparate);
                    strBuilder.Append(invoice.TaxAmt + strSeparate);
                    strBuilder.Append(invoice.TotalAmt + strSeparate);
                    strBuilder.Append(invoice.TaxType + strSeparate);
                    strBuilder.Append(invoice.TaxRate + strSeparate);
                    strBuilder.Append(invoice.DiscountAmt + strSeparate);
                    strBuilder.Append(invoice.HealthyAmt + strSeparate);
                    strBuilder.Append(invoice.CarrierType + strSeparate);
                    strBuilder.Append(invoice.CarrierId1 + strSeparate);
                    strBuilder.Append(invoice.CarrierId2 + strSeparate);
                    strBuilder.Append(invoice.NPOBAN + strSeparate);
                    strBuilder.Append(invoice.RandomNumber + strSeparate);
                    //strBuilder.Append(invoice.MainRemark);
                    string strMainRemark = invoice.MainRemark;
                    //傳輸格式的備註只帶信卡卡末4碼
                    if (!string.IsNullOrEmpty(strMainRemark))
                    {
                        //傳輸格式的備註只帶信卡卡末4碼
                        if (strMainRemark.Split(';').Length > 0)
                        {
                            strMainRemark = strMainRemark.Split(';')[0];
                        }
                    }

                    strBuilder.Append(strMainRemark);
                }
                #endregion

                #region 明細檔字串
                if (fpType == UploadFileType.Pos_Invoice || fpType == UploadFileType.Pos_Allowance)
                {
                    //發票開立/折讓開立
                    foreach (PosInvoiceDetail invoiceDetail in invoiceDetails)
                    {
                        strBuilder.AppendLine();
                        strBuilder.Append("D" + strSeparate);
                        strBuilder.Append(invoiceDetail.SequenceNo + strSeparate);
                        strBuilder.Append(invoiceDetail.ItemName + strSeparate);
                        strBuilder.Append(invoiceDetail.Qty + strSeparate);
                        strBuilder.Append(invoiceDetail.Unit + strSeparate);
                        strBuilder.Append(invoiceDetail.UnitPrice + strSeparate);
                        strBuilder.Append(invoiceDetail.SalesAmt + strSeparate);
                        strBuilder.Append(invoiceDetail.TaxAmt + strSeparate);
                        strBuilder.Append(invoiceDetail.TotalAmt + strSeparate);
                        strBuilder.Append(invoiceDetail.DiscountAmt + strSeparate);
                        strBuilder.Append(invoiceDetail.HealthyAmt + strSeparate);
                        strBuilder.Append(invoiceDetail.RelateNumber + strSeparate);
                        strBuilder.Append(invoiceDetail.Remark);
                    }
                }
                #endregion

                #endregion
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
} 