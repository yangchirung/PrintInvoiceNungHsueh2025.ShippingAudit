using System.Windows;
using PrintInvoice.BusinessComponent.Services;
using System.Windows.Input;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent;
using PrintInvoiceNungHsueh.ShippingAudit.Services;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            this.Loaded += LoginWindow_Loaded;
        }

        private void LoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LogService.Instance.LogInfo("Login", "登入功能 頁面開啟");
            
            // 初始化環境顯示
            InitializeEnvironmentDisplay();
            
            txtAccount.Focus();
            txtAccount.KeyDown += TextBox_KeyDown;
            txtPassword.KeyDown += TextBox_KeyDown;
            //txtAccount.Text = "super";
            //txtPassword.Password = "super@1234";
        }

        private void InitializeEnvironmentDisplay()
        {
            // 根據環境設置顯示浮水印
            if (Setting.Environment == Environments.Test)
            {
                // 顯示測試環境浮水印
                TestEnvironmentWatermarkBorder.Visibility = Visibility.Visible;
            }
            else
            {
                // 隱藏測試環境浮水印
                TestEnvironmentWatermarkBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string username = txtAccount.Text;
                string password = txtPassword.Password;

                if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
                {
                    btnLogin_Click(sender, e);
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtAccount.Text;
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                LogService.Instance.LogError("Login", $"帳號 ({username})、密碼 輸入錯誤");
                MessageBox.Show("請輸入帳號和密碼", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 顯示全域載入動畫
            try
            {
                LoadingService.ShowGlobalLoading("登入中...");
            }
            catch (Exception ex)
            {
                // 顯示全域載入動畫時發生錯誤的處理
            }

            // 測試轉圈圈效果 - 等待 2 秒
            await Task.Delay(1000);//jacktest

            try
            {               
                var userAccountService = new UserAccountService();

                // 使用新的密碼驗證方法
                bool isValid = await userAccountService.ValidateUserCredentialsAsync(username, password);

                if (!isValid)
                {
                    throw new Exception($"帳號 ({username})、密碼 輸入錯誤");
                }

                // 取得使用者資訊
                var user = await userAccountService.GetUserAccountByAccountAsync(username);
                if (user == null)
                {
                    throw new Exception($"帳號 ({username})、密碼 輸入錯誤");
                }

                // 設定 Setting 的 Account 和 AccountName
                Setting.Account = user.Account;
                Setting.AccountName = user.AccountName;

                // 儲存當前使用者資訊
                CurrentUser.SetUserInfo(user);

                //載入 SysUtility Data
                LoadSysUtilityData();

                // 檢查並建立必要的資料夾目錄
                EnsureDirectoriesExist();

                // 設定 SplitPdf 共用資料夾
                SetSplitPdfSharedFolder();

                LogService.Instance.LogInfo("Login", $"帳號 {username} 登入成功");

                // 登入成功，開啟主視窗
                var mainWindow = new MainWindow();
                mainWindow.Show();
                Application.Current.MainWindow = mainWindow; // 設定主視窗

                this.Close(); // 關閉登入視窗
            }
            catch (System.Exception ex)
            {
                LogService.Instance.LogError("Login", $"登入時發生錯誤 : {ex.Message}");
                MessageBox.Show($"登入時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
            }
        }

        /// <summary>
        /// 檢查並建立必要的資料夾目錄
        /// </summary>
        private void EnsureDirectoriesExist()
        {
            try
            {
                // 檢查並建立 InvoiceNoFile 目錄
                if (!string.IsNullOrEmpty(Setting.InvoiceNoFilePath))
                {
                    if (!System.IO.Directory.Exists(Setting.InvoiceNoFilePath))
                    {
                        System.IO.Directory.CreateDirectory(Setting.InvoiceNoFilePath);
                    }
                }

                // 檢查並建立 LogFilePath 目錄
                if (!string.IsNullOrEmpty(Setting.LogFilePath))
                {
                    if (!System.IO.Directory.Exists(Setting.LogFilePath))
                    {
                        System.IO.Directory.CreateDirectory(Setting.LogFilePath);
                    }
                }

                // 檢查並建立 SplitPdfFilePath 目錄
                if (!string.IsNullOrEmpty(Setting.SplitPdfFilePath))
                {
                    if (!System.IO.Directory.Exists(Setting.SplitPdfFilePath))
                    {
                        System.IO.Directory.CreateDirectory(Setting.SplitPdfFilePath);
                    }
                }

                // 檢查並建立 ErpFeedbackFilePath 目錄
                if (!string.IsNullOrEmpty(Setting.ErpFeedbackFilePath))
                {
                    if (!System.IO.Directory.Exists(Setting.ErpFeedbackFilePath))
                    {
                        System.IO.Directory.CreateDirectory(Setting.ErpFeedbackFilePath);
                    }
                }

                // 檢查並建立 FtpFilePath 目錄
                if (!string.IsNullOrEmpty(Setting.FtpFilePath))
                {
                    if (!System.IO.Directory.Exists(Setting.FtpFilePath))
                    {
                        System.IO.Directory.CreateDirectory(Setting.FtpFilePath);
                    }
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"建立資料夾目錄時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// 載入 SysUtility Data
        /// </summary>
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
                            case "InvoiceNoFile":
                                Setting.InvoiceNoFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "LogFile":
                                Setting.LogFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "SplitPdfFile":
                                Setting.SplitPdfFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "ErpFeedbackFile":
                                Setting.ErpFeedbackFilePath = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpFile":
                                Setting.FtpFilePath = utility.Value1 ?? string.Empty;
                                break;
                        }
                    }
                }                

                utilities = SysUtilityService.GetFilePath("FtpInfo");
                if (utilities != null && utilities.Count() > 0)
                {
                    // 設定 Setting 類別的 Ftp 屬性
                    foreach (var utility in utilities)
                    {
                        switch (utility.ItemNo)
                        {
                            case "FtpType":
                                Setting.FtpType = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpIP":
                                Setting.FtpIP = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpAccount":
                                Setting.FtpAccount = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpPawd":
                                Setting.FtpPawd = utility.Value1 ?? string.Empty;
                                break;
                            case "FtpRemotePath":
                                Setting.FtpRemotePath = utility.Value1 ?? "/";
                                break;
                        }
                    }
                }

                utilities = SysUtilityService.GetFilePath("OcrInfo");
                if (utilities != null && utilities.Count() > 0)
                {
                    foreach (var utility in utilities)
                    {
                        switch (utility.ItemNo)
                        {
                            case "OcrExecTimeOut":
                                Setting.OcrExecTimeOut = int.TryParse(utilities.FirstOrDefault().Value1, out int timeout) ? timeout : 60000;
                                break;
                            case "PaddleEnvPath":
                                Setting.PaddleEnvPath = utility.Value1 ?? string.Empty;
                                break;
                        }
                    }
                }

                utilities = SysUtilityService.GetFilePath("DeleteEmptyPdf");
                if (utilities != null && utilities.Count() > 0)
                {
                    foreach (var utility in utilities)
                    {
                        switch (utility.ItemNo)
                        {
                            case "ExtractOrderNoByPdf":
                                Setting.ExtractOrderNoByPdf = utility.Value1 ?? "N";
                                break;
                            case "ExtractOrderNoByOcr":
                                Setting.ExtractOrderNoByOcr = utility.Value1 ?? "N";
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

        private void SetSplitPdfSharedFolder()
        {
            try
            {
                var utilities = SysUtilityService.GetFilePath("FilePath");
                if (utilities != null && utilities.Count() > 0)
                {
                    // 尋找 SplitPdfFile 相關的 utility
                    var splitPdfUtility = utilities.FirstOrDefault(u => u.ItemNo == "SplitPdfFilePath");
                    
                    if (splitPdfUtility != null && !string.IsNullOrEmpty(splitPdfUtility.Value2))
                    {
                        // value1 是目錄路徑，value2 是 sharedfolder name
                        string directoryPath = splitPdfUtility.Value1 ?? string.Empty;
                        string sharedFolderName = splitPdfUtility.Value2;
                        
                        // 判斷 config.DatabaseHost 的 IP 是否等於本機電腦 IP
                        string databaseHost = System.Configuration.ConfigurationManager.AppSettings["DatabaseHost"];
                        string localMachineIP = GetLocalMachineIP();
                        
                        if (!string.IsNullOrEmpty(databaseHost) && !string.IsNullOrEmpty(localMachineIP) && 
                            databaseHost.Equals(localMachineIP, StringComparison.OrdinalIgnoreCase))
                        {
                            // IP 相同，建立共用資料夾
                            if (!string.IsNullOrEmpty(directoryPath) && !string.IsNullOrEmpty(sharedFolderName))
                            {
                                // 確保目錄存在
                                if (!System.IO.Directory.Exists(directoryPath))
                                {
                                    System.IO.Directory.CreateDirectory(directoryPath);
                                }
                                
                                // 建立共用資料夾
                                CreateSharedFolder(directoryPath, sharedFolderName);
                            }
                        }
                        // IP 不相同則不需要建立共用資料夾
                        //SplitPdfSharedFolder => \\xxx.xxx.xxx.xxx\\SplitPdfSharedFolder
                        Setting.SplitPdfSharedFolder = "\\" + databaseHost + "\\" + sharedFolderName + "\\";
                    }
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"建立共用資料夾時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// 取得本機電腦的 IP 地址
        /// </summary>
        /// <returns>本機 IP 地址</returns>
        private string GetLocalMachineIP()
        {
            try
            {
                using (var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, 
                    System.Net.Sockets.SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 65530);
                    var endPoint = socket.LocalEndPoint as System.Net.IPEndPoint;
                    return endPoint?.Address.ToString() ?? string.Empty;
                }
            }
            catch
            {
                try
                {
                    // 備用方案：使用 Dns.GetHostEntry
                    var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                    var ipAddress = host.AddressList
                        .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    return ipAddress?.ToString() ?? string.Empty;
                }
                catch
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// 建立 Windows 共用資料夾
        /// </summary>
        /// <param name="directoryPath">目錄路徑</param>
        /// <param name="shareName">共用名稱</param>
        private void CreateSharedFolder(string directoryPath, string shareName)
        {
            try
            {
                // 確保路徑格式正確（使用絕對路徑，並移除末尾斜線）
                string fullPath = System.IO.Path.GetFullPath(directoryPath).TrimEnd('\\', '/');
                
                // 檢查目錄是否存在
                if (!System.IO.Directory.Exists(fullPath))
                {
                    throw new Exception($"目錄不存在：{fullPath}");
                }
                
                // 檢查共用是否已經存在
                if (IsSharedFolderExists(shareName))
                {
                    // 如果共用已經存在，則不刪除，也不新增共用資料夾
                    return;
                }
                
                // 使用 net share 命令建立共用資料夾（需要管理員權限）
                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "net",
                    Arguments = $"share {shareName}={fullPath} /GRANT:Everyone,FULL",
                    UseShellExecute = true,
                    Verb = "runas", // 要求管理員權限
                    CreateNoWindow = false
                };

                using (var process = System.Diagnostics.Process.Start(processInfo))
                {
                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        throw new Exception($"建立共用資料夾失敗：\n退出代碼：{process.ExitCode}\n命令：net share {shareName}={fullPath} /GRANT:Everyone,FULL\n\n請確認程式以管理員權限執行，或手動建立共用資料夾。");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"建立共用資料夾時發生錯誤：{ex.Message}");
            }
        }

        /// <summary>
        /// 檢查共用資料夾是否已經存在
        /// </summary>
        /// <param name="shareName">共用名稱</param>
        /// <returns>如果共用存在則返回 true，否則返回 false</returns>
        private bool IsSharedFolderExists(string shareName)
        {
            try
            {
                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "net",
                    Arguments = "share",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = System.Diagnostics.Process.Start(processInfo))
                {
                    process.WaitForExit();
                    string output = process.StandardOutput.ReadToEnd();
                    
                    // 檢查輸出中是否包含指定的共用名稱
                    return output.Contains(shareName);
                }
            }
            catch
            {
                // 如果檢查失敗，假設共用不存在，繼續建立
                return false;
            }
        }
    }
} 