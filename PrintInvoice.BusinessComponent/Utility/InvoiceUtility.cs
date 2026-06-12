using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.DataAccess;
using static PrintInvoice.Core.Enums;
using Microsoft.Extensions.Primitives;

namespace PrintInvoice.BusinessComponent.Utility
{
    public class InvoiceUtility
    {
        public static (bool Success, string ErrorMessage) ComposeInvoiceTxt(string invoiceNo, PrintInvoiceType invoiceType, string mas_No)
        {
            PosInvoiceService _posInvoiceService = new PosInvoiceService();

            // 取得公司資料               
            var companies = new CompanyService().GetCompanyBySellerBan();
            var company = companies?.FirstOrDefault();

            // 呼叫 ComposeInvoiceTxt_Default 產生發票列印檔
            var (invoice, invoiceDetails) = _posInvoiceService.GetInvoiceByInvoiceNo(invoiceNo);
            if (invoice != null && invoiceDetails != null && invoiceDetails.Count > 0)
            {
                // 建立檔案路徑
                string printFilePath = Path.Combine(Setting.InvoiceNoFilePath, $"{invoiceNo}_{DateTime.Now:yyyyMMddHHmmss}");

                // 呼叫 ComposeInvoiceTxt_Default 方法
                return  PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt_Default(
                    company,
                    invoice,
                    invoiceDetails,
                    printFilePath,
                    false,  // blnAppendLine
                    invoiceType,
                    mas_No
                );
            }

            return (false, "產生發票列印檔失敗");
        }

        /// <summary>
        /// 組合POS發票列印字串並存檔為txt檔案（預設格式）
        /// </summary>
        /// <param name="company">公司資訊</param>
        /// <param name="invoice">發票主檔</param>
        /// <param name="invoiceDetails">發票明細列表</param>
        /// <param name="filePath">要存檔的完整檔案路徑（不含副檔名）</param>
        /// <param name="blnAppendLine">是否在開頭加入換行</param>
        /// <param name="printType">列印種類</param>
        /// <param name="rePrint">補印標記</param>
        /// <returns>存檔結果，包含成功狀態和錯誤訊息</returns>
        private static (bool Success, string ErrorMessage) ComposeInvoiceTxt_Default(
            Company company,
            PosInvoice invoice, 
            List<PosInvoiceDetail> invoiceDetails, 
            string filePath,
            bool blnAppendLine,
            PrintInvoiceType printInvoiceType,
            string mas_No
            )
        {
            try
            {
                string printType = "1";
                string rePrint = "";
                if (printInvoiceType == PrintInvoiceType.Invoice || printInvoiceType == PrintInvoiceType.InvoiceReprint)
                {
                    if (invoice.TotalAmt == 0)
                    {
                        printType = "N"; // 零元：僅列印明細聯（出貨單），不印證明聯
                    }
                    else if (invoice.PrintMark.ToUpper() == "Y")
                    {
                        printType = "1";//電子發票證明聯
                    }
                    else
                    {
                        printType = "N"; //列印明細但不印證明聯
                    }

                    // 跨境、零元內部序號：僅列印明細聯，不印證明聯
                    if (!string.IsNullOrEmpty(invoice.Cross_Border) && (invoice.Cross_Border == "跨境" || invoice.Cross_Border == "零元"))
                    {
                        printType = "N";
                    }
                }
                if (printInvoiceType == PrintInvoiceType.Allowance)
                {
                    printType = "A";//折讓單
                }
                if (printInvoiceType == PrintInvoiceType.InvoiceReprint)
                {
                    rePrint = "Y";//表示在「電子發票證明聯」或折讓單後面加「補印」二個字
                }

                //不印紙本&捐贈碼
                if (invoice.PrintMark.ToUpper() == "N" && invoice.DonateMark == "Y" && invoice.InvoiceNo.Length == 10)
                {
                    invoice.InvoiceNo = invoice.InvoiceNo.Substring(0, invoice.InvoiceNo.Length - 4) + "****";
                }


                // 建立 StringBuilder 來組合字串
                StringBuilder strBuilder = new StringBuilder();
                
                #region 串組列印字串

                string strSeparate = StringConvertToWide("|");// '|' 轉全形

                #region 主檔字串
                if (blnAppendLine)
                {
                    strBuilder.AppendLine();
                }

                //當用愛心碼或共通性載具時,則不用列印電子發票證明聯, 但還是要用帶 1.1資料

                //1.1 電子發票證明聯(含一維條碼內容及QRcode內容)
                strBuilder.Append("M" + strSeparate);
                if (Setting.Environment.ToString().ToUpper() == "TEST")
                {
                    strBuilder.Append(SubStr(company.SellerName, 0, 30) + " - 測試" + strSeparate);//營業人名稱(15個中文字)
                }
                else
                {
                    strBuilder.Append(SubStr(company.SellerName, 0, 30) + strSeparate);//營業人名稱(15個中文字)
                }
                
                strBuilder.Append(printType + strSeparate);//列印種類
                strBuilder.Append(rePrint + strSeparate);//補印
                strBuilder.Append(invoice.InvoiceNo + strSeparate);//發票號碼
                strBuilder.Append(invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm:ss") + strSeparate);//西元交易日期時間
                strBuilder.Append(invoice.RandomNumber + strSeparate);//隨機碼
                strBuilder.Append(Convert.ToInt32(invoice.TotalAmt).ToString("N0") + strSeparate);//總計
                strBuilder.Append(invoice.SellerBAN + strSeparate);//賣方統一編號
                strBuilder.Append(invoice.BuyerBAN + strSeparate);//買方統一編號
                strBuilder.Append("" + strSeparate);//買方名稱(給折讓單的買方名稱使用)
                strBuilder.Append(invoice.MainRemark + strSeparate);//備註說明一
                strBuilder.Append("" + strSeparate);//備註說明二

                //二維條碼內容77碼
                strBuilder.Append(invoice.InvoiceDate.ToString("yyyy-MM-dd") + strSeparate);//發票日期
                strBuilder.Append(Convert.ToInt32(invoice.SalesAmt).ToString("N0") + strSeparate);//銷售額
                strBuilder.Append(invoiceDetails.Count + strSeparate);//明細資料合計幾項

                //其他
                strBuilder.Append(invoice.TaxType + strSeparate);//課稅別
                strBuilder.Append(Convert.ToInt32(invoice.SalesAmt).ToString("N0") + strSeparate);//銷售額
                strBuilder.Append(Convert.ToInt32(invoice.TaxAmt).ToString("N0") + strSeparate);//營業稅額
                strBuilder.Append("" + strSeparate);//收件者(採用A4樣式列印)
                strBuilder.Append("" + strSeparate);//收件者地址(採用A4樣式列印,內含郵遞區號)
                strBuilder.Append("");//註記(採用A4樣式列印)
                #endregion

                #region 明細檔字串

                //1.2 二維條碼內容 77碼 (商品明細)
                foreach (PosInvoiceDetail invoiceDetail in invoiceDetails)
                {
                    strBuilder.AppendLine();
                    strBuilder.Append("QD" + strSeparate);
                    strBuilder.Append(invoiceDetail.ItemName + strSeparate);//品名
                    strBuilder.Append(Convert.ToInt32(invoiceDetail.Qty).ToString("N0") + strSeparate);//數量
                    strBuilder.Append(Convert.ToInt32(invoiceDetail.UnitPrice).ToString("N0") + strSeparate);//單價
                    strBuilder.Append(invoiceDetail.TaxType + strSeparate);//課稅別 (折讓單)
                    if (invoiceDetail.TaxAmt.HasValue)
                    {
                        strBuilder.Append(Convert.ToInt32(invoiceDetail.TaxAmt).ToString("N0"));//營業稅額 (折讓單)
                    }
                    else
                    {
                        strBuilder.Append("");//營業稅額 (折讓單)
                    }
                }

                //1.3 交易明細表(銷售明細表)
                string strTmp = "", strTmp1 = "";
                //D｜銷貨明細表
                strBuilder.AppendLine();
                if (invoice.PrintMark == "Y")
                {
                    strBuilder.Append("D" + strSeparate + "交易明細");
                }
                else
                {
                    strBuilder.Append("D" + strSeparate + "載具明細");
                }

                if (invoice.PrintMark == "N")
                {
                    strBuilder.AppendLine();
                    strBuilder.Append("D" + strSeparate);
                    if (invoice.NPOBAN != "")
                    {
                        strBuilder.Append("載具碼/愛心碼:" + invoice.NPOBAN + "   ");
                    }
                    if (invoice.CarrierId1 != "")
                    {
                        strBuilder.Append("載具碼/愛心碼:" + invoice.CarrierId1);
                    }
                }

                ////D｜營業人名稱(全名)(賣方)
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + company.SellerName);

                ////D｜營業人地址(賣方)
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + company.Address);

                ////D｜出貨單號(賣方)
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + "出貨單號:" + invoice.ShipmentNo);

