using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using System.Net.Http;
using System.Text;
using System.Xml.Linq;
using System.Xml;
using System.Diagnostics;

namespace PrintInvoice.BusinessComponent.Services
{
    public class WordTrackService : IDisposable
    {
        private readonly ShippingAuditContext _context;
        private readonly HttpClient _httpClient;

        public WordTrackService(ShippingAuditContext context)
        {
            _context = context;
            _context.Database.EnsureCreated();
            _httpClient = new HttpClient();
        }

        /// <summary>
        /// 從外部 Web Service 取得年度字軌資料並新增到資料庫
        /// </summary>
        /// <param name="year">西元年份 (例如: 2025)</param>
        /// <param name="createdBy">建立者</param>
        /// <returns>新增的字軌資料數量</returns>
        public async Task<int> ImportWordTracksFromWebServiceAsync(string year, string createdBy = "System")
        {
            try
            {
                // 解析年份參數
                if (!int.TryParse(year, out int yearInt) || yearInt < 1900 || yearInt > 2100)
                {
                    throw new ArgumentException("年份參數格式錯誤，應為4位數字 (例如: 2025)");
                }

                int totalAddedCount = 0;

                // 使用固定的正確參數
                int invClass = 35;  // 發票類別
                string trackKind = "丁";  // 字軌種類

                Debug.WriteLine($"使用固定參數: InvClass={invClass}, TrackKind={trackKind}");

                // 取得該年度雙月份期別（2、4、6、8、10、12月）的年度字軌
                for (int month = 2; month <= 12; month += 2)
                {
                    try
                    {
                        Debug.WriteLine($"處理 {yearInt}年{month:00}月 的字軌資料...");
                        
                        // 呼叫外部 Web Service 取得該月份的字軌資料
                        var wordTracks = await GetWordTracksFromWebServiceAsync(yearInt, month, invClass, trackKind);

                        if (wordTracks != null && wordTracks.Any())
                        {
                            Debug.WriteLine($"成功取得 {wordTracks.Count} 筆字軌資料");
                            
                            // 新增到資料庫，避免重複
                            int monthAddedCount = 0;
                            foreach (var track in wordTracks)
                            {
                                if (await AddWordTrackIfNotExistsAsync(track, createdBy))
                                {
                                    monthAddedCount++;
                                }
                            }
                            totalAddedCount += monthAddedCount;
                            Debug.WriteLine($"新增了 {monthAddedCount} 筆新的字軌資料到資料庫");
                        }
                        else
                        {
                            Debug.WriteLine($"⚠ 無法取得 {yearInt}年{month:00}月 的字軌資料 (Web Service 沒有返回資料)");
                        }
                    }
                    catch (Exception monthEx)
                    {
                        // 記錄月份處理錯誤，但繼續處理其他月份
                        Debug.WriteLine($"✗ 處理 {yearInt}年{month:00}月 字軌資料時發生錯誤: {monthEx.Message}");
                        continue;
                    }
                }

                Debug.WriteLine($"總共新增了 {totalAddedCount} 筆字軌資料");
                return totalAddedCount;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"從 Web Service 匯入年度字軌資料失敗: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 呼叫外部 Web Service 取得字軌資料
        /// </summary>
        /// <param name="year">年度</param>
        /// <param name="month">月份</param>
        /// <param name="invClass">發票類別</param>
        /// <param name="trackKind">字軌種類</param>
        /// <returns>字軌資料列表</returns>
        private async Task<List<WordTrack>> GetWordTracksFromWebServiceAsync(int year, int month, int invClass, string trackKind)
        {
            try
            {
                var webServiceUrl = "https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx";
                var soapEnvelope = CreateGetYearInvoiceWordTrackSoapEnvelope(year, month, invClass, trackKind);

                // 記錄請求內容以便除錯
                Debug.WriteLine($"=== Web Service 請求資訊 ===");
                Debug.WriteLine($"URL: {webServiceUrl}");
                Debug.WriteLine($"參數: Year={year}, Month={month}, InvClass={invClass}, TrackKind={trackKind}");
                Debug.WriteLine($"SOAP Envelope:\n{soapEnvelope}");

                var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
                
                // 設定正確的 SOAP headers
                content.Headers.Add("SOAPAction", "http://tempuri.org/GetYearInvoiceWordTrack");
                // 不手動設定 Content-Type，讓 StringContent 自動處理

                // 設定 User-Agent 避免被阻擋
                _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

                Debug.WriteLine($"=== 發送請求 ===");
                var response = await _httpClient.PostAsync(webServiceUrl, content);
                
                Debug.WriteLine($"=== 回應狀態 ===");
                Debug.WriteLine($"Status Code: {response.StatusCode}");
                Debug.WriteLine($"Is Success: {response.IsSuccessStatusCode}");
                
                // 檢查回應狀態
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"錯誤回應內容: {errorContent}");
                    throw new InvalidOperationException($"Web Service 回應錯誤: {response.StatusCode} - {errorContent}");
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                
                // 記錄回應內容以便除錯
                Debug.WriteLine($"=== Web Service 回應內容 ===");
                Debug.WriteLine($"回應長度: {responseContent?.Length ?? 0}");
                Debug.WriteLine($"回應內容:\n{responseContent}");
                
                if (string.IsNullOrEmpty(responseContent))
                {
                    Debug.WriteLine("警告: 回應內容為空");
                    return new List<WordTrack>();
                }
                
                return ParseWordTracksFromSoapResponse(responseContent, year, month);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"=== 例外錯誤 ===");
                Debug.WriteLine($"錯誤類型: {ex.GetType().Name}");
                Debug.WriteLine($"錯誤訊息: {ex.Message}");
                throw new InvalidOperationException($"呼叫 Web Service 失敗: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 建立 GetYearInvoiceWordTrack 的 SOAP Envelope
        /// </summary>
        private string CreateGetYearInvoiceWordTrackSoapEnvelope(int year, int month, int invClass, string trackKind)
        {
            // 使用標準 SOAP 1.1 格式，確保與 Postman 一致
            var soapEnvelope = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns:xsd=""http://www.w3.org/2001/XMLSchema"">
  <soap:Body>
    <GetYearInvoiceWordTrack xmlns=""http://tempuri.org/"">
      <year>{year}</year>
      <month>{month}</month>
      <invClass>{invClass}</invClass>
      <trackKind>{trackKind}</trackKind>
    </GetYearInvoiceWordTrack>
  </soap:Body>
</soap:Envelope>";

            return soapEnvelope;
        }

        /// <summary>
        /// 解析 SOAP 回應中的字軌資料
        /// </summary>
        private List<WordTrack> ParseWordTracksFromSoapResponse(string soapResponse, int year, int month)
        {
            var wordTracks = new List<WordTrack>();

            try
            {
                var doc = XDocument.Parse(soapResponse);
                
                // 記錄解析的 XML 結構以便除錯
                Debug.WriteLine($"XML 根元素: {doc.Root?.Name}");
                Debug.WriteLine($"XML 子元素數量: {doc.Root?.Elements().Count()}");
                
                // 嘗試多種方式尋找字軌資料
                var trackElements = new List<XElement>();
                
                // 方法1: 直接尋找 YearInvoiceWordTrack 元素
                trackElements = doc.Descendants()
                    .Where(x => x.Name.LocalName == "YearInvoiceWordTrack")
                    .ToList();
                
                // 方法2: 如果方法1沒找到，嘗試尋找其他可能的元素名稱
                if (!trackElements.Any())
                {
                    trackElements = doc.Descendants()
                        .Where(x => x.Name.LocalName.Contains("WordTrack") || x.Name.LocalName.Contains("Track"))
                        .ToList();
                }
                
                // 方法3: 如果還是沒找到，嘗試尋找包含 Track 屬性的元素
                if (!trackElements.Any())
                {
                    trackElements = doc.Descendants()
                        .Where(x => x.Elements().Any(e => e.Name.LocalName.Contains("Track")))
                        .ToList();
                }
                
                Debug.WriteLine($"找到的字軌元素數量: {trackElements.Count}");
                
                foreach (var trackElement in trackElements)
                {
                    Debug.WriteLine($"處理元素: {trackElement.Name}");
                    
                    var track = new WordTrack
                    {
                        Year = year,
                        Month = ConvertMonthToRange(month),
                        Track = GetElementValue(trackElement, "Track"),
                        InvoiceClass = GetElementValue(trackElement, "InvoiceType"),
                        InvoiceTypeID = GetElementValue(trackElement, "InvoiceType"),
                        TrackKind = GetElementValue(trackElement, "TrackKind"),
                        CreatedBy = "System",
                        UpdatedBy = "System"
                    };
                    
                    Debug.WriteLine($"解析出的字軌: Track={track.Track}, TrackKind={track.TrackKind}, InvoiceClass={track.InvoiceClass}");

                    // 驗證必要欄位
                    if (!string.IsNullOrEmpty(track.Track) && !string.IsNullOrEmpty(track.TrackKind))
                    {
                        wordTracks.Add(track);
                    }
                }
                
                Debug.WriteLine($"成功解析的字軌數量: {wordTracks.Count}");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"解析 SOAP 回應失敗: {ex.Message}", ex);
            }

            return wordTracks;
        }

        /// <summary>
        /// 取得 XML 元素的值
        /// </summary>
        private string GetElementValue(XElement parent, string elementName)
        {
            var element = parent.Elements().FirstOrDefault(x => x.Name.LocalName == elementName);
            return element?.Value ?? string.Empty;
        }

        /// <summary>
        /// 將偶數月份轉換為月份範圍格式
        /// </summary>
        /// <param name="month">偶數月份 (2, 4, 6, 8, 10, 12)</param>
        /// <returns>月份範圍格式 (例如: "1-2", "3-4")</returns>
        private string ConvertMonthToRange(int month)
        {
            switch (month)
            {
                case 2: return "1-2";
                case 4: return "3-4";
                case 6: return "5-6";
                case 8: return "7-8";
                case 10: return "9-10";
                case 12: return "11-12";
                default:
                    throw new ArgumentException($"不支援的月份: {month}，只支援偶數月份 2, 4, 6, 8, 10, 12");
            }
        }

        /// <summary>
        /// 檢查字軌是否已存在，如果不存在則新增
        /// </summary>
        private async Task<bool> AddWordTrackIfNotExistsAsync(WordTrack newTrack, string createdBy)
        {
            try
            {
                // 檢查是否已存在相同的字軌資料
                var existingTrack = await _context.WordTrack
                    .FirstOrDefaultAsync(wt => 
                        wt.Year == newTrack.Year &&
                        wt.Month == newTrack.Month &&
                        wt.Track == newTrack.Track &&
                        wt.TrackKind == newTrack.TrackKind &&
                        wt.InvoiceClass == newTrack.InvoiceClass);

                if (existingTrack != null)
                {
                    return false; // 已存在，不需要新增
                }

                // 新增新的字軌資料
                newTrack.CreatedBy = createdBy;
                newTrack.CreatedTime = DateTime.Now;
                newTrack.UpdatedBy = createdBy;
                newTrack.UpdatedTime = DateTime.Now;

                _context.WordTrack.Add(newTrack);
                await _context.SaveChangesAsync();

                return true; // 新增成功
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"新增字軌資料失敗: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 根據年度和月份範圍取得字軌資料
        /// </summary>
        /// <param name="year">年度</param>
        /// <param name="monthRange">月份範圍 (例如: "1-2", "3-4")</param>
        /// <returns>字軌清單</returns>
        public async Task<List<WordTrack>> GetTracksByYearAndMonthAsync(int year, string monthRange)
        {
            try
            {
                using (var context = new ShippingAuditContext())
                {
                    // 先檢查資料庫連接
                    if (!context.Database.CanConnect())
                    {
                        throw new InvalidOperationException("無法連接到資料庫");
                    }

                    // 先取得所有 WordTrack 資料來檢查格式
                    var allTracks = await context.WordTrack.Take(10).ToListAsync();
                    var debugInfo = "資料庫中的前10筆 WordTrack 資料：\n";
                    foreach (var track in allTracks)
                    {
                        debugInfo += $"ID: {track.Id}, Year: {track.Year}, Month: '{track.Month}', Track: '{track.Track}', TrackKind: '{track.TrackKind}'\n";
                    }

                    // 檢查符合條件的資料
                    var matchingTracks = await context.WordTrack
                        .Where(wt => wt.TrackKind == "丁" && wt.Year == year && wt.Month == monthRange)
                        .ToListAsync();

                    if (!matchingTracks.Any())
                    {
                        // 分別檢查各個條件
                        var yearTracks = await context.WordTrack.Where(wt => wt.Year == year).CountAsync();
                        var trackKindTracks = await context.WordTrack.Where(wt => wt.TrackKind == "丁").CountAsync();
                        var monthTracks = await context.WordTrack.Where(wt => wt.Month == monthRange).CountAsync();
                        var yearAndTrackKindTracks = await context.WordTrack.Where(wt => wt.Year == year && wt.TrackKind == "丁").CountAsync();

                        debugInfo += $"\n查詢條件: Year={year}, Month='{monthRange}', TrackKind='丁'\n";
                        debugInfo += $"統計資訊:\n";
                        debugInfo += $"  年度 {year} 的記錄數: {yearTracks}\n";
                        debugInfo += $"  TrackKind='丁' 的記錄數: {trackKindTracks}\n";
                        debugInfo += $"  Month='{monthRange}' 的記錄數: {monthTracks}\n";
                        debugInfo += $"  年度 {year} 且 TrackKind='丁' 的記錄數: {yearAndTrackKindTracks}\n";

                        // 檢查所有 TrackKind='丁' 的資料
                        var allTrackKindTracks = await context.WordTrack
                            .Where(wt => wt.TrackKind == "丁")
                            .Take(10)
                            .ToListAsync();

                        debugInfo += $"\n前10筆 TrackKind='丁' 的資料:\n";
                        foreach (var track in allTrackKindTracks)
                        {
                            debugInfo += $"  ID: {track.Id}, Year: {track.Year}, Month: '{track.Month}', Track: '{track.Track}'\n";
                        }

                        throw new InvalidOperationException($"未找到符合條件的字軌資料。\n{debugInfo}");
                    }

                    return matchingTracks;
                }
            }
            catch (Exception ex)
            {
                // 記錄詳細的錯誤資訊
                var errorMessage = $"取得字軌資料時發生錯誤: {ex.Message}";
                if (ex.InnerException != null)
                {
                    errorMessage += $"\n內部錯誤: {ex.InnerException.Message}";
                }
                
                throw new InvalidOperationException(errorMessage, ex);
            }
        }

        /// <summary>
        /// 根據ID查詢字軌資料
        /// </summary>
        /// <param name="id">字軌ID</param>
        /// <returns>字軌資料</returns>
        public async Task<WordTrack> GetByIdAsync(int id)
        {
            return await _context.WordTrack.FindAsync(id);
        }

        /// <summary>
        /// 新增字軌資料
        /// </summary>
        /// <param name="wordTrack">字軌資料</param>
        /// <returns>新增的字軌資料</returns>
        public async Task<WordTrack> CreateAsync(WordTrack wordTrack)
        {
            wordTrack.CreatedTime = DateTime.Now;
            wordTrack.UpdatedTime = DateTime.Now;

            _context.WordTrack.Add(wordTrack);
            await _context.SaveChangesAsync();

            return wordTrack;
        }

        /// <summary>
        /// 更新字軌資料
        /// </summary>
        /// <param name="wordTrack">字軌資料</param>
        /// <returns>更新的字軌資料</returns>
        public async Task<WordTrack> UpdateAsync(WordTrack wordTrack)
        {
            var existingTrack = await _context.WordTrack.FindAsync(wordTrack.Id);
            if (existingTrack == null)
            {
                throw new KeyNotFoundException($"找不到ID為 {wordTrack.Id} 的字軌資料");
            }

            existingTrack.Year = wordTrack.Year;
            existingTrack.Month = wordTrack.Month;
            existingTrack.Track = wordTrack.Track;
            existingTrack.InvoiceClass = wordTrack.InvoiceClass;
            existingTrack.InvoiceTypeID = wordTrack.InvoiceTypeID;
            existingTrack.TrackKind = wordTrack.TrackKind;
            existingTrack.UpdatedBy = wordTrack.UpdatedBy;
            existingTrack.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();

            return existingTrack;
        }

        /// <summary>
        /// 釋放資源
        /// </summary>
        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}
