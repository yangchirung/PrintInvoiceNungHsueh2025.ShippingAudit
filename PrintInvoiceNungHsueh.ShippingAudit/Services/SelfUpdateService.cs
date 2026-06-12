using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml.Serialization;
using PrintInvoiceNungHsueh.ShippingAudit.Models;

namespace PrintInvoiceNungHsueh.ShippingAudit.Services
{
    /// <summary>
    /// 自動更新服務
    /// </summary>
    public class SelfUpdateService
    {
        private readonly string _baseDirectory;
        private readonly string _tmpDownloadDirectory;
        private readonly string _updateServerUrl;

        public SelfUpdateService(string updateServerUrl)
        {
            _baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            _tmpDownloadDirectory = Path.Combine(_baseDirectory, "tmpDownload");
            _updateServerUrl = updateServerUrl.TrimEnd('/');
        }

        /// <summary>
        /// 執行自動更新檢查與下載
        /// </summary>
        public async Task<(bool Success, string Message)> ExecuteUpdateAsync()
        {
            try
            {
                // 確保 tmpDownload 目錄存在
                if (!Directory.Exists(_tmpDownloadDirectory))
                {
                    Directory.CreateDirectory(_tmpDownloadDirectory);
                }

                // 1. 下載 SelfUpdateList.xml 到 tmpDownload 目錄
                var tmpXmlPath = Path.Combine(_tmpDownloadDirectory, "SelfUpdateList.xml");
                var downloadXmlResult = await DownloadFileAsync("SelfUpdateList.xml", tmpXmlPath);
                if (!downloadXmlResult.Success)
                {
                    return (false, $"下載 SelfUpdateList.xml 失敗：{downloadXmlResult.Message}");
                }

                // 2. 讀取新的 XML 配置
                var newConfig = LoadXmlConfig(tmpXmlPath);
                if (newConfig == null)
                {
                    return (false, "解析 SelfUpdateList.xml 失敗");
                }

                // 3. 檢查本地是否已有 SelfUpdateList.xml
                var localXmlPath = Path.Combine(_baseDirectory, "SelfUpdateList.xml");
                bool needUpdate = false;
                List<SelfUpdateFile> filesToDownload = new();

                if (!File.Exists(localXmlPath))
                {
                    // 3.1 本地沒有 XML，直接複製並下載所有檔案
                    File.Copy(tmpXmlPath, localXmlPath, true);
                    needUpdate = true;
                    filesToDownload = newConfig.Files.Where(f => f.Download == "1").ToList();
                }
                else
                {
                    // 3.2 本地有 XML，比較版本號
                    var tmpXmlPathRenamed = Path.Combine(_baseDirectory, "tmpSelfUpdateList.xml");
                    File.Copy(tmpXmlPath, tmpXmlPathRenamed, true);

                    var localConfig = LoadXmlConfig(localXmlPath);
                    var tmpConfig = LoadXmlConfig(tmpXmlPathRenamed);

                    if (localConfig != null && tmpConfig != null && 
                        localConfig.Version != tmpConfig.Version)
                    {
                        // 版本不同，需要更新
                        needUpdate = true;
                        filesToDownload = tmpConfig.Files.Where(f => f.Download == "1").ToList();
                        
                        // 更新本地 XML
                        File.Copy(tmpXmlPath, localXmlPath, true);
                    }

                    // 刪除臨時 XML
                    if (File.Exists(tmpXmlPathRenamed))
                    {
                        File.Delete(tmpXmlPathRenamed);
                    }
                }

                // 4. 如果需要更新，下載檔案
                if (needUpdate && filesToDownload.Count > 0)
                {
                    var downloadResult = await DownloadFilesAsync(filesToDownload);
                    if (!downloadResult.Success)
                    {
                        return downloadResult;
                    }

                    // 5. 複製檔案到目標目錄
                    var copyResult = CopyFilesToBaseDirectory(filesToDownload);
                    if (!copyResult.Success)
                    {
                        return copyResult;
                    }

                    return (true, $"成功更新 {filesToDownload.Count} 個檔案");
                }

                return (true, "已是最新版本，無需更新");
            }
            catch (Exception ex)
            {
                return (false, $"更新過程發生錯誤：{ex.Message}");
            }
            finally
            {
                // 清理 tmpDownload 目錄
                CleanupTmpDirectory();
            }
        }

        /// <summary>
        /// 下載單一檔案
        /// </summary>
        private async Task<(bool Success, string Message)> DownloadFileAsync(string fileName, string savePath)
        {
            try
            {
                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromMinutes(5);

                var downloadUrl = $"{_updateServerUrl}/{fileName}";
                var response = await httpClient.GetAsync(downloadUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"HTTP {response.StatusCode}");
                }

                var fileBytes = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(savePath, fileBytes);

                return (true, "下載成功");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// 下載所有需要更新的檔案
        /// </summary>
        private async Task<(bool Success, string Message)> DownloadFilesAsync(List<SelfUpdateFile> files)
        {
            foreach (var file in files)
            {
                var tmpFilePath = Path.Combine(_tmpDownloadDirectory, file.FileName);
                var result = await DownloadFileAsync(file.FileName, tmpFilePath);

                if (!result.Success)
                {
                    return (false, $"下載 {file.FileName} 失敗：{result.Message}");
                }
            }

            return (true, "所有檔案下載成功");
        }

        /// <summary>
        /// 複製檔案到基礎目錄
        /// </summary>
        private (bool Success, string Message) CopyFilesToBaseDirectory(List<SelfUpdateFile> files)
        {
            try
            {
                foreach (var file in files)
                {
                    var sourceFile = Path.Combine(_tmpDownloadDirectory, file.FileName);
                    
                    // 判斷是否需要重新命名
                    var targetFileName = string.IsNullOrWhiteSpace(file.ReName) 
                        ? file.FileName 
                        : file.ReName;
                    
                    var targetFile = Path.Combine(_baseDirectory, targetFileName);

                    // 如果目標檔案存在，先刪除
                    if (File.Exists(targetFile))
                    {
                        File.Delete(targetFile);
                    }

                    // 複製檔案
                    File.Copy(sourceFile, targetFile, true);
                }

                return (true, "檔案複製成功");
            }
            catch (Exception ex)
            {
                return (false, $"複製檔案時發生錯誤：{ex.Message}");
            }
        }

        /// <summary>
        /// 載入 XML 配置檔
        /// </summary>
        private SelfUpdateConfig? LoadXmlConfig(string xmlPath)
        {
            try
            {
                var serializer = new XmlSerializer(typeof(SelfUpdateConfig));
                using var reader = new StreamReader(xmlPath);
                return serializer.Deserialize(reader) as SelfUpdateConfig;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 清理臨時下載目錄
        /// </summary>
        private void CleanupTmpDirectory()
        {
            try
            {
                if (Directory.Exists(_tmpDownloadDirectory))
                {
                    Directory.Delete(_tmpDownloadDirectory, true);
                }
            }
            catch
            {
                // 清理失敗時靜默處理
            }
        }
    }
}