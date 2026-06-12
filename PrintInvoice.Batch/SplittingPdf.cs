using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace PrintInvoice.Batch
{
    public class SplittingPdf
    {
        /// <summary>
        /// 異步分割PDF檔案，一次處理一個檔案並更新資料庫
        /// </summary>
        public async Task SplitPdfsAsync(string outputDir, List<string> filePaths = null)
        {
            //判斷是否有西元年月日資料夾 (20250911)
            var subFolder = DateTime.Today.ToString("yyyyMMdd");
            
            // 結合 outputDir 和 subFolder 成一個新的資料夾路徑
            var combinedOutputDir = Path.Combine(outputDir, subFolder);

            // 確保 combinedOutputDir 目錄存在
            if (!Directory.Exists(combinedOutputDir))
            {
                Directory.CreateDirectory(combinedOutputDir);
            }

            if (filePaths == null || filePaths.Count == 0)
            {
                return;
            }

            // 一次處理一個檔案
            foreach (var filePath in filePaths)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine($"開始處理檔案: {Path.GetFileName(filePath)}");
                    
                    var fileName = Path.GetFileName(filePath);
                    
                    // 判斷檔案類型並處理
                    if (fileName.Contains("萊爾富") || fileName.Contains("711") || fileName.Contains("全家"))
                    {
                        //一頁四張
                        await ProcessQuarterFileAsync(filePath, combinedOutputDir);
                    }
                    else if (fileName.Contains("店到店") || fileName.Contains("店到家宅配"))
                    {
                        //一頁一張
                        await ProcessOnePageFileAsync(filePath, combinedOutputDir);

                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"檔案 {fileName} 不符合處理條件，跳過");
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"完成處理檔案: {fileName}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"處理檔案 {filePath} 時發生錯誤: {ex.Message}");
                    // 繼續處理下一個檔案，不中斷整個流程
                }
            }
        }

        /// <summary>
        /// 同步分割PDF檔案（保持向後兼容）
        /// </summary>
        public void SplitPdfs(string outputDir, List<string> filePaths = null)
        {
            // 使用異步方法但同步等待
            SplitPdfsAsync(outputDir, filePaths).Wait();
        }

        /// <summary>
        /// 處理四等份檔案（萊爾富、711、全家）
        /// </summary>
        private async Task ProcessQuarterFileAsync(string inputPath, string outputDir)
        {
            try
            {
                // 開啟 PDF 文件
                using var inputDoc = PdfReader.Open(inputPath, PdfDocumentOpenMode.Import);
                
                string fileName = Path.GetFileNameWithoutExtension(inputPath);
                System.Diagnostics.Debug.WriteLine($"處理四等份檔案: {fileName}, PDF 總頁數: {inputDoc.PageCount}");

                // 判斷通路類型
                string transpotChannel = GetTranspotChannel(inputPath);

                // 處理每一頁
                for (int pageIndex = 0; pageIndex < inputDoc.PageCount; pageIndex++)
                {
                    var page = inputDoc.Pages[pageIndex];
                    var width = page.Width.Point;
                    var height = page.Height.Point;

                    System.Diagnostics.Debug.WriteLine($"第 {pageIndex + 1} 頁尺寸: {width} x {height}");

                    var halfWidth = width / 2;
                    var halfHeight = height / 2;

                    // 根據檔案名稱設定不同的區域
                    var regions = GetQuarterRegions(inputPath, halfWidth, halfHeight);

                    // 為每個區域創建分割的 PDF
                    for (int i = 0; i < 4; i++)
                    {
                        var region = regions[i];
                        string outputFileName = $"{fileName}_Page_{pageIndex + 1:D3}_{region.name}.pdf";
                        string outputPath = Path.Combine(outputDir, outputFileName);

                        // 刪除已存在的檔案
                        if (File.Exists(outputPath))
                        {
                            File.Delete(outputPath);
                        }

                        // 創建新的 PDF 文件
                        var outputDoc = new PdfSharp.Pdf.PdfDocument();
                        var newPage = outputDoc.AddPage(page);

                        // 設定 CropBox 來裁切頁面
                        newPage.Elements["/CropBox"] = new PdfArray(outputDoc, new[]
                        {
                            new PdfReal(region.x),
                            new PdfReal(region.y),
                            new PdfReal(region.x + region.w),
                            new PdfReal(region.y + region.h)
                        });

                        // 儲存分割後的 PDF
                        outputDoc.Save(outputPath);
                        outputDoc.Close();

                        // 重新命名PDF檔案（內部已包含資料庫更新）jackrita
                        //outputPath : C:\\ShippingAudit\\SplitPdfFile\\20251001\\0908書弗雷_711_Page_001_左上.pdf
                        //fileName : 0908書弗雷_711
                        //await RenamingPdf.ProcessFile(outputPath, fileName);

                        System.Diagnostics.Debug.WriteLine($"已創建: {outputFileName} (區域: {region.x}, {region.y}, {region.w}, {region.h})");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"檔案 {fileName} 四等份分割完成！共處理 {inputDoc.PageCount} 頁，產生 {inputDoc.PageCount * 4} 個分割檔案");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"處理四等份檔案 {inputPath} 時發生錯誤: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 處理單頁檔案（店到店）
        /// </summary>
        private async Task ProcessOnePageFileAsync(string inputPath, string outputDir)
        {
            try
            {
                // 1. 驗證 inputPath 必須包含 '店到店' wording
                if (!inputPath.Contains("店到店") && !inputPath.Contains("店到家宅配"))
                {
                    System.Diagnostics.Debug.WriteLine($"檔案路徑不包含'店到店' 或 '店到家宅配'，跳過處理: {inputPath}");
                    return;
                }

                // 開啟 PDF 文件
                using var inputDoc = PdfReader.Open(inputPath, PdfDocumentOpenMode.Import);

                string fileName = Path.GetFileNameWithoutExtension(inputPath);
                System.Diagnostics.Debug.WriteLine($"處理檔案: {fileName}, PDF 總頁數: {inputDoc.PageCount}");

                // 2. 把傳入pdf 切割成每頁，並存檔
                for (int pageIndex = 0; pageIndex < inputDoc.PageCount; pageIndex++)
                {
                    var page = inputDoc.Pages[pageIndex];
                    var width = page.Width.Point;
                    var height = page.Height.Point;

                    System.Diagnostics.Debug.WriteLine($"第 {pageIndex + 1} 頁尺寸: {width} x {height}");

                    // 定義裁切區域 (店到店專用)
                    // 可以根據需要調整這些座標值
                    var region = new { x = 0.0, y = 0.0, w = width, h = height };

                    // 根據檔案名稱或頁面內容設定不同的裁切區域
                    if (inputPath.Contains("店到店"))
                    {
                        // 店到店專用裁切區域設定
                        // 可以根據實際需求調整這些數值
                        region = new { x = 3.0, y = 128.0, w = 220.0, h = 290.0 };
                    }
                    else if (inputPath.Contains("店到家宅配"))
                    {
                        // 店到店專用裁切區域設定
                        // 可以根據實際需求調整這些數值
                        region = new { x = 3.0, y = 86.0, w = 220.0, h = 328.0 };
                    }

                    // 為每一頁創建單獨的 PDF 檔案
                    string outputFileName = $"{fileName}_Page_{pageIndex + 1:D3}.pdf";
                    string outputPath = Path.Combine(outputDir, outputFileName);

                    // 刪除已存在的檔案
                    if (File.Exists(outputPath))
                    {
                        File.Delete(outputPath);
                    }

                    // 創建新的 PDF 文件
                    var outputDoc = new PdfSharp.Pdf.PdfDocument();
                    var newPage = outputDoc.AddPage(page);

                    // 設定 CropBox 來裁切頁面
                    newPage.Elements["/CropBox"] = new PdfArray(outputDoc, new[]
                    {
                        new PdfReal(region.x),
                        new PdfReal(region.y),
                        new PdfReal(region.x + region.w),
                        new PdfReal(region.y + region.h)
                    });

                    // 儲存單頁 PDF
                    outputDoc.Save(outputPath);
                    outputDoc.Close();

                    // 使用靜態方法處理單一檔案，傳入原始PDF檔名
                    //outputPath : C:\\ShippingAudit\\SplitPdfFile\\20251001\\0908啃書_店到店1_Page_001.pdf
                    //fileName : 0908啃書_店到店1
                    //await RenamingPdf.ProcessFile(outputPath, fileName);

                    System.Diagnostics.Debug.WriteLine($"已創建: {outputFileName} (裁切區域: {region.x}, {region.y}, {region.w}, {region.h})");
                }

                System.Diagnostics.Debug.WriteLine($"檔案 {fileName} 分割完成！共處理 {inputDoc.PageCount} 頁，產生 {inputDoc.PageCount} 個單頁檔案");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"處理檔案 {inputPath} 時發生錯誤: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"錯誤詳細資訊: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// 取得通路類型
        /// </summary>
        private string GetTranspotChannel(string filePath)
        {
            var fileName = Path.GetFileName(filePath);
            if (fileName.Contains("萊爾富"))
                return "萊爾富";
            else if (fileName.Contains("711"))
                return "7-11";
            else if (fileName.Contains("全家"))
                return "全家";
            else if (fileName.Contains("店到店"))
                return "店到店";
            else
                return "未知";
        }

        /// <summary>
        /// 取得四等份區域設定
        /// </summary>
        private (string name, double x, double y, double w, double h)[] GetQuarterRegions(string inputPath, double halfWidth, double halfHeight)
        {
            if (inputPath.Contains("萊爾富"))
            {
                return new (string name, double x, double y, double w, double h)[]
                {
                   // ("左上", x1, y1, x2, y2),
                            // [x1,y1] : pdf 左下方的起點
                            // [x2] : 由 x1 往右的距離
                            // [y2] : 由 x2 往上的距離                            
                            ("左上", 23, 433, 262, 400),
                            ("右上", 303, 433, 262, 400),
                            ("左下", 23, 11, 262, 402),
                            ("右下", 303, 11, 262, 402)
                };
            }
            else if (inputPath.Contains("711"))
            {
                return new (string name, double x, double y, double w, double h)[]
                {
                     // ("左上", x1, y1, x2, y2),
                            // [x1,y1] : pdf 左下方的起點
                            // [x2] : 由 x1 往右的距離
                            // [y2] : 由 x2 往上的距離                            
                            ("左上", 35, 464, 232, 346),
                            ("右上", 279, 464, 232, 346),
                            ("左下", 35, 107, 232, 346),
                            ("右下", 279, 107, 232, 346)
                };
            }
            else if (inputPath.Contains("全家"))
            {
                return new (string name, double x, double y, double w, double h)[]
                {
                 // ("左上", x1, y1, x2, y2),
                            // [x1,y1] : pdf 左下方的起點
                            // [x2] : 由 x1 往右的距離
                            // [y2] : 由 x2 往上的距離                            
                            ("左上", 67, 435, 226, 373),
                            ("右上", 303, 435, 226, 373),
                            ("左下", 67, 50, 226, 373),
                            ("右下", 303, 50, 226, 373)
                };
            }
            else
            {
                // 預設使用四等份分割
                return new (string name, double x, double y, double w, double h)[]
                {
                    ("左上", 0, halfHeight, halfWidth, halfHeight),
                    ("右上", halfWidth, halfHeight, halfWidth, halfHeight),
                    ("左下", 0, 0, halfWidth, halfHeight),
                    ("右下", halfWidth, 0, halfWidth, halfHeight)
                };
            }
        }









    }
}




