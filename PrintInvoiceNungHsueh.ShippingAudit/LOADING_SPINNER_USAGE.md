# 載入轉圈圈功能使用說明

## 功能概述

這個專案提供了一個共用的載入轉圈圈功能，可以在執行耗時操作時顯示載入動畫，防止使用者點選畫面其他元素。

## 檔案結構

- `Controls/LoadingSpinner.xaml` - 載入動畫的 UI 控制項
- `Controls/LoadingSpinner.xaml.cs` - 載入動畫的程式碼後置檔案
- `Services/LoadingService.cs` - 全域載入服務類別

## 使用方法

### 1. 基本使用方式

```csharp
using PrintInvoiceNungHsueh.ShippingAudit.Services;

// 顯示載入動畫
LoadingService.ShowLoading(this, "載入資料中...");

try
{
    // 執行耗時操作
    await LoadDataAsync();
}
finally
{
    // 隱藏載入動畫
    LoadingService.HideLoading();
}
```

### 2. 使用便捷方法（推薦）

```csharp
// 執行非同步操作並自動顯示/隱藏載入動畫
await LoadingService.ExecuteWithLoadingAsync(
    this, 
    async () => await LoadDataAsync(), 
    "載入資料中..."
);

// 有回傳值的操作
var result = await LoadingService.ExecuteWithLoadingAsync(
    this, 
    async () => await GetDataAsync(), 
    "取得資料中..."
);
```

### 3. 更新載入訊息

```csharp
// 顯示載入動畫
LoadingService.ShowLoading(this, "開始處理...");

// 更新載入訊息
LoadingService.UpdateLoadingMessage("處理中...");
LoadingService.UpdateLoadingMessage("即將完成...");

// 隱藏載入動畫
LoadingService.HideLoading();
```

## 在現有頁面中的使用範例

### 範例 1：在 ShippingAudit 頁面中使用

```csharp
private async Task ProcessMasNoBarcode()
{
    try
    {
        // 顯示載入動畫
        LoadingService.ShowLoading(this, "查詢訂單資料中...");
        
        // 載入發票統計資訊
        await LoadInvoiceStatistics();

        ClearOrderDisplay();

        string masNo = txtMas_No.Text?.Trim();
        
        if (string.IsNullOrEmpty(masNo))
        {
            MessageBox.Show("請輸入揀貨單號", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            txtMas_No.Focus();
            return;
        }

        // 更新載入訊息
        LoadingService.UpdateLoadingMessage("查詢訂單明細中...");
        
        var result = await _orderMService.GetOrderByMasNoAsync(masNo, true);
        
        if (result.OrderM == null)
        {
            MessageBox.Show("找不到此揀貨單號", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            txtMas_No.Focus();
            txtMas_No.SelectAll();
            return;
        }

        // 更新載入訊息
        LoadingService.UpdateLoadingMessage("載入訂單資料中...");
        
        _currentOrderM = result.OrderM;
        _currentOrderDetails = result.OrderDetails;

        UpdateOrderDisplay();
        UpdateControls_ScanningProduct();
        
        txtBarCode.Focus();
    }
    catch (Exception ex)
    {
        MessageBox.Show($"處理揀貨單號時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
    }
    finally
    {
        // 隱藏載入動畫
        LoadingService.HideLoading();
    }
}
```

### 範例 2：使用便捷方法

```csharp
private async Task ProcessMasNoBarcode()
{
    try
    {
        await LoadingService.ExecuteWithLoadingAsync(
            this,
            async () =>
            {
                // 載入發票統計資訊
                await LoadInvoiceStatistics();

                ClearOrderDisplay();

                string masNo = txtMas_No.Text?.Trim();
                
                if (string.IsNullOrEmpty(masNo))
                {
                    MessageBox.Show("請輸入揀貨單號", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtMas_No.Focus();
                    return;
                }

                var result = await _orderMService.GetOrderByMasNoAsync(masNo, true);
                
                if (result.OrderM == null)
                {
                    MessageBox.Show("找不到此揀貨單號", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    txtMas_No.Focus();
                    txtMas_No.SelectAll();
                    return;
                }

                _currentOrderM = result.OrderM;
                _currentOrderDetails = result.OrderDetails;

                UpdateOrderDisplay();
                UpdateControls_ScanningProduct();
                
                txtBarCode.Focus();
            },
            "查詢訂單資料中..."
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show($"處理揀貨單號時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
```

## 功能特點

1. **全域可用**：可以在任何頁面或視窗中使用
2. **自動處理 UI 執行緒**：確保在正確的執行緒上執行 UI 操作
3. **防止重複顯示**：同時只會顯示一個載入動畫
4. **自訂訊息**：可以自訂載入訊息
5. **便捷方法**：提供簡化的使用方式
6. **錯誤處理**：包含完整的錯誤處理機制

## 注意事項

1. 載入動畫會覆蓋整個容器，防止使用者點選其他元素
2. 建議在 `try-finally` 區塊中使用，確保載入動畫會被正確隱藏
3. 載入動畫會自動尋找合適的容器（Grid 或 Window）來顯示
4. 支援在非 UI 執行緒上呼叫，會自動切換到 UI 執行緒

## 自訂樣式

如果需要自訂載入動畫的樣式，可以修改 `LoadingSpinner.xaml` 檔案中的樣式定義。

