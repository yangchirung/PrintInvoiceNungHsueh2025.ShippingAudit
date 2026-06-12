# DataGrid 右鍵複製功能說明

## 功能概述

本功能允許用戶在 DataGrid 上按滑鼠右鍵，複製整個 DataGrid 的內容或選中的行到剪貼簿。

## 功能特點

1. **複製全部內容**：複製整個 DataGrid 的所有數據，包括表頭
2. **複製選中行**：只複製當前選中的行數據
3. **格式化輸出**：複製的內容以 Tab 分隔，適合貼到 Excel 等應用程式
4. **通用工具類**：可重複使用於其他頁面的 DataGrid
5. **唯讀模式**：DataGrid 設定為唯讀，防止意外編輯數據

## 使用方法

### 1. 基本使用

在 DataGrid 上按滑鼠右鍵，會出現以下選單：
- **複製全部內容** 📋：複製整個表格的所有數據
- **複製選中行** 📄：複製當前選中的行

### 2. 複製格式

複製的內容格式如下：
```
訂單	張數
一般訂單	10
特殊訂單	5
小計	15
```

### 3. 在程式碼中使用

#### 為現有 DataGrid 添加複製功能

```csharp
// 在頁面建構函數中
public YourPage()
{
    InitializeComponent();
    
    // 為 DataGrid 添加右鍵複製功能
    DataGridCopyUtility.AddCopyContextMenu(yourDataGrid);
}
```

#### 手動複製 DataGrid 內容

```csharp
// 複製全部內容
bool success = DataGridCopyUtility.CopyAllDataToClipboard(dataGrid);

// 複製選中行
bool success = DataGridCopyUtility.CopySelectedRowToClipboard(dataGrid);

// 獲取格式化的內容字符串
string content = DataGridCopyUtility.GetDataGridContent(dataGrid);
string selectedContent = DataGridCopyUtility.GetSelectedRowContent(dataGrid);
```

## 支援的列類型

工具類支援以下 DataGrid 列類型：
- `DataGridTextColumn`：文字列
- `DataGridCheckBoxColumn`：核取方塊列
- `DataGridComboBoxColumn`：下拉選單列

## 錯誤處理

- 如果沒有數據可複製，會顯示提示訊息
- 如果複製失敗，會顯示錯誤訊息
- 如果沒有選中行就嘗試複製選中行，會提示先選擇行

## 注意事項

1. 複製的內容會自動包含表頭
2. 數據以 Tab 字符分隔，適合貼到 Excel
3. 空值會顯示為空字符串
4. 右鍵選單只在 DataGrid 有數據時顯示
5. DataGrid 已設定為唯讀模式，用戶無法編輯數據

## 範例

### 在 AccountingDailyReport1Page 中的使用

```csharp
public AccountingDailyReport1Page()
{
    InitializeComponent();
    DataContext = this;
    
    // 初始化數據集合
    OrderStatisticsItems = new ObservableCollection<OrderStatisticsItem>();
    OrderRemarkStatisticsItems = new ObservableCollection<OrderRemarkStatisticsItem>();
    
    // 設定預設日期
    dpStartDate.SelectedDate = DateTime.Today;
    dpEndDate.SelectedDate = DateTime.Today;
    
    // 為兩個 DataGrid 添加右鍵複製功能
    DataGridCopyUtility.AddCopyContextMenu(dgOrderStatistics);
    DataGridCopyUtility.AddCopyContextMenu(dgOrderRemarkStatistics);
}
```

## 檔案位置

- 工具類：`Utils/DataGridCopyUtility.cs`
- 使用範例：`Pages/Report/AccountingDailyReport1Page.xaml.cs`

## 未來擴展

可以考慮添加以下功能：
1. 複製選中的多行
2. 自定義分隔符
3. 複製為 CSV 格式
4. 複製為 HTML 表格格式
5. 鍵盤快捷鍵支援（如 Ctrl+C）
