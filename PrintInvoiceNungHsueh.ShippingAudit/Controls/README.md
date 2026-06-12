# PageHeaderControl 公用元件使用說明

## 概述
`PageHeaderControl` 是一個公用的WPF UserControl，提供統一的頁面標題顯示和關閉功能。

## 功能特點
- 顯示功能名稱（可動態設定）
- 提供統一的關閉按鈕
- 支援自定義關閉事件處理
- 響應式設計，支援滑鼠懸停效果

## 使用方法

### 1. 在XAML中引用命名空間
```xml
xmlns:controls="clr-namespace:PrintInvoiceNungHsueh.ShippingAudit.Controls"
```

### 2. 基本使用
```xml
<controls:PageHeaderControl FunctionName="您的功能名稱"
                           CloseButtonClick="PageHeaderControl_CloseButtonClick"/>
```

### 3. 完整頁面範例
```xml
<Page x:Class="YourNamespace.YourPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:controls="clr-namespace:PrintInvoiceNungHsueh.ShippingAudit.Controls"
      Title="您的頁面標題">

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>

        <!-- 使用公用頁面標題控制項 -->
        <controls:PageHeaderControl Grid.Row="0" 
                                   FunctionName="您的功能名稱"
                                   CloseButtonClick="PageHeaderControl_CloseButtonClick"/>
        
        <!-- 主要內容區域 -->
        <Grid Grid.Row="1" Margin="20">
            <!-- 您的頁面內容 -->
        </Grid>
    </Grid>
</Page>
```

### 4. 程式碼後置檔案
```csharp
public partial class YourPage : Page
{
    public YourPage()
    {
        InitializeComponent();
    }

    private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
    {
        // 處理關閉邏輯
        Utility.ClosePage(this);
    }
}
```

## 屬性說明

### FunctionName (string)
- **描述**: 設定要顯示的功能名稱
- **預設值**: "功能名稱"
- **可綁定**: 是
- **範例**: `FunctionName="工作站設定"`

## 事件說明

### CloseButtonClick (RoutedEventHandler)
- **描述**: 當關閉按鈕被點擊時觸發
- **參數**: sender (object), e (RoutedEventArgs)
- **範例**: `CloseButtonClick="PageHeaderControl_CloseButtonClick"`

## 動態變更功能名稱
您可以在程式碼中動態變更功能名稱：

```csharp
// 假設您的PageHeaderControl命名為 pageHeader
pageHeader.FunctionName = "新的功能名稱";
```

## 樣式自定義
如果需要自定義樣式，可以修改 `PageHeaderControl.xaml` 中的樣式定義：

```xml
<Style x:Key="CloseButtonStyle" TargetType="Button">
    <!-- 自定義樣式 -->
</Style>
```

## 注意事項
1. 確保在XAML中正確引用 `controls` 命名空間
2. 關閉事件處理方法必須存在於程式碼後置檔案中
3. 建議使用 `Utility.ClosePage(this)` 來關閉頁面，以保持一致性 