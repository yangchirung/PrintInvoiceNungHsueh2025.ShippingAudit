using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.Core
{
    /// <summary>
    /// 日誌級別枚舉
    /// </summary>
    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error,
        Fatal
    }

    /// <summary>
    /// 統一的日誌服務類
    /// </summary>
    public class LogService
    {
        private static readonly object _lockObject = new object();
        private static LogService _instance;
        
        /// <summary>
        /// 單例實例
        /// </summary>
        public static LogService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lockObject)
                    {
                        if (_instance == null)
                        {
                            _instance = new LogService();
                        }
                    }
                }
                return _instance;
            }
        }

        private LogService()
        {
            // 確保日誌目錄存在
            EnsureLogDirectoryExists();
        }

        /// <summary>
        /// 記錄日誌
        /// </summary>
        /// <param name="componentName">組件名稱</param>
        /// <param name="level">日誌級別</param>
        /// <param name="message">日誌訊息</param>
        /// <param name="exception">例外物件（可選）</param>
        public void Log(string componentName, LogLevel level, string message, Exception exception = null)
        {
            try
            {
                var logEntry = CreateLogEntry(componentName, level, message, exception);
                var logFilePath = GetLogFilePath(componentName);
                
                // 使用非同步寫入，避免阻塞UI
                Task.Run(() => WriteLogToFile(logFilePath, logEntry));
            }
            catch (Exception ex)
            {
                // 如果日誌記錄失敗，至少輸出到控制台
                Console.WriteLine($"日誌記錄失敗: {ex.Message}");
            }
        }

        /// <summary>
        /// 記錄除錯日誌
        /// </summary>
        public void LogDebug(string componentName, string message)
        {
            Log(componentName, LogLevel.Debug, message);
        }

        /// <summary>
        /// 記錄資訊日誌
        /// </summary>
        public void LogInfo(string componentName, string message)
        {
            Log(componentName, LogLevel.Info, message);
        }

        /// <summary>
        /// 記錄警告日誌
        /// </summary>
        public void LogWarning(string componentName, string message)
        {
            Log(componentName, LogLevel.Warning, message);
        }

        /// <summary>
        /// 記錄錯誤日誌
        /// </summary>
        public void LogError(string componentName, string message, Exception exception = null)
        {
            Log(componentName, LogLevel.Error, message, exception);
        }

        /// <summary>
        /// 記錄嚴重錯誤日誌
        /// </summary>
        public void LogFatal(string componentName, string message, Exception exception = null)
        {
            Log(componentName, LogLevel.Fatal, message, exception);
        }

        /// <summary>
        /// 創建日誌條目
        /// </summary>
        private string CreateLogEntry(string componentName, LogLevel level, string message, Exception exception)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var userInfo = GetUserInfo();
            var levelStr = level.ToString().ToUpper();
            
            var logEntry = new StringBuilder();
            logEntry.AppendLine($"[{timestamp}] [{levelStr}] [{componentName}] {userInfo} {message}");
            
            if (exception != null)
            {
                logEntry.AppendLine($"例外詳情: {exception.Message}");
                logEntry.AppendLine($"堆疊追蹤: {exception.StackTrace}");
            }
            
            return logEntry.ToString();
        }

        /// <summary>
        /// 獲取使用者資訊
        /// </summary>
        private string GetUserInfo()
        {
            try
            {
                if (!string.IsNullOrEmpty(Setting.Account))
                {
                    return $"[使用者: {Setting.Account}({Setting.AccountName})]";
                }
            }
            catch
            {
                // 忽略獲取使用者資訊的錯誤
            }
            
            return "[使用者: 未登入]";
        }

        /// <summary>
        /// 獲取日誌檔案路徑 - 統一日誌格式
        /// </summary>
        private string GetLogFilePath(string componentName)
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            var fileName = $"{today}Logger.txt";
            
            // 使用 Setting.LogFilePath 作為基礎路徑
            var logDirectory = string.IsNullOrEmpty(Setting.LogFilePath) 
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs") 
                : Setting.LogFilePath;
                
            return Path.Combine(logDirectory, fileName);
        }

        /// <summary>
        /// 寫入日誌到檔案
        /// </summary>
        private void WriteLogToFile(string filePath, string logEntry)
        {
            try
            {
                lock (_lockObject)
                {
                    File.AppendAllText(filePath, logEntry, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"寫入日誌檔案失敗: {ex.Message}");
            }
        }

        /// <summary>
        /// 確保日誌目錄存在
        /// </summary>
        private void EnsureLogDirectoryExists()
        {
            try
            {
                var logDirectory = string.IsNullOrEmpty(Setting.LogFilePath) 
                    ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs") 
                    : Setting.LogFilePath;
                    
                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"創建日誌目錄失敗: {ex.Message}");
            }
        }

        /// <summary>
        /// 清理舊的日誌檔案（保留指定天數）
        /// </summary>
        /// <param name="retentionDays">保留天數，預設30天</param>
        public void CleanupOldLogs(int retentionDays = 30)
        {
            try
            {
                var logDirectory = string.IsNullOrEmpty(Setting.LogFilePath) 
                    ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs") 
                    : Setting.LogFilePath;
                    
                if (!Directory.Exists(logDirectory))
                    return;

                var cutoffDate = DateTime.Now.AddDays(-retentionDays);
                // 統一日誌檔案格式：yyyyMMddLogger.txt
                var logFiles = Directory.GetFiles(logDirectory, "*Logger.txt");

                foreach (var file in logFiles)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        File.Delete(file);
                        LogInfo("LogService", $"已刪除舊日誌檔案: {Path.GetFileName(file)}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("LogService", "清理舊日誌檔案時發生錯誤", ex);
            }
        }
    }
}
