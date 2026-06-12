using System;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// WebService 配置設定
    /// </summary>
    public class WebServiceConfiguration
    {
        /// <summary>
        /// WebService 基礎 URL
        /// </summary>
        public string BaseUrl { get; set; } = "https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx";

        /// <summary>
        /// 服務名稱空間
        /// </summary>
        public string ServiceNamespace { get; set; } = "http://www.bpscm.com.tw/";

        /// <summary>
        /// 請求超時時間（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 300; // 5分鐘

        /// <summary>
        /// 最大重試次數
        /// </summary>
        public int MaxRetryCount { get; set; } = 3;

        /// <summary>
        /// 重試間隔（秒）
        /// </summary>
        public int RetryIntervalSeconds { get; set; } = 5;

        /// <summary>
        /// 是否啟用 SSL 驗證
        /// </summary>
        public bool EnableSslValidation { get; set; } = true;

        /// <summary>
        /// 使用者代理字串
        /// </summary>
        public string UserAgent { get; set; } = "PrintInvoice.BusinessComponent/1.0";

        /// <summary>
        /// 認證設定
        /// </summary>
        public WebServiceAuthentication Authentication { get; set; } = new WebServiceAuthentication();

        /// <summary>
        /// 代理伺服器設定
        /// </summary>
        public WebServiceProxy Proxy { get; set; } = new WebServiceProxy();
    }

    /// <summary>
    /// WebService 認證設定
    /// </summary>
    public class WebServiceAuthentication
    {
        /// <summary>
        /// 使用者名稱
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// 密碼
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 認證類型
        /// </summary>
        public AuthenticationType Type { get; set; } = AuthenticationType.None;

        /// <summary>
        /// API 金鑰
        /// </summary>
        public string ApiKey { get; set; }

        /// <summary>
        /// 是否啟用認證
        /// </summary>
        public bool IsEnabled => !string.IsNullOrEmpty(Username) || !string.IsNullOrEmpty(ApiKey);
    }

    /// <summary>
    /// 認證類型
    /// </summary>
    public enum AuthenticationType
    {
        /// <summary>
        /// 無認證
        /// </summary>
        None,

        /// <summary>
        /// 基本認證
        /// </summary>
        Basic,

        /// <summary>
        /// API 金鑰認證
        /// </summary>
        ApiKey,

        /// <summary>
        /// OAuth 認證
        /// </summary>
        OAuth
    }

    /// <summary>
    /// WebService 代理伺服器設定
    /// </summary>
    public class WebServiceProxy
    {
        /// <summary>
        /// 代理伺服器地址
        /// </summary>
        public string Address { get; set; }

        /// <summary>
        /// 代理伺服器埠號
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 代理伺服器使用者名稱
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// 代理伺服器密碼
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 是否啟用代理伺服器
        /// </summary>
        public bool IsEnabled => !string.IsNullOrEmpty(Address) && Port > 0;
    }
}