                ////D｜營業人電話(賣方)
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + "TEL:" + company.Tel);

                ////D｜賣方統編：12345678
                //strBuilder.AppendLine();
                //strTmp = "D" + strSeparate + "賣方:" + (invoice.SellerBAN ?? "").PadLeft(8);
                //strTmp = strTmp + ("買方:" + (invoice.BuyerBAN ?? "").PadLeft(8)).ToString().PadLeft(30 - GetBytesLength(strTmp));
                //strBuilder.Append(strTmp);

                if (string.IsNullOrEmpty(invoice.Cross_Border) || invoice.Cross_Border.ToLower() == "null")
                {
                    //非跨境／非零元內部序號訂單
                    //D｜交易時間：yyyy-MM-dd HH:mm:ss
                    strBuilder.AppendLine();
                    strBuilder.Append("D" + strSeparate + invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm:ss"));

                    //D｜發票號碼：AA12345678
                    strBuilder.AppendLine();
                    strBuilder.Append("D" + strSeparate + "發票號碼:" + invoice.InvoiceNo);
                }
                else
                {
                    // 跨境：真實憑證在蝦皮；零元：內部序號非正式字軌，皆不於明細表列印此兩行
                }

                //D｜訂單號碼：XXXXX
                strBuilder.AppendLine();
                strBuilder.Append("D" + strSeparate + "訂單號碼:" + invoice.OrderNo);

                //D｜揀貨單號：XXXXX
                strBuilder.AppendLine();
                strBuilder.Append("D" + strSeparate + "揀貨單號:" + mas_No);

                //D｜分隔線
                strBuilder.AppendLine();
                strBuilder.Append("D" + strSeparate + "------------------------------");

                ////D｜空白行
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + "");

