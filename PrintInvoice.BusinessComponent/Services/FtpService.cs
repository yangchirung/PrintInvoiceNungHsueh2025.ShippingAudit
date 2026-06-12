using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Renci.SshNet;
using Renci.SshNet.Common;
using PrintInvoice.Core;
using FluentFTP;
using System.Net.Security;
using System.Security.Authentication;

namespace PrintInvoice.BusinessComponent.Services
{
    public class FtpService
    {
        public FtpService()
        {
        }

        /// <summary>
        /// 上傳檔案到 SFTP 伺服器
        /// </summary>
        /// <param name="localFilePath">本地檔案路徑</param>
        /// <param name="srcFileName">來源檔案名稱</param>
        /// <param name="remoteFilePath">遠端檔案路徑</param>
        /// <returns>上傳是否成功</returns>
        public bool UploadFileToSftp(string localFilePath, string srcFileName, string remoteFilePath)
        {
            try
            {
                //SFtp Upload 開始
                var methods = new List<AuthenticationMethod>();
                //沒有啟用 public key
                methods.Add(new PasswordAuthenticationMethod(Setting.FtpAccount, Setting.FtpPawd));

                ConnectionInfo infoConnection = null;
                //沒有啟用 Proxy
                infoConnection = new ConnectionInfo(Setting.FtpIP,
                                                    2222,
                                                    Setting.FtpAccount,
                                                    methods.ToArray());

                using (var sftp = new SftpClient(infoConnection))
                {
                    //上傳檔案                
                    sftp.Connect();
                    sftp.ChangeDirectory(remoteFilePath); //更換工作資料夾                
                    var localFile = string.Format("{0}\\{1}", localFilePath, srcFileName);
                    string tmpName = Path.GetFileName(localFile) + ".tmp";
                    using (FileStream fs = new FileStream(localFile, FileMode.Open, FileAccess.Read))
                    {
                        sftp.BufferSize = 4 * 1024;
                        sftp.UploadFile(fs, tmpName);
                    }

                    //change name from .txt.tmp -> .txt
                    string changeName = tmpName.Replace(".tmp", "");
                    if (sftp.Exists($"/{remoteFilePath}/{tmpName}"))
                    {
                        sftp.RenameFile($"/{remoteFilePath}/{tmpName}", $"/{remoteFilePath}/{changeName}");
                    }

                    //SFtp Upload 結束
                    //避免檔案被咬住未完全釋放，導致檔案無法刪除或備份 ...
                    System.Threading.Thread.Sleep(1000);
                }

                return true;
            }
            catch (Exception ex)
            {
                //SFtp Upload 錯誤
                throw ex;
            }
        }

        /// <summary>
        /// 上傳檔案到 FTPS 伺服器（支援續傳功能）
        /// </summary>
        /// <param name="localFilePath">本地檔案路徑</param>
        /// <param name="srcFileName">來源檔案名稱</param>
        /// <param name="remoteFilePath">遠端檔案路徑</param>
        /// <returns>上傳是否成功</returns>
        public bool UploadFileToFtps(string localFilePath, string srcFileName, string remoteFilePath)
        {
            const int maxRetries = 3;
            const int retryDelayMs = 2000;
            Exception lastException = null;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    FtpClient ftp = null;

                    ftp = new FtpClient(Setting.FtpIP, Setting.FtpAccount, Setting.FtpPawd);
                    ftp.Port = 990;
                    ftp.Config.EncryptionMode = FtpEncryptionMode.Implicit;

                    // 增加和調整超時設定
                    ftp.Config.ConnectTimeout = 150000;    // 連線超時時間延長至 150 秒 (跟 FileZilla ConnectionTimeout 一致)
                    ftp.Config.ReadTimeout = 120000;       // 讀取超時時間延長至 120 秒
                    ftp.Config.DataConnectionConnectTimeout = 120000;  // 數據連接超時時間延長至 120 秒
                    ftp.Config.RetryAttempts = 3;         // 內部重試次數
                    ftp.Config.StaleDataCheck = false;     // 新增：禁用過期數據檢查以提高性能

                    ftp.ValidateCertificate += Ftp_ValidateCertificate;

                    string localFileFullPath = string.Format("{0}\\{1}", localFilePath, srcFileName);
                    string remoteFileFullPath = string.Format("/{0}/{1}.tmp", remoteFilePath, srcFileName).Replace(".txt", "");
                    string remoteReNameFileFullPath = remoteFileFullPath.Replace(".tmp", ".txt");

                    ftp.Config.SslProtocols = SslProtocols.None | SslProtocols.Tls12;
                    ftp.Connect();

                    // 檢查本地檔案是否存在
                    if (!File.Exists(localFileFullPath))
                    {
                        throw new FileNotFoundException($"本地檔案不存在: {localFileFullPath}");
                    }

                    // 使用 Resume 模式自動處理續傳功能
                    // Resume 模式行為：
                    // - 如果遠端檔案不存在，會進行全新上傳
                    // - 如果遠端檔案存在且小於本地檔案，會自動從斷點繼續上傳（續傳）
                    // - 如果遠端檔案存在且大於或等於本地檔案，會跳過上傳
                    ftp.UploadFile(localFileFullPath, remoteFileFullPath, FtpRemoteExists.Resume, true, FtpVerify.Retry);

                    //rename remote file
                    if (ftp.FileExists(remoteReNameFileFullPath))
                    {
                        ftp.DeleteFile(remoteReNameFileFullPath);
                    }
                    ftp.Rename(remoteFileFullPath, remoteReNameFileFullPath);

                    ftp.Disconnect();

                    // 如果成功，直接返回
                    return true;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    if (attempt < maxRetries)
                    {
                        // 如果還有重試次數，等待一段時間後重試
                        System.Threading.Thread.Sleep(retryDelayMs);
                        continue;
                    }
                }
            }

            // 如果所有重試都失敗，拋出最後一次的異常
            throw new Exception($"Upload failed after {maxRetries} attempts. Last error: {lastException.Message}", lastException);
        }

        /// <summary>
        /// FTPS 憑證驗證事件處理器
        /// </summary>
        /// <param name="control">FTP 控制項</param>
        /// <param name="e">憑證驗證事件參數</param>
        private static void Ftp_ValidateCertificate(FluentFTP.Client.BaseClient.BaseFtpClient control, FtpSslValidationEventArgs e)
        {
            //始終接受憑證
            e.Accept = true;
        }
    }
}
