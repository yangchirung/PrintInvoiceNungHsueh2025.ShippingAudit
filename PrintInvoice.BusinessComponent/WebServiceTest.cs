using System;
using System.Threading.Tasks;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;

namespace PrintInvoice.BusinessComponent
{
    /// <summary>
    /// WebService 測試程式
    /// </summary>
    public class WebServiceTest
    {
        /// <summary>
        /// 測試基本功能
        /// </summary>
        public static async Task TestBasicFunctionality()
        {
            LogService.Instance.LogInfo("WebServiceTest", "開始測試 WebService 基本功能...");

            try
            {
                // 創建 WebService 實例
                using var webService = new InvoiceWebService();

                // 測試查詢發票
                LogService.Instance.LogInfo("WebServiceTest", "測試查詢發票...");
                var result = await webService.QueryInvoiceAsync("12345678");
                LogService.Instance.LogInfo("WebServiceTest", $"查詢結果: {result.Message}");

                // 測試查詢公司發票
                LogService.Instance.LogInfo("WebServiceTest", "測試查詢公司發票...");
                var startDate = DateTime.Today.AddDays(-30);
                var endDate = DateTime.Today;
                var companyResult = await webService.QueryCompanyInvoicesAsync("TEST001", startDate, endDate);
                LogService.Instance.LogInfo("WebServiceTest", $"公司查詢結果: {companyResult.Message}");

                // 測試驗證發票
                LogService.Instance.LogInfo("WebServiceTest", "測試驗證發票...");
                var validateResult = await webService.ValidateInvoiceAsync("87654321");
                LogService.Instance.LogInfo("WebServiceTest", $"驗證結果: {validateResult.Message}");

                // 測試取得統計資料
                LogService.Instance.LogInfo("WebServiceTest", "測試取得統計資料...");
                var statsResult = await webService.GetInvoiceStatisticsAsync("TEST001", DateTime.Now.Year, DateTime.Now.Month);
                LogService.Instance.LogInfo("WebServiceTest", $"統計資料結果: {statsResult.Message}");

                LogService.Instance.LogInfo("WebServiceTest", "所有測試完成！");
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("WebServiceTest", $"測試過程中發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 測試自定義配置
        /// </summary>
        public static async Task TestCustomConfiguration()
        {
            LogService.Instance.LogInfo("WebServiceTest", "開始測試自定義配置...");

            try
            {
                // 創建自定義配置
                var config = new WebServiceConfiguration
                {
                    TimeoutSeconds = 60, // 1分鐘超時
                    MaxRetryCount = 2,    // 最大重試2次
                    RetryIntervalSeconds = 3, // 重試間隔3秒
                    EnableSslValidation = true
                };

                using var webService = new InvoiceWebService(config);

                // 測試自定義 SOAP 請求
                LogService.Instance.LogInfo("WebServiceTest", "測試自定義 SOAP 請求...");
                var customParams = new
                {
                    TestParam = "TestValue",
                    TestDate = DateTime.Now.ToString("yyyy-MM-dd")
                };

                var response = await webService.SendCustomRequestAsync("TestMethod", customParams);
                LogService.Instance.LogInfo("WebServiceTest", $"自定義請求回應: {response}");

                LogService.Instance.LogInfo("WebServiceTest", "自定義配置測試完成！");
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("WebServiceTest", $"自定義配置測試過程中發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 測試認證功能
        /// </summary>
        public static async Task TestAuthentication()
        {
            LogService.Instance.LogInfo("WebServiceTest", "開始測試認證功能...");

            try
            {
                // 測試基本認證
                var basicConfig = new WebServiceConfiguration
                {
                    Authentication = new WebServiceAuthentication
                    {
                        Type = AuthenticationType.Basic,
                        Username = "test_user",
                        Password = "test_pass"
                    }
                };

                using var basicService = new InvoiceWebService(basicConfig);
                LogService.Instance.LogInfo("WebServiceTest", "基本認證配置創建成功");

                // 測試 API 金鑰認證
                var apiKeyConfig = new WebServiceConfiguration
                {
                    Authentication = new WebServiceAuthentication
                    {
                        Type = AuthenticationType.ApiKey,
                        ApiKey = "test_api_key_12345"
                    }
                };

                using var apiKeyService = new InvoiceWebService(apiKeyConfig);
                LogService.Instance.LogInfo("WebServiceTest", "API 金鑰認證配置創建成功");

                LogService.Instance.LogInfo("WebServiceTest", "認證功能測試完成！");
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("WebServiceTest", $"認證功能測試過程中發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 執行所有測試
        /// </summary>
        public static async Task RunAllTests()
        {
            LogService.Instance.LogInfo("WebServiceTest", "=== WebService 功能測試開始 ===");

            await TestBasicFunctionality();

            await TestCustomConfiguration();

            await TestAuthentication();

            LogService.Instance.LogInfo("WebServiceTest", "=== 所有測試完成 ===");
        }
    }
}
