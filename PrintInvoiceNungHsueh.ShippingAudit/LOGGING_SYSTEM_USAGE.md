# 日誌系統使用說明

## 概述

本系統提供統一的日誌記錄功能，所有日誌都會寫入同一個檔案，格式為：`yyyyMMddLogger.txt`

## 系統架構

### 核心組件
- **LogService**: 統一的日誌服務類（單例模式）
- **LogLevel**: 日誌級別枚舉（Debug, Info, Warning, Error, Fatal）

### 配置設定
在 `Setting.cs` 中新增的配置項目：
- `LogFilePath`: 日誌檔案存放路徑
- `LogRetentionDays`: 日誌檔案保留天數（預設30天）
- `EnableLogging`: 是否啟用日誌功能（預設true）

## 使用方式

### 直接使用 LogService

```csharp
using PrintInvoice.Core;

// 記錄不同級別的日誌
LogService.Instance.LogInfo("ShippingAuditPage", "使用者登入成功");
LogService.Instance.LogWarning("ShippingAuditPage", "資料庫連線逾時");
LogService.Instance.LogError("ShippingAuditPage", "檔案讀取失敗", exception);

// 記錄使用者操作
LogService.Instance.LogInfo("ShippingAuditPage", "使用者操作: 查詢 - 查詢條件: 日期=2025-01-14");

// 記錄資料庫操作
LogService.Instance.LogInfo("ShippingAuditPage", "資料庫操作: 查詢 - 資料表: OrderM - 查詢訂單資料");

// 記錄檔案操作
LogService.Instance.LogInfo("ShippingAuditPage", "檔案操作: 上傳 - 檔案: invoice.pdf - 上傳發票檔案");

// 記錄頁面生命週期
LogService.Instance.LogInfo("ShippingAuditPage", "頁面載入完成");
LogService.Instance.LogInfo("ShippingAuditPage", "頁面關閉");

// 一般日誌
LogService.Instance.LogInfo("ShippingAuditPage", "操作完成");
LogService.Instance.LogWarning("ShippingAuditPage", "資料不完整");
LogService.Instance.LogError("ShippingAuditPage", "發生錯誤", exception);
```

## 日誌檔案格式

### 檔案命名規則
- 格式：`yyyyMMddLogger.txt`
- 範例：`20250114Logger.txt`

### 日誌內容格式
```
[2025-01-14 10:30:45.123] [INFO] [ShippingAuditPage] [使用者: admin(管理員)] 使用者操作: 按鈕點擊 - 開始處理資料
[2025-01-14 10:30:46.456] [ERROR] [ShippingAuditPage] [使用者: admin(管理員)] 資料處理失敗
例外詳情: Connection timeout
堆疊追蹤: at System.Data.SqlClient.SqlConnection.Open()...
```

## 日誌級別說明

- **Debug**: 除錯資訊，用於開發階段
- **Info**: 一般資訊，記錄正常操作流程
- **Warning**: 警告，記錄可能出現問題的情況
- **Error**: 錯誤，記錄操作失敗的情況
- **Fatal**: 嚴重錯誤，記錄系統嚴重問題

## 配置設定

### 在 App.config 中設定日誌路徑
```xml
<appSettings>
  <add key="LogFilePath" value="D:\Logs\ShippingAudit" />
  <add key="LogRetentionDays" value="30" />
  <add key="EnableLogging" value="true" />
</appSettings>
```

### 程式碼中設定
```csharp
// 設定日誌路徑
Setting.LogFilePath = @"D:\Logs\ShippingAudit";

// 設定保留天數
Setting.LogRetentionDays = 30;

// 啟用/停用日誌
Setting.EnableLogging = true;
```

## 注意事項

1. **日誌檔案位置**: 如果未設定 `LogFilePath`，預設會使用應用程式目錄下的 `Logs` 資料夾
2. **非同步寫入**: 日誌寫入採用非同步方式，不會阻塞UI執行緒
3. **檔案鎖定**: 使用鎖定機制確保多執行緒環境下的檔案寫入安全
4. **自動清理**: 可呼叫 `LogService.Instance.CleanupOldLogs()` 清理舊的日誌檔案
5. **錯誤處理**: 即使日誌記錄失敗，也不會影響主要業務邏輯

## 範例：在現有頁面中整合日誌

以 `ShippingAudit.xaml.cs` 為例：

```csharp
public partial class ShippingAuditPage : Page
{
    public ShippingAuditPage()
    {
        InitializeComponent();
        // 記錄頁面載入
        LogService.Instance.LogInfo("ShippingAuditPage", "頁面載入完成");
    }

    private async void BtnQuery_Click(object sender, RoutedEventArgs e)
    {
        LogService.Instance.LogInfo("ShippingAuditPage", "使用者操作: 查詢 - 開始查詢出貨資料");
        
        try
        {
            // 原有的查詢邏輯
            await LoadShippingData();
            LogService.Instance.LogInfo("ShippingAuditPage", "查詢完成，共載入 " + dataGrid.Items.Count + " 筆資料");
        }
        catch (Exception ex)
        {
            LogService.Instance.LogError("ShippingAuditPage", "查詢失敗", ex);
            MessageBox.Show("查詢失敗：" + ex.Message);
        }
    }
}
```

這樣就能為每個頁面提供完整的日誌記錄功能，所有日誌都會寫入統一的日誌檔案，方便問題追蹤和系統監控。