                //D｜明細抬頭:品名 數量 金額
                strBuilder.AppendLine();
                strBuilder.Append("D" + strSeparate + "品名            數量    金額");

                //2018130 : 應稅/混合稅率 = TX / 零稅 = ZX / 免稅 = 兩個空白
                string strTX = "  ";
                if (invoice.TaxType == "1" ||
                    invoice.TaxType == "9")
                {
                    strTX = "TX";
                }
                else if (invoice.TaxType == "2")
                {
                    strTX = "ZX";
                }
                //foreach (PosInvoiceDetail invoiceDetail in invoiceDetails)
                //{                    
                //    strBuilder.AppendLine();
                //    strTmp = "D" + strSeparate + SubStr(invoiceDetail.ItemName, 0, 8);//品名(取四個中文字)
                //    strTmp1 = strTmp.PadRight(13 - strTmp.Length) + "$" + (Convert.ToInt32(invoiceDetail.UnitPrice).ToString("N0") + "*" + Convert.ToInt32(invoiceDetail.Qty).ToString("N0"));
                //    strBuilder.Append(strTmp1 + Convert.ToInt32((invoiceDetail.Qty * invoiceDetail.UnitPrice)).ToString("N0").PadLeft(30 - GetBytesLength(strTmp1)) + strTX);

                //    //strBuilder.Append(invoiceDetail.TaxType + strSeparate);//課稅別 (折讓單)
                //    //strBuilder.Append(invoiceDetail.TaxAmt + strSeparate);//營業稅額 (折讓單)
                //}
                foreach (PosInvoiceDetail invoiceDetail in invoiceDetails)
                {
                    strBuilder.AppendLine();
                    strTmp = "D" + strSeparate + invoiceDetail.ItemID;
                    strTmp1 = strTmp + "  $" + (Convert.ToInt32(invoiceDetail.UnitPrice).ToString("N0") + "*" + Convert.ToInt32(invoiceDetail.Qty).ToString("N0"));
                    strBuilder.Append(strTmp1 + Convert.ToInt32((invoiceDetail.Qty * invoiceDetail.UnitPrice)).ToString("N0").PadLeft(30 - GetBytesLength(strTmp1)) + strTX);
                    strBuilder.AppendLine();
                    strBuilder.Append("D" + strSeparate + SubStr(invoiceDetail.ItemName, 0, 28));//品名(取14個中文字);

                    //strBuilder.Append(invoiceDetail.TaxType + strSeparate);//課稅別 (折讓單)
                    //strBuilder.Append(invoiceDetail.TaxAmt + strSeparate);//營業稅額 (折讓單)
                }

                //D｜分隔線
                strBuilder.AppendLine();
                strBuilder.Append("D" + strSeparate + "------------------------------");

                ////D｜空白行
                //strBuilder.AppendLine();
                //strBuilder.Append("D" + strSeparate + "");

                //D｜合計：                    １項
                strBuilder.AppendLine();
                strTmp = "D" + strSeparate + "合計:";
                strTmp = strTmp + Convert.ToInt32(invoiceDetails.Sum(d => d.Qty)).ToString("N0").PadLeft(30 - GetBytesLength(strTmp)) + "項";
                strBuilder.Append(strTmp);

                //D｜銷售額：                 105元
                strBuilder.AppendLine();
                strTmp = "D" + strSeparate + "未稅金額:";
                // 根據課稅別選擇正確的金額欄位
                decimal salesAmount = invoice.TaxType == "1" ? invoice.SalesAmt ?? 0 : invoice.FreeTaxSalesAmt ?? 0;
                strTmp = strTmp + Convert.ToInt32(salesAmount).ToString("N0").PadLeft(30 - GetBytesLength(strTmp)) + "元";
                strBuilder.Append(strTmp);

                //D｜稅額：                     0元
                strBuilder.AppendLine();
                strTmp = "D" + strSeparate + "稅額:";
                strTmp = strTmp + Convert.ToInt32(invoice.TaxAmt).ToString("N0").PadLeft(30 - GetBytesLength(strTmp)) + "元";
                strBuilder.Append(strTmp);

                //D｜總計：                   105元
                strBuilder.AppendLine();
                strTmp = "D" + strSeparate + "總計:";
                strTmp = strTmp + Convert.ToInt32(invoice.TotalAmt).ToString("N0").PadLeft(30 - GetBytesLength(strTmp)) + "元";
                strBuilder.Append(strTmp);

                if (invoice.PrintMark == "Y")
                {
                    strBuilder.AppendLine();
                    strBuilder.Append("D" + strSeparate + "退貨時請攜帶電子發票證明聯正本");
                }
                #endregion

                #endregion

