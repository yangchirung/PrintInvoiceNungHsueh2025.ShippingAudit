# WebService 使用說明

## 概述

本專案已整合 BPS CM 發票 WebService，用於與 `https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx` 進行通信。

## 主要功能

- 查詢發票資料
- 查詢公司發票資料
- 驗證發票號碼
- 取得發票統計資料
- 支援自定義 SOAP 請求
- 自動重試機制
- 支援多種認證方式
- 支援代理伺服器設定

## 使用方式

### 1. 基本使用

```csharp
using PrintInvoice.BusinessComponent.Services;

// 使用預設配置
var webService = new InvoiceWebService();

// 查詢發票
var result = await webService.QueryInvoiceAsync("12345678");
if (result.Success)
{
    Console.WriteLine($"查詢成功: {result.Data}");
}
else
{
    Console.WriteLine($"查詢失敗: {result.Message}");
}
```

### 2. 自定義配置

```csharp
// 創建自定義配置
var config = new WebServiceConfiguration
{
    BaseUrl = "https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx",
    TimeoutSeconds = 600, // 10分鐘超時
    MaxRetryCount = 5,    // 最大重試5次
    RetryIntervalSeconds = 10, // 重試間隔10秒
    Authentication = new WebServiceAuthentication
    {
        Type = AuthenticationType.Basic,
        Username = "your_username",
        Password = "your_password"
    }
};

var webService = new InvoiceWebService(config);
```

### 3. 支援的認證方式

#### 基本認證
```csharp
var auth = new WebServiceAuthentication
{
    Type = AuthenticationType.Basic,
    Username = "username",
    Password = "password"
};
```

#### API 金鑰認證
```csharp
var auth = new WebServiceAuthentication
{
    Type = AuthenticationType.ApiKey,
    ApiKey = "your_api_key"
};
```

### 4. 代理伺服器設定

```csharp
var proxy = new WebServiceProxy
{
    Address = "proxy.company.com",
    Port = 8080,
    Username = "proxy_user",
    Password = "proxy_pass"
};

config.Proxy = proxy;
```

### 5. 查詢公司發票

```csharp
var startDate = DateTime.Today.AddDays(-30);
var endDate = DateTime.Today;
var result = await webService.QueryCompanyInvoicesAsync("COMPANY001", startDate, endDate);
```

### 6. 自定義 SOAP 請求

```csharp
var customParams = new
{
    Param1 = "value1",
    Param2 = "value2",
    Param3 = DateTime.Now.ToString("yyyy-MM-dd")
};

var response = await webService.SendCustomRequestAsync("CustomMethod", customParams);
```

## 錯誤處理

服務包含完整的錯誤處理機制：

- 自動重試失敗的請求
- 詳細的錯誤訊息
- 網路異常處理
- 超時處理

## 配置選項

| 選項 | 說明 | 預設值 |
|------|------|--------|
| BaseUrl | WebService 基礎 URL | https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx |
| TimeoutSeconds | 請求超時時間（秒） | 300 |
| MaxRetryCount | 最大重試次數 | 3 |
| RetryIntervalSeconds | 重試間隔（秒） | 5 |
| EnableSslValidation | 是否啟用 SSL 驗證 | true |
| UserAgent | 使用者代理字串 | PrintInvoice.BusinessComponent/1.0 |

## 注意事項

1. **資源釋放**: 使用完畢後請呼叫 `Dispose()` 方法釋放資源
2. **非同步操作**: 所有方法都是非同步的，請使用 `await` 關鍵字
3. **錯誤處理**: 建議使用 try-catch 包裝呼叫
4. **配置驗證**: 使用前請確認配置參數的正確性

## 範例程式碼

完整的範例程式碼請參考 `InvoiceWebService.cs` 檔案中的實作。

## 相依性

- System.ServiceModel.Http
- System.ServiceModel.Primitives
- Microsoft.NET.Sdk (net8.0-windows)
