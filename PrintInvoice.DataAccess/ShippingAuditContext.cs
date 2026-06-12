using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess.Models;
using System;
using System.Configuration;

namespace PrintInvoice.DataAccess
{
    public class ShippingAuditContext : DbContext, IDisposable
    {
        public DbSet<UserAccount> UserAccount { get; set; }
        public DbSet<InvoiceRange> InvoiceRange { get; set; }
        public DbSet<SysUtilitys> SysUtilitys { get; set; }
        public DbSet<OrderM> OrderM { get; set; }
        public DbSet<OrderDetail> OrderDetail { get; set; }
        public DbSet<Company> Company { get; set; }
        public DbSet<Machine> Machine { get; set; }
        public DbSet<WordTrack> WordTrack { get; set; }
        public DbSet<PickingErrorReason> PickingErrorReason { get; set; }
        public DbSet<PosInvoice> PosInvoice { get; set; }
        public DbSet<PosInvoiceDetail> PosInvoiceDetail { get; set; }
        public DbSet<SplitPdf> SplitPdf { get; set; }

        public ShippingAuditContext()
        {
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            var connectionString = BuildConnectionString();
            optionsBuilder.UseNpgsql(connectionString);
        }

        /// <summary>
        /// 建構資料庫連線字串
        /// </summary>
        /// <returns>完整的連線字串</returns>
        private string BuildConnectionString()
        {
            // 從設定檔讀取設定值
            var databaseHost = GetAppSetting("DatabaseHost", "localhost");
            var environments = GetAppSetting("Environments", "Test");
            
            // 根據環境決定資料庫名稱
            var databaseName = GetDatabaseNameByEnvironment(environments);
            
            // 寫死在程式內的認證資訊
            var username = "bankpro";
            var password = "bankpro@1234";
            
            // 建構連線字串，加入連線池管理和容錯設定
            var connectionString = $"Host={databaseHost};Database={databaseName};Username={username};Password={password};" +
                "Pooling=true;MinPoolSize=20;MaxPoolSize=100;ConnectionIdleLifetime=300;ConnectionPruningInterval=10;" +
                "Include Error Detail=true;CommandTimeout=30;Timeout=15;Keepalive=30;Tcp Keepalive=true;" +
                "Application Name=ShippingAudit;";
            
            return connectionString;
        }

        /// <summary>
        /// 根據環境設定取得資料庫名稱
        /// </summary>
        /// <param name="environment">環境設定</param>
        /// <returns>資料庫名稱</returns>
        private string GetDatabaseNameByEnvironment(string environment)
        {
            switch (environment?.ToLower())
            {
                case "test":
                    return "ShippingAudit_Test";
                case "production":
                    return "ShippingAudit";
                default:
                    return "ShippingAudit";
            }
        }

        /// <summary>
        /// 從設定檔讀取設定值
        /// </summary>
        /// <param name="key">設定鍵值</param>
        /// <param name="defaultValue">預設值</param>
        /// <returns>設定值</returns>
        private string GetAppSetting(string key, string defaultValue = "")
        {
            try
            {
                // 嘗試從 App.config 讀取設定
                var value = ConfigurationManager.AppSettings[key];
                return !string.IsNullOrEmpty(value) ? value : defaultValue;
            }
            catch
            {
                // 如果讀取失敗，返回預設值
                return defaultValue;
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }

        /// <summary>
        /// 關閉資料庫連線
        /// </summary>
        public void CloseConnection()
        {
            try
            {
                if (Database?.GetDbConnection()?.State == System.Data.ConnectionState.Open)
                {
                    Database.GetDbConnection().Close();
                }
                Database?.GetDbConnection()?.Dispose();
            }
            catch (Exception ex)
            {
                // 記錄錯誤但不拋出例外，避免影響程式執行
                System.Diagnostics.Debug.WriteLine($"關閉資料庫連線時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 釋放資源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 釋放資源的實作
        /// </summary>
        /// <param name="disposing">是否正在釋放</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    // 關閉資料庫連線
                    CloseConnection();
                    
                    // 釋放 DbContext 資源
                    base.Dispose();
                }
                catch (Exception ex)
                {
                    // 記錄錯誤但不拋出例外
                    System.Diagnostics.Debug.WriteLine($"釋放資源時發生錯誤: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 解構子，確保資源被釋放
        /// </summary>
        ~ShippingAuditContext()
        {
            Dispose(false);
        }
    }
} 