using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace PrintInvoiceNungHsueh.ShippingAudit.Utils
{
    /// <summary>
    /// DataGrid 複製工具類
    /// </summary>
    public static class DataGridCopyUtility
    {
        /// <summary>
        /// 複製 DataGrid 全部內容到剪貼簿
        /// </summary>
        /// <param name="dataGrid">要複製的 DataGrid</param>
        /// <returns>是否複製成功</returns>
        public static bool CopyAllDataToClipboard(DataGrid dataGrid)
        {
            try
            {
                string content = GetDataGridContent(dataGrid);
                if (!string.IsNullOrEmpty(content))
                {
                    Clipboard.SetText(content);
                    return true;
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 複製 DataGrid 選中行到剪貼簿
        /// </summary>
        /// <param name="dataGrid">要複製的 DataGrid</param>
        /// <returns>是否複製成功</returns>
        public static bool CopySelectedRowToClipboard(DataGrid dataGrid)
        {
            try
            {
                if (dataGrid.SelectedItem == null)
                    return false;

                string content = GetSelectedRowContent(dataGrid);
                if (!string.IsNullOrEmpty(content))
                {
                    Clipboard.SetText(content);
                    return true;
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 獲取 DataGrid 全部內容
        /// </summary>
        /// <param name="dataGrid">DataGrid</param>
        /// <returns>格式化的內容字符串</returns>
        public static string GetDataGridContent(DataGrid dataGrid)
        {
            var sb = new StringBuilder();

            // 添加表頭
            var headers = dataGrid.Columns.Select(col => col.Header?.ToString() ?? "").ToList();
            sb.AppendLine(string.Join("\t", headers));

            // 添加數據行
            foreach (var item in dataGrid.Items)
            {
                var rowData = GetRowData(dataGrid, item);
                sb.AppendLine(string.Join("\t", rowData));
            }

            return sb.ToString().TrimEnd('\r', '\n');
        }

        /// <summary>
        /// 獲取 DataGrid 選中行的內容
        /// </summary>
        /// <param name="dataGrid">DataGrid</param>
        /// <returns>格式化的內容字符串</returns>
        public static string GetSelectedRowContent(DataGrid dataGrid)
        {
            var sb = new StringBuilder();

            // 添加表頭
            var headers = dataGrid.Columns.Select(col => col.Header?.ToString() ?? "").ToList();
            sb.AppendLine(string.Join("\t", headers));

            // 添加選中的行
            var selectedItem = dataGrid.SelectedItem;
            if (selectedItem != null)
            {
                var rowData = GetRowData(dataGrid, selectedItem);
                sb.AppendLine(string.Join("\t", rowData));
            }

            return sb.ToString().TrimEnd('\r', '\n');
        }

        /// <summary>
        /// 獲取單行數據
        /// </summary>
        /// <param name="dataGrid">DataGrid</param>
        /// <param name="item">數據項</param>
        /// <returns>行數據列表</returns>
        private static List<string> GetRowData(DataGrid dataGrid, object item)
        {
            var rowData = new List<string>();
            
            foreach (var column in dataGrid.Columns)
            {
                if (column is DataGridTextColumn textColumn)
                {
                    var binding = textColumn.Binding as Binding;
                    if (binding != null)
                    {
                        var propertyPath = binding.Path.Path;
                        var property = item.GetType().GetProperty(propertyPath);
                        var value = property?.GetValue(item)?.ToString() ?? "";
                        rowData.Add(value);
                    }
                }
                else if (column is DataGridCheckBoxColumn checkBoxColumn)
                {
                    var binding = checkBoxColumn.Binding as Binding;
                    if (binding != null)
                    {
                        var propertyPath = binding.Path.Path;
                        var property = item.GetType().GetProperty(propertyPath);
                        var value = property?.GetValue(item);
                        rowData.Add(value?.ToString() ?? "False");
                    }
                }
                else if (column is DataGridComboBoxColumn comboBoxColumn)
                {
                    var binding = comboBoxColumn.SelectedItemBinding as Binding;
                    if (binding != null)
                    {
                        var propertyPath = binding.Path.Path;
                        var property = item.GetType().GetProperty(propertyPath);
                        var value = property?.GetValue(item)?.ToString() ?? "";
                        rowData.Add(value);
                    }
                }
                else
                {
                    // 對於其他類型的列，嘗試獲取顯示值
                    rowData.Add("");
                }
            }

            return rowData;
        }

        /// <summary>
        /// 為 DataGrid 添加右鍵複製功能
        /// </summary>
        /// <param name="dataGrid">要添加功能的 DataGrid</param>
        public static void AddCopyContextMenu(DataGrid dataGrid)
        {
            var contextMenu = new ContextMenu();
            
            var copyAllMenuItem = new MenuItem
            {
                Header = "複製全部內容",
                Icon = new TextBlock { Text = "📋", FontSize = 14 }
            };
            copyAllMenuItem.Click += (sender, e) =>
            {
                if (CopyAllDataToClipboard(dataGrid))
                {
                    //MessageBox.Show("已複製全部內容到剪貼簿", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    //MessageBox.Show("沒有數據可以複製", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            var copySelectedMenuItem = new MenuItem
            {
                Header = "複製選中行",
                Icon = new TextBlock { Text = "📄", FontSize = 14 }
            };
            copySelectedMenuItem.Click += (sender, e) =>
            {
                if (CopySelectedRowToClipboard(dataGrid))
                {
                    //MessageBox.Show("已複製選中行到剪貼簿", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    //MessageBox.Show("請先選擇要複製的行", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            contextMenu.Items.Add(copyAllMenuItem);
            contextMenu.Items.Add(copySelectedMenuItem);

            dataGrid.ContextMenu = contextMenu;
        }
    }
}
