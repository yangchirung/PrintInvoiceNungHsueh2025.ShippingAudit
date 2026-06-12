using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Xml.Linq;
using PrintInvoice.BusinessComponent;
using PrintInvoice.Core;
using PrintInvoiceNungHsueh.ShippingAudit.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            // Enable legacy timestamp behavior for Npgsql
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            
            // 初始化 Setting.Environment 从配置文件
            InitializeEnvironmentSetting();
        }

        /// <summary>
        /// 从配置文件初始化环境设置
        /// </summary>
        private void InitializeEnvironmentSetting()
        {
            try
            {
                var environmentValue = ConfigurationManager.AppSettings["Environments"];
                if (!string.IsNullOrEmpty(environmentValue))
                {
                    // 將字串轉為 Enums.Environments 列舉值，忽略大小寫
                    if (System.Enum.TryParse<Enums.Environments>(environmentValue, true, out var environment))
                    {
                        Setting.Environment = environment;
                    }
                    else
                    {
                        // 如果轉換失敗，使用預設值
                        Setting.Environment = Enums.Environments.Production;
                    }
                }
                else
                {
                    // 如果文件中沒有設定，使用預設值
                    Setting.Environment = Enums.Environments.Production;
                }

                //載入 SysUtility Data
                LoadSysUtilityData();
            }
            catch
            {
                // 如果讀取失敗，使用預設值
                Setting.Environment = Enums.Environments.Production;
            }
        }

        private async void Application_Startup(object sender, StartupEventArgs e)
        {
            #region ========== 蝦皮出貨通程式更版作業 ==========
            var basePath = AppDomain.CurrentDomain.BaseDirectory;
            var updateExePath = Path.Combine(basePath, "PrintInvoice.WpfDownload.exe");
            var flagFilePath = Path.Combine(basePath, "update_check.flag");

            // 檢查 PrintInvoice.WpfDownload.exe 是否存在
            if (File.Exists(updateExePath))
            {
                // 檢查是否有標記檔
                if (File.Exists(flagFilePath))
                {
                    try
                    {
                        // 讀取標記檔
                        var result = File.ReadAllText(flagFilePath).Trim();
                        File.Delete(flagFilePath); // 讀取後刪除標記檔

                        // 如果標記檔內容為 "1"，表示需要再次檢查更新
                        if (result == "1")
                        {
                            // 啟動更新程式
                            LaunchUpdateProgram(updateExePath, basePath);
                            return;
                        }
                        // 如果是 "0"，表示無需更新，繼續執行主程式
                    }
                    catch
                    {
                        // 讀取標記檔失敗，刪除標記檔並啟動更新程式
                        if (File.Exists(flagFilePath))
                        {
                            File.Delete(flagFilePath);
                        }
                        LaunchUpdateProgram(updateExePath, basePath);
                        return;
                    }
                }
                else
                {
                    // 沒有標記檔，首次啟動，執行更新檢查
                    LaunchUpdateProgram(updateExePath, basePath);
                    return;
                }
            }
            #endregion

            #region ========== 其他檔案更版作業 (跟蝦皮出貨通程式沒有關聯) ==========            
            _ = ExecuteSelfUpdateAsync();
            #endregion

            // 啟動登入視窗
            var loginWindow = new LoginWindow();
            loginWindow.ShowDialog();
        }

        /// <summary>
        /// 執行自動更新（其他檔案）
        /// </summary>
        private async Task ExecuteSelfUpdateAsync()
        {
            try
            {
                // 從 PrintInvoice.WpfDownload.dll.config 讀取更新伺服器 URL
                var updateServerUrl = GetServerUriFromWpfDownloadConfig();
                
                if (string.IsNullOrWhiteSpace(updateServerUrl))
                {
                    // 如果沒有設定更新伺服器，跳過更新
                    return;
                }

                var updateService = new SelfUpdateService(updateServerUrl);
                var result = await updateService.ExecuteUpdateAsync();

                // 如果更新失敗，可以選擇顯示錯誤訊息或記錄日誌
                if (!result.Success)
                {
                    // 可選：顯示錯誤訊息
                    // MessageBox.Show($"自動更新失敗：{result.Message}", "警告", 
                    //     MessageBoxButton.OK, MessageBoxImage.Warning);
                    
                    // 或者記錄到日誌
                    System.Diagnostics.Debug.WriteLine($"自動更新失敗：{result.Message}");
                }
            }
            catch (Exception ex)
            {
                // 更新失敗時靜默處理，不影響主程式啟動
                System.Diagnostics.Debug.WriteLine($"自動更新發生例外：{ex.Message}");
            }
        }

        /// <summary>
        /// 從 PrintInvoice.WpfDownload.dll.config 讀取 ServerUri
        /// </summary>
        private string? GetServerUriFromWpfDownloadConfig()
        {
            try
            {
                var basePath = AppDomain.CurrentDomain.BaseDirectory;
                var configPath = Path.Combine(basePath, "PrintInvoice.WpfDownload.dll.config");

                if (!File.Exists(configPath))
                {
                    return null;
                }

                // 使用 XDocument 讀取 XML 配置檔
                var doc = XDocument.Load(configPath);
                var serverUriElement = doc.Descendants("appSettings")
                    .Elements("add")
                    .FirstOrDefault(e => e.Attribute("key")?.Value == "ServerUri");

                return serverUriElement?.Attribute("value")?.Value;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"讀取 WpfDownload 配置檔失敗：{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 啟動更新程式
        /// </summary>
        private void LaunchUpdateProgram(string updateExePath, string basePath)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = updateExePath,
                    UseShellExecute = true,
                    WorkingDirectory = basePath
                });

                // 關閉本身程式
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                // 如果啟動更新程式失敗，顯示錯誤訊息後繼續執行主程式
                MessageBox.Show($"啟動更新程式時發生錯誤：{ex.Message}\n將繼續執行主程式。", 
                    "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                
                // 繼續執行主程式
                var loginWindow = new LoginWindow();
                loginWindow.ShowDialog();
            }
        }

        private void LoadSysUtilityData()
        {
            try
            {
                var utilities = SysUtilityService.GetFilePath("FilePath");
                if (utilities != null && utilities.Count() > 0)
                {
                    // 設定 Setting 類別的檔案路徑屬性
                    foreach (var utility in utilities)
                    {
                        switch (utility.ItemNo)
                        {
                            case "InvoiceNoFilePath":
                                Setting.InvoiceNoFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "InvoiceNoFileBackupPath":
                                Setting.InvoiceNoFileBackupPath = utility.Value1 ?? string.Empty;
                                break;
                            case "LogFilePath":
                                Setting.LogFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "SplitPdfFilePath":
                                Setting.SplitPdfFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "ErpFeedbackFilePath":
                                Setting.ErpFeedbackFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpFilePath":
                                Setting.FtpFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpFileBackupPath":
                                Setting.InvoiceNoFileBackupPath = utility.Value1 ?? string.Empty;
                                break;
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"載入系統參數時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
