using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using PrintInvoice.Batch;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// ImportFileViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ImportFileViewWindow : Window
    {
        private List<ImportResultItem> detailResults;
        private string fileName;

        public ImportFileViewWindow(List<ImportResultItem> results, string fileName)
        {
            InitializeComponent();
            
            detailResults = results ?? new List<ImportResultItem>();
            this.fileName = fileName;

            lblTilte.Content = $"匯入資料詳細檢視 - {fileName}";
            
            // 載入資料
            LoadData();
        }

        /// <summary>
        /// 載入資料到 DataGrid
        /// </summary>
        private void LoadData()
        {
            try
            {
                // 排序：檢核失敗的資料列排序在上方
                var sortedResults = detailResults
                    .OrderByDescending(x => x.Status == "錯誤")
                    .ThenBy(x => x.RowNumber)
                    .ToList();
                
                dgDetailData.ItemsSource = sortedResults;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgDetailData_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 匯出按鈕點擊事件處理
        /// </summary>
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. 檢查 DataGrid 是否有資料
                if (detailResults == null || detailResults.Count == 0)
                {
                    MessageBox.Show("沒有資料可以匯出", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 2. 跳出檔案選擇視窗
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Title = "選擇匯出檔案位置";
                saveFileDialog.Filter = "CSV 檔案 (*.csv)|*.csv|Excel 檔案 (*.xlsx)|*.xlsx|所有檔案 (*.*)|*.*";
                saveFileDialog.FilterIndex = 1;

                // 3. 預設檔名 = 檔案名稱 + _匯出結果_ + 系統日期時間 yyyyMMddhhmmss
                string defaultFileName = "";
                if (!string.IsNullOrEmpty(fileName))
                {
                    string importFileName = Path.GetFileNameWithoutExtension(fileName);
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    defaultFileName = $"{importFileName}_匯出結果_{timestamp}";
                }
                else
                {
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    defaultFileName = $"匯出結果_{timestamp}";
                }

                // 設定預設檔名 (副檔名會在 ShowDialog 後根據實際選擇的檔案類型決定)
                saveFileDialog.FileName = defaultFileName;

                if (saveFileDialog.ShowDialog() == true)
                {
                    string exportFilePath = saveFileDialog.FileName;
                    string fileExtension = Path.GetExtension(exportFilePath).ToLower();

                    // 4. 把 DataGrid 上顯示的所有欄位，都匯出到檔案內存檔
                    if (fileExtension == ".csv")
                    {
                        ExportToCsv(exportFilePath);
                    }
                    else if (fileExtension == ".xlsx")
                    {
                        ExportToExcel(exportFilePath);
                    }
                    else
                    {
                        // 預設匯出為 CSV
                        ExportToCsv(exportFilePath);
                    }

                    MessageBox.Show($"檔案匯出成功！\n匯出路徑：{exportFilePath}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"匯出檔案時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 匯出資料到 CSV 檔案
        /// </summary>
        /// <param name="filePath">匯出檔案路徑</param>
        private void ExportToCsv(string filePath)
        {
            try
            {
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入 CSV 標題行
                    writer.WriteLine("序號,檢核狀態,失敗原因,單據日期,揀貨單號,商店編號,商店名稱,蝦皮訂單編號,寄件編號,送貨方式,客戶統一編號,備註,商品條碼,商品名稱,售價,數量,稅率,商品備註");

                    // 寫入資料行
                    foreach (var item in detailResults)
                    {
                        string line = string.Join(",",
                            item.RowNumber,
                            EscapeCsvField(item.Status),
                            EscapeCsvField(item.ErrorMessage),
                            EscapeCsvField(item.Mas_Date.ToString()),
                            EscapeCsvField(item.PickingOrderNumber),
                            EscapeCsvField(item.StoreNumber),
                            EscapeCsvField(item.StoreName),
                            EscapeCsvField(item.ShopeeOrderNumber),
                            EscapeCsvField(item.ShippingNumber),
                            EscapeCsvField(item.Transpot),
                            EscapeCsvField(item.Tax_Ref),
                            EscapeCsvField(item.Remarks),
                            EscapeCsvField(item.ProductBarcode),
                            EscapeCsvField(item.ProductName),
                            item.Price?.ToString("N0") ?? "",
                            item.Quantity?.ToString() ?? "",
                            item.TaxRate?.ToString() ?? "",
                            EscapeCsvField(item.Item_Remark)
                        );
                        writer.WriteLine(line);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"匯出 CSV 檔案失敗：{ex.Message}", ex);
            }
        }

        /// <summary>
        /// 匯出資料到 Excel 檔案 (使用 CSV 格式，但副檔名為 .xlsx)
        /// </summary>
        /// <param name="filePath">匯出檔案路徑</param>
        private void ExportToExcel(string filePath)
        {
            try
            {
                // 由於沒有 Excel 函式庫，暫時使用 CSV 格式但副檔名為 .xlsx
                // 這樣 Excel 仍然可以開啟，但會以 CSV 格式顯示
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 寫入 CSV 標題行
                    writer.WriteLine("序號,檢核狀態,失敗原因,單據日期,揀貨單號,商店編號,商店名稱,蝦皮訂單編號,寄件編號,送貨方式,客戶統一編號,備註,商品條碼,商品名稱,售價,數量,稅率,商品備註");

                    // 寫入資料行
                    foreach (var item in detailResults)
                    {
                        string line = string.Join(",",
                            item.RowNumber,
                            EscapeCsvField(item.Status),
                            EscapeCsvField(item.ErrorMessage),
                            EscapeCsvField(item.Mas_Date.ToString()),
                            EscapeCsvField(item.PickingOrderNumber),
                            EscapeCsvField(item.StoreNumber),
                            EscapeCsvField(item.StoreName),
                            EscapeCsvField(item.ShopeeOrderNumber),
                            EscapeCsvField(item.ShippingNumber),
                            EscapeCsvField(item.Transpot),
                            EscapeCsvField(item.Tax_Ref),
                            EscapeCsvField(item.Remarks),
                            EscapeCsvField(item.ProductBarcode),
                            EscapeCsvField(item.ProductName),
                            item.Price?.ToString("N0") ?? "",
                            item.Quantity?.ToString() ?? "",
                            item.TaxRate?.ToString() ?? "",
                            EscapeCsvField(item.Item_Remark)
                        );
                        writer.WriteLine(line);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"匯出 Excel 檔案失敗：{ex.Message}", ex);
            }
        }

        /// <summary>
        /// 轉義 CSV 欄位值，處理包含逗號、引號或換行的內容
        /// </summary>
        /// <param name="field">要轉義的欄位值</param>
        /// <returns>轉義後的欄位值</returns>
        private string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
                return "";

            // 如果欄位包含逗號、引號或換行，則用引號包圍並轉義內部的引號
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
            {
                return "\"" + field.Replace("\"", "\"\"") + "\"";
            }

            return field;
        }

        /// <summary>
        /// 關閉按鈕點擊事件
        /// </summary>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 複製儲存格內容
        /// </summary>
        private void CopyCellContent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var menuItem = sender as MenuItem;
                if (menuItem != null)
                {
                    // 從 ContextMenu 的 PlacementTarget 取得 DataGridCell
                    var contextMenu = menuItem.Parent as ContextMenu;
                    if (contextMenu != null)
                    {
                        var cell = contextMenu.PlacementTarget as DataGridCell;
                        if (cell != null)
                        {
                            // 嘗試從 TextBox 中取得文字
                            string textToCopy = "";
                            var textBox = FindVisualChild<TextBox>(cell);
                            if (textBox != null)
                            {
                                // 如果有選取的文字，複製選取的文字；否則複製全部文字
                                textToCopy = textBox.SelectedText;
                                if (string.IsNullOrEmpty(textToCopy))
                                {
                                    textToCopy = textBox.Text;
                                }
                            }
                            else
                            {
                                // 如果找不到 TextBox，嘗試從 ContentPresenter 取得內容
                                var contentPresenter = FindVisualChild<ContentPresenter>(cell);
                                if (contentPresenter != null && contentPresenter.Content != null)
                                {
                                    textToCopy = contentPresenter.Content.ToString();
                                }
                            }

                            if (!string.IsNullOrEmpty(textToCopy))
                            {
                                Clipboard.SetText(textToCopy);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"複製時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 在視覺樹中尋找指定類型的子元素
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T)
                {
                    return (T)child;
                }
                var childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }
            return null;
        }
    }
}