                // 先存為 .tmp 檔案，確認寫入成功後再重新命名為 .txt
                return SaveToFileWithTemp(strBuilder.ToString(), filePath);
            }
            catch (Exception ex)
            {
                return (false, $"組合發票字串時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 安全地將內容寫入檔案，先寫入 .tmp 檔案，確認成功後再重新命名為 .txt
        /// </summary>
        /// <param name="content">要寫入的內容</param>
        /// <param name="filePath">目標檔案路徑（不含副檔名）</param>
        /// <returns>寫入結果，包含成功狀態和錯誤訊息</returns>
        private static (bool Success, string ErrorMessage) SaveToFileWithTemp(string content, string filePath)
        {
            try
            {
                // 確保目錄存在
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 建立 .tmp 檔案路徑
                string tempFilePath = filePath + ".tmp";
                string finalFilePath = filePath + ".txt";

                // 先寫入 .tmp 檔案
                File.WriteAllText(tempFilePath, content, Encoding.UTF8);

                // 確認 .tmp 檔案存在且大小正確
                if (!File.Exists(tempFilePath))
                {
                    return (false, "無法建立暫存檔案");
                }

                // 如果最終檔案已存在，先刪除
                if (File.Exists(finalFilePath))
                {
                    File.Delete(finalFilePath);
                }

                // 將 .tmp 檔案重新命名為 .txt 檔案
                File.Move(tempFilePath, finalFilePath);

                return (true, "檔案寫入成功");
            }
            catch (Exception ex)
            {
                // 清理可能存在的 .tmp 檔案
                string tempFilePath = filePath + ".tmp";
                if (File.Exists(tempFilePath))
                {
                    try
                    {
                        File.Delete(tempFilePath);
                    }
                    catch
                    {
                        // 忽略清理時的錯誤
                    }
                }

                return (false, $"檔案寫入失敗: {ex.Message}");
            }
        }

        /// <summary>
        /// 將半形字元轉換為全形字元
        /// </summary>
        /// <param name="input">輸入字串</param>
        /// <returns>轉換後的字串</returns>
        private static string StringConvertToWide(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            StringBuilder result = new StringBuilder();
            foreach (char c in input)
            {
                if (c == '|')
                {
                    result.Append('｜'); // 全形直線
                }
                else
                {
                    result.Append(c);
                }
            }
            return result.ToString();
        }

        /// <summary>
        /// 取得字串的位元組長度（中文字算2個位元組）
        /// </summary>
        /// <param name="input">輸入字串</param>
        /// <returns>位元組長度</returns>
        private static int GetBytesLength(string input)
        {
            if (string.IsNullOrEmpty(input))
                return 0;

            int length = 0;
            foreach (char c in input)
            {
                if (c > 127)
                {
                    length += 2; // 中文字或其他全形字元
                }
                else
                {
                    length += 1; // ASCII字元
                }
            }
            return length;
        }

        /// <summary>
        /// 截取字串（考慮中文字元）
        /// </summary>
        /// <param name="input">輸入字串</param>
        /// <param name="startIndex">開始索引</param>
        /// <param name="maxBytes">最大位元組數</param>
        /// <returns>截取後的字串</returns>
        private static string SubStr(string input, int startIndex, int maxBytes)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            if (startIndex >= input.Length)
                return string.Empty;

            int byteCount = 0;
            int charCount = 0;
            
            for (int i = startIndex; i < input.Length; i++)
            {
                char c = input[i];
                int charBytes = c > 127 ? 2 : 1;
                
                if (byteCount + charBytes > maxBytes)
                    break;
                    
                byteCount += charBytes;
                charCount++;
            }
            
            return input.Substring(startIndex, charCount);
        }

        /// <summary>
        /// 使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
        /// </summary>
        /// <param name="filePath">發票檔案路徑</param>
        public static void ExecutePrintInvoiceProcess()
        {
            try
            {
                // 檢查 Setting.InvoiceNoFilePath 內是否有 txt 檔案
                if (string.IsNullOrEmpty(Setting.InvoiceNoFilePath) || !Directory.Exists(Setting.InvoiceNoFilePath))
                {
                    return; // 路徑為空或不存在，直接返回
                }

                // 檢查目錄內是否有 txt 檔案
                string[] txtFiles = Directory.GetFiles(Setting.InvoiceNoFilePath, "*.txt");
                if (txtFiles.Length == 0)
                {
                    return; // 沒有 txt 檔案，直接返回
                }

                // 尋找 PrintInvoice.Printing.exe 的路徑
                string exePath = FindPrintingExecutable();

                // 檢查執行檔是否存在
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    string errorMsg = string.IsNullOrEmpty(exePath)
                        ? "找不到 PrintInvoice.Printing.exe 在任何已知位置"
                        : $"找不到 PrintInvoice.Printing.exe: {exePath}";

                    //PrintInvoice.Core.LogWriter.WriteLog(errorMsg);
                    throw new FileNotFoundException(errorMsg);
                }

                // 建立命令列參數
                string arguments = BuildCommandLineArguments();

                //PrintInvoice.Core.LogWriter.WriteLog("啟動 PrintInvoice.Printing: {0} {1}", exePath, arguments);

                // 診斷：記錄更多詳細資訊
                //string fileDirectory = Setting.InvoiceNoFilePath;//Path.GetDirectoryName(filePath);
                //PrintInvoice.Core.LogWriter.WriteLog("印表機名稱: {0}", _printerName);
                //PrintInvoice.Core.LogWriter.WriteLog("發票檔案: {0}", filePath);
                //PrintInvoice.Core.LogWriter.WriteLog("檔案目錄: {0}", fileDirectory);
                //PrintInvoice.Core.LogWriter.WriteLog("檔案是否存在: {0}", File.Exists(filePath));
                //PrintInvoice.Core.LogWriter.WriteLog("目錄是否存在: {0}", Directory.Exists(fileDirectory));
                //PrintInvoice.Core.LogWriter.WriteLog("PrintUploadPath 設定: {0}", PrintInvoice.Core.Setting.PrintUploadPath);

                // 建立 ProcessStartInfo
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = exePath,//"D:\\0_金財通文件\\1_專案開發\\2_20250312_農學社物流-單機版配號程式\\需求確認\\PrintInvoiceNungHsueh.ShippingAudit\\bin\\Debug\\net8.0-windows\\PrintInvoice.Printing\\PrintInvoice.Printing.exe"
                    Arguments = arguments,//"-printer \"EPSON TM-T70II Receipt5\" -dir \"D:\\ShippingAudit\\Print\\\""
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true, // 不顯示視窗，在背景執行
                    WorkingDirectory = Path.GetDirectoryName(exePath) // 設定工作目錄為 exe 所在目錄
                };

                // 啟動程序
                using (Process process = Process.Start(startInfo))
                {
                    // 讀取輸出
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();

                    // 等待程序完成
                    process.WaitForExit();

                    // 記錄結果
                    if (process.ExitCode == 0)
                    {
                        //PrintInvoice.Core.LogWriter.WriteLog("PrintInvoice.Printing 執行成功: {0}", filePath);
                        //if (!string.IsNullOrEmpty(output))
                        //{
                        //    PrintInvoice.Core.LogWriter.WriteLog("程序輸出: {0}", output);
                        //}
                    }
                    else
                    {
                        //PrintInvoice.Core.LogWriter.WriteLog("PrintInvoice.Printing 執行失敗，結束代碼: {0}, 檔案: {1}", process.ExitCode, filePath);

                        //string errorMessage = $"PrintInvoice.Printing 執行失敗\n結束代碼: {process.ExitCode}\n檔案: {filePath}";

                        //// 記錄標準輸出（即使失敗也可能有有用的資訊）
                        //if (!string.IsNullOrEmpty(output))
                        //{
                        //    //PrintInvoice.Core.LogWriter.WriteLog("程序標準輸出: {0}", output);
                        //    errorMessage += $"\n標準輸出: {output}";
                        //}

                        //if (!string.IsNullOrEmpty(error))
                        //{
                        //    errorMessage += $"\n錯誤訊息: {error}";
                        //    //PrintInvoice.Core.LogWriter.WriteLog("程序錯誤輸出: {0}", error);
                        //}

                        // 記錄詳細錯誤訊息到錯誤檔案
                        //var errMsg = string.Format("{0}{1}{2}{3}{4}{5}",
                        //    "--------------------------------------------------------------------------------------------------------\r\n",
                        //    "--------------------------------------------------------------------------------------------------------\r\n",
                        //    "--------------------------------------------------------------------------------------------------------\r\n",
                        //    DateTime.Now,
                        //    "\r\n",
                        //    errorMessage);

                        //System.IO.File.AppendAllText(string.Format("{0}/{1}error.txt", _uploadError, DateTime.Now.ToString("yyyyMMdd")), errMsg);
                    }
                }
            }
            catch (Exception ex)
            {
                //PrintInvoice.Core.LogWriter.WriteLog("執行 PrintInvoice.Printing 時發生錯誤: {0}", ex.Message);

                //var errMsg = string.Format("{0}{1}{2}{3}{4}{5}",
                //    "--------------------------------------------------------------------------------------------------------\r\n",
                //    "--------------------------------------------------------------------------------------------------------\r\n",
                //    "--------------------------------------------------------------------------------------------------------\r\n",
                //    DateTime.Now,
                //    "\r\n",
                //    $"執行 PrintInvoice.Printing 時發生錯誤: {ex.Message}\n檔案: {filePath}\n詳細錯誤: {ex}");

                //System.IO.File.AppendAllText(string.Format("{0}/{1}error.txt", _uploadError, DateTime.Now.ToString("yyyyMMdd")), errMsg);
                throw new Exception("列印發票錯誤 : " + ex.Message);
            }
        }

        /// <summary>
        /// 尋找 PrintInvoice.Printing.exe 執行檔
        /// </summary>
        /// <returns>執行檔的完整路徑，如果找不到則返回 null</returns>
        private static string FindPrintingExecutable()
        {
            // .NET 8 方式：取得應用程式執行目錄
            // 選項1: 使用 Environment.ProcessPath (推薦，.NET 6+)
            string appDirectory = Path.GetDirectoryName(Environment.ProcessPath) ?? AppDomain.CurrentDomain.BaseDirectory;
            
            // 優先使用與 PrintInvoice.exe 相同目錄下的 PrintInvoice.Printing 子目錄
            string primaryPath = Path.Combine(appDirectory, "PrintInvoice.Printing", "PrintInvoice.Printing.exe");

            // 檢查主要路徑是否存在
            if (File.Exists(primaryPath))
            {
                return primaryPath;
            }

            // 備用方案：檢查 BaseDirectory
            string fallbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PrintInvoice.Printing", "PrintInvoice.Printing.exe");
            if (File.Exists(fallbackPath))
            {
                //PrintInvoice.Core.LogWriter.WriteLog("使用備用路徑: {0}", fallbackPath);
                return fallbackPath;
            }

            return primaryPath; // 返回主要路徑，讓後續的檢查處理錯誤
        }

        /// <summary>
        /// 建立 PrintInvoice.Printing 的命令列參數 (只傳入必要參數)
        /// </summary>
        /// <param name="filePath">發票檔案路徑</param>
        /// <returns>命令列參數字串</returns>
        private static string BuildCommandLineArguments()
        {
            // 取得檔案所在目錄
            //string fileDirectory = filePath; //Path.GetDirectoryName(filePath);
            var fileDirectory = Setting.InvoiceNoFilePath;
            // 確保目錄存在（如果不存在則嘗試建立）
            if (!Directory.Exists(fileDirectory))
            {
                try
                {
                    Directory.CreateDirectory(fileDirectory);
                    //PrintInvoice.Core.LogWriter.WriteLog("建立目錄: {0}", fileDirectory);
                }
                catch (Exception ex)
                {
                    //PrintInvoice.Core.LogWriter.WriteLog("無法建立目錄 {0}: {1}", fileDirectory, ex.Message);
                    throw new DirectoryNotFoundException($"無法存取或建立目錄: {fileDirectory}");
                }
            }

            // 只傳入必要參數
            var args = new List<string>
            {
                "-printer", $"\"{ Setting.InvoicePrinter}\"",
                "-dir", $"\"{fileDirectory}\""
            };

            return string.Join(" ", args);
        }



        /// <summary>
        /// 產生CSV回饋檔（同步版本）
        /// </summary>
        /// <param name="masNo">揀貨單號</param>
        /// <returns>產生結果，包含成功狀態、檔案路徑和錯誤訊息</returns>
        public static (bool Success, string FilePath, string ErrorMessage) GenerateFeedbackCsv(string masNo)
        {
            try
            {
                // 驗證輸入參數
                if (string.IsNullOrWhiteSpace(masNo))
                {
                    return (false, "", "揀貨單號不能為空");
                }

                // 建立服務實例
                var orderMService = new OrderMService();
                var posInvoiceService = new PosInvoiceService();

                // 根據Mas_No查詢OrderM                
                var tmpOrderM = orderMService.GetOrderMByMasNo(masNo);
                if (tmpOrderM == null)
                {
                    return (false, "", $"找不到揀貨單號為 {masNo} 的訂單資料");
                }
                var orderM = tmpOrderM[0];

                // 重新取得該訂單的OrderDetail資料
                var orderDetails = orderMService.GetOrderDetailsForFeedBackByQueryCriteria(orderM.Id);

                if (orderDetails == null || orderDetails.Count == 0)
                {
                    return (false, "", $"找不到揀貨單號為 {masNo} 的訂單明細資料");
                }

                // 取出 UserAccount 的所有資料備用
                var userAccountService = new UserAccountService();
                var allUserAccounts = userAccountService.GetAllUserAccounts();

                // 寫入 CSV 標題行 (依照 FeedbackCsvRow 格式)
                var csvData = GenerateFeedbackCsvRows(orderDetails);                

                // 寫入資料行
                foreach (var data in csvData)
                {
                    var tax_code = data.Tax_code;
                    //if (tax_code == "0")
                    //{
                    //    tax_code = "OUTTAX1";
                    //}
                    //else if (tax_code == "5")
                    //{
                    //    tax_code = "OUTTAX2";
                    //}
                    if (tax_code == "1")
                    {
                        tax_code = "OUTTAX1";
                    }
                    else if (tax_code == "3")
                    {
                        tax_code = "OUTTAX2";
                    }

                    var status_flag = data.Status_flg;
                    if (status_flag == Enums.OrderStatus.FinishAll.ToString())
                    {
                        status_flag = "P";
                    }
                    else if (status_flag == Enums.OrderStatus.FinishPart.ToString())
                    {
                        status_flag = "M";
                    }
                    else if (status_flag == Enums.OrderStatus.Deleted.ToString())
                    {
                        status_flag = "C";
                    }

                    // 利用 username 取出帳號的名稱
                    var userAccount = allUserAccounts.FirstOrDefault(u => u.Account == data.User_name);
                    var displayUserName = userAccount?.AccountName ?? data.User_name;

                    data.Tax_code = tax_code;
                    data.Status_flg = status_flag; 
                    data.User_name = displayUserName;
                }

                // 4. 產生CSV檔案
                if (csvData.Count == 0)
                {
                    return (false, "", "沒有符合條件的資料可以輸出");
                }

                // 確保匯出目錄存在
                if (string.IsNullOrWhiteSpace(Setting.ErpFeedbackFilePath))
                {
                    return (false, "", "未設定匯出回饋檔目錄");
                }

                if (!Directory.Exists(Setting.ErpFeedbackFilePath))
                {
                    Directory.CreateDirectory(Setting.ErpFeedbackFilePath);
                }

                // 產生檔案名稱：'Feedback_' + yyyyMMddhhmmssfff
                string fileName = $"Feedback_{DateTime.Now:yyyyMMddHHmmssfff}.csv";
                string filePath = Path.Combine(Setting.ErpFeedbackFilePath, fileName);

                // 寫入CSV檔案
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入CSV標題列
                    writer.WriteLine("Mas_date,Mas_no,Acc_code,Acc_name,Cs_ref,Our_ref,Transpot,Tax_ref,Mas_remark,Stk_c,Stk_name,Net_price,Stk_qty,Tax_code,Item_pk_no,Item_remark,Status_flg,Inv_date,Inv_no,Inv_amt,Ab_reason,Station_code,User_name,Act_qty");

                    // 寫入資料列
                    foreach (var row in csvData)
                    {
                        writer.WriteLine($"{EscapeCsvField(row.Mas_date)},{EscapeCsvField(row.Mas_no)},{EscapeCsvField(row.Acc_code)},{EscapeCsvField(row.Acc_name)},{EscapeCsvField(row.Cs_ref)},{EscapeCsvField(row.Our_ref)},{EscapeCsvField(row.Transpot)},{EscapeCsvField(row.Tax_ref)},{EscapeCsvField(row.Mas_remark)},{EscapeCsvField(row.Stk_c)},{EscapeCsvField(row.Stk_name)},{EscapeCsvField(row.Net_price)},{EscapeCsvField(row.Stk_qty)},{EscapeCsvField(row.Tax_code)},{EscapeCsvField(row.Item_pk_no)},{EscapeCsvField(row.Item_remark)},{EscapeCsvField(row.Status_flg)},{EscapeCsvField(row.Inv_date)},{EscapeCsvField(row.Inv_no)},{EscapeCsvField(row.Inv_amt)},{EscapeCsvField(row.Ab_reason)},{EscapeCsvField(row.Station_code)},{EscapeCsvField(row.User_name)},{EscapeCsvField(row.Act_qty)}");
                    }
                }

                

                return (true, filePath, "CSV回饋檔產生成功");
            }
            catch (Exception ex)
            {
                return (false, "", $"產生CSV回饋檔時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 由訂單明細集合產生回饋CSV資料列集合（不寫檔）
        /// </summary>
        /// <param name="orderDetails">訂單明細集合</param>
        /// <returns>CSV資料列集合</returns>
        public static List<FeedbackCsvRow> GenerateFeedbackCsvRows(List<OrderDetail> orderDetails)
        {
            var csvData = new List<FeedbackCsvRow>();
            if (orderDetails == null || orderDetails.Count == 0)
            {
                return csvData;
            }

            var posInvoiceService = new PosInvoiceService();
            using (var context = new ShippingAuditContext())
            {
                // 取得異常原因資料表
                var errorReasons = context.PickingErrorReason
                    .Select(x => new { x.ReasonCode, x.ReasonDescription })
                    .ToList();
                var errorReasonDict = errorReasons.ToDictionary(x => x.ReasonCode, x => x.ReasonDescription);
                
                var orderMIds = orderDetails.Select(od => od.OrderMId).Distinct().ToList();
                var orderMs = context.OrderM
                    .Where(o => orderMIds.Contains(o.Id))
                    .ToList();
                var orderMById = orderMs.ToDictionary(o => o.Id);

                foreach (var orderDetail in orderDetails)
                {
                    if (!orderMById.TryGetValue(orderDetail.OrderMId, out var orderM))
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(orderM.InvoiceNos))
                    {
                        var invoiceNumbers = orderM.InvoiceNos.Split('/', StringSplitOptions.RemoveEmptyEntries);

                        foreach (var invoiceNo in invoiceNumbers)
                        {
                            var (invoice, invoiceDetails) = posInvoiceService.GetInvoiceByInvoiceNo(invoiceNo.Trim());

                            if (invoice != null)
                            {
                                bool shouldInclude = false;

                                if (invoice.TaxType == "1")
                                {
                                    if (orderDetail.Tax_Type == 1 && !VirtualOrderDetailHelper.Is99902(orderDetail))
                                        shouldInclude = true;
                                    else if (VirtualOrderDetailHelper.IsShippingFeeLine(orderDetail))
                                        shouldInclude = true;
                                    else if (VirtualOrderDetailHelper.Is99901(orderDetail))
                                        shouldInclude = true;
                                }
                                else if (invoice.TaxType == "3")
                                {
                                    if (orderDetail.Tax_Type == 3 && !VirtualOrderDetailHelper.Is99901(orderDetail))
                                        shouldInclude = true;
                                    else if (VirtualOrderDetailHelper.Is99902(orderDetail))
                                        shouldInclude = true;
                                }

                                if (shouldInclude)
                                {
                                    var station_code = Setting.MachineNo;
                                    var user_name = orderM.UpdatedBy;
                                    if (orderM.Status == Enums.OrderStatus.Deleted.ToString())
                                    {
                                        station_code = orderM.Cancel_Device;
                                        user_name = orderM.Cancel_Staff;
                                    }
                                    else
                                    {
                                        station_code = orderM.Ship_Device;
                                        user_name = orderM.Ship_Staff;
                                    }

                                    var csvRow = new FeedbackCsvRow
                                    {
                                        Mas_date = orderM.Mas_Date?.ToString("yyyy-MM-dd") ?? "",
                                        Mas_no = orderM.Mas_No ?? "",
                                        Acc_code = orderM.Acc_Code ?? "",
                                        Acc_name = orderM.Acc_Name ?? "",
                                        Cs_ref = orderM.Cs_Ref ?? "",
                                        Our_ref = orderM.Our_Ref ?? "",
                                        Transpot = orderM.Transpot ?? "",
                                        Tax_ref = orderM.Tax_Ref ?? "",
                                        Mas_remark = orderM.Remark ?? "",
                                        Stk_c = orderDetail.Stk_C ?? "",
                                        Stk_name = orderDetail.Stk_Name ?? "",
                                        Net_price = orderDetail.Net_Price?.ToString() ?? "",
                                        Stk_qty = orderDetail.Stk_Qty.ToString(),
                                        Tax_code = orderDetail.Tax_Type.ToString(),
                                        Item_pk_no = orderDetail.Item_Pk_No.ToString(),
                                        Item_remark = orderDetail.Item_Remark ?? "",
                                        Status_flg = orderM.Status ?? "",
                                        Inv_date = invoice.InvoiceDate.ToString("yyyy-MM-dd"),
                                        Inv_no = invoice.InvoiceNo ?? "",
                                        Inv_amt = invoice.TotalAmt?.ToString() ?? "",
                                        Ab_reason = (orderM.Excp_Remark != null && errorReasonDict.TryGetValue(orderM.Excp_Remark, out var reasonDesc)) ? reasonDesc : "",
                                        Station_code = station_code ?? "",
                                        User_name = user_name ?? "",
                                        Act_qty = GetFeedbackActQty(orderDetail, orderM).ToString()
                                    };

                                    csvData.Add(csvRow);
                                }
                            }
                        }
                    }
                    else
                    {
                        var station_code = Setting.MachineNo;
                        var user_name = orderM.UpdatedBy;
                        if (orderM.Status == Enums.OrderStatus.Deleted.ToString())
                        {
                            station_code = orderM.Cancel_Device;
                            user_name = orderM.Cancel_Staff;
                        }
                        else
                        {
                            station_code = orderM.Ship_Device;
                            user_name = orderM.Ship_Staff;
                        }

                        var csvRow = new FeedbackCsvRow
                        {
                            Mas_date = orderM.Mas_Date?.ToString("yyyy-MM-dd") ?? "",
                            Mas_no = orderM.Mas_No ?? "",
                            Acc_code = orderM.Acc_Code ?? "",
                            Acc_name = orderM.Acc_Name ?? "",
                            Cs_ref = orderM.Cs_Ref ?? "",
                            Our_ref = orderM.Our_Ref ?? "",
                            Transpot = orderM.Transpot ?? "",
                            Tax_ref = orderM.Tax_Ref ?? "",
                            Mas_remark = orderM.Remark ?? "",
                            Stk_c = orderDetail.Stk_C ?? "",
                            Stk_name = orderDetail.Stk_Name ?? "",
                            Net_price = orderDetail.Net_Price?.ToString() ?? "",
                            Stk_qty = orderDetail.Stk_Qty.ToString(),
                            Tax_code = orderDetail.Tax_Type.ToString(),
                            Item_pk_no = orderDetail.Item_Pk_No.ToString(),
                            Item_remark = orderDetail.Item_Remark ?? "",
                            Status_flg = orderM.Status ?? "",
                            Inv_date = "",
                            Inv_no = "",
                            Inv_amt = "",
                            Ab_reason = (orderM.Excp_Remark != null && errorReasonDict.TryGetValue(orderM.Excp_Remark, out var reasonDesc2)) ? reasonDesc2 : "",
                            Station_code = station_code ?? "",
                            User_name = user_name ?? "",
                            Act_qty = GetFeedbackActQty(orderDetail, orderM).ToString()
                        };

                        csvData.Add(csvRow);
                    }
                }
            }

            return csvData;
        }

        private static int GetFeedbackActQty(OrderDetail orderDetail, OrderM orderM)
        {
            if (VirtualOrderDetailHelper.IsNoBarcodeScanLine(orderDetail))
            {
                return orderM?.Status == Enums.OrderStatus.Deleted.ToString() ? 0 : orderDetail.Stk_Qty;
            }

            return orderDetail.Stk_Scanned_Qty;
        }


        /// <summary>
        /// 轉義CSV欄位值，處理包含逗號、引號或換行符的字串
        /// </summary>
        /// <param name="field">要轉義的欄位值</param>
        /// <returns>轉義後的字串</returns>
        private static string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
            {
                return "";
            }

            // 如果欄位包含逗號、引號或換行符，需要用引號包圍
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                // 將欄位中的引號替換為兩個引號
                field = field.Replace("\"", "\"\"");
                // 用引號包圍整個欄位
                return $"\"{field}\"";
            }

            return field;
        }        

        /// <summary>
        /// CSV回饋檔資料列模型
        /// </summary>
        public class FeedbackCsvRow
        {
            public string Mas_date { get; set; } = "";
            public string Mas_no { get; set; } = "";
            public string Acc_code { get; set; } = "";
            public string Acc_name { get; set; } = "";
            public string Cs_ref { get; set; } = "";
            public string Our_ref { get; set; } = "";
            public string Transpot { get; set; } = "";
            public string Tax_ref { get; set; } = "";
            public string Mas_remark { get; set; } = "";
            public string Stk_c { get; set; } = "";
            public string Stk_name { get; set; } = "";
            public string Net_price { get; set; } = "";
            public string Stk_qty { get; set; } = "";
            public string Tax_code { get; set; } = "";
            public string Item_pk_no { get; set; } = "";
            public string Item_remark { get; set; } = "";
            public string Status_flg { get; set; } = "";
            public string Inv_date { get; set; } = "";
            public string Inv_no { get; set; } = "";
            public string Inv_amt { get; set; } = "";
            public string Ab_reason { get; set; } = "";
            public string Station_code { get; set; } = "";
            public string User_name { get; set; } = "";
            public string Act_qty { get; set; } = "";
        }
    
    
    
    
    
    
    
    
    
    
    }
}
