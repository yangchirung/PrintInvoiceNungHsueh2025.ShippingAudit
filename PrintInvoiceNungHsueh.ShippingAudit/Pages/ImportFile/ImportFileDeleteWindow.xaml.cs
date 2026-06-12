using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// 批號查詢結果模型
    /// </summary>
    public class FileNameResult
    {
        public string FileName { get; set; }
    }

    /// <summary>
    /// ImportFileDeleteWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ImportFileDeleteWindow : Window
    {
        private bool _isSearchAreaCollapsed = false;

        public ImportFileDeleteWindow()
        {
            InitializeComponent();

            btnBack.Click += BtnBack_Click;
            dgFileName.LoadingRow += DgFileName_LoadingRow;
            LoadInitialData();
        }

        private void LoadInitialData()
        {
            try
            {
                // 設定預設日期
                dpImportDate_Start.SelectedDate = DateTime.Today;
                dpImportDate_End.SelectedDate = DateTime.Today;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入初始資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 清除查詢條件
                dpImportDate_Start.SelectedDate = DateTime.Today;
                dpImportDate_End.SelectedDate = DateTime.Today;
                txtFileName.Text = string.Empty;
                
                // 清除查詢結果
                dgFileName.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除條件時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證日期範圍
                if (!dpImportDate_Start.SelectedDate.HasValue || !dpImportDate_End.SelectedDate.HasValue)
                {
                    MessageBox.Show("請選擇匯入日期起迄", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DateTime startDate = dpImportDate_Start.SelectedDate.Value;
                DateTime endDate = dpImportDate_End.SelectedDate.Value;

                // 驗證日期範圍合理性
                if (startDate > endDate)
                {
                    MessageBox.Show("開始日期不能大於結束日期", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 取得批號查詢條件
                string fileName = txtFileName.Text?.Trim();

                // 顯示載入中
                btnQuery.IsEnabled = false;
                btnQuery.Content = "查詢中...";

                // 執行查詢
                List<FileNameResult> results = await QueryFileNameAsync(startDate, endDate, fileName);

                // 顯示查詢結果
                dgFileName.ItemsSource = results;

                // 恢復按鈕狀態
                btnQuery.IsEnabled = true;
                btnQuery.Content = "查詢";

                // 顯示查詢結果筆數
                if (results.Count == 0)
                {
                    MessageBox.Show("查無符合條件的資料", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                btnQuery.IsEnabled = true;
                btnQuery.Content = "查詢";
            }
        }

        /// <summary>
        /// 查詢批號
        /// </summary>
        /// <param name="startDate">匯入日期(起)</param>
        /// <param name="endDate">匯入日期(迄)</param>
        /// <param name="fileName">批號</param>
        /// <returns>批號清單</returns>
        private async Task<List<FileNameResult>> QueryFileNameAsync(DateTime startDate, DateTime endDate, string fileName)
        {
            using (var context = new ShippingAuditContext())
            {
                // 清除 Entity Framework 的快取
                context.ChangeTracker.Clear();

                // 建立查詢
                // 將日期轉換為當天的開始時間和結束時間
                DateTime startDateTime = startDate.Date;
                DateTime endDateTime = endDate.Date.AddDays(1).AddSeconds(-1); // 包含結束日期的整天

                // 先查詢所有符合日期範圍和批號條件的資料（不限制 Status）
                var query = context.OrderM
                    .AsNoTracking()
                    .Where(o => o.CreatedTime.HasValue &&
                                o.CreatedTime.Value >= startDateTime && 
                                o.CreatedTime.Value <= endDateTime);

                // 如果有指定批號，加入批號條件
                if (!string.IsNullOrEmpty(fileName))
                {
                    query = query.Where(o => o.FileName.Contains(fileName));
                }

                // 取得所有符合條件的資料
                var allOrders = await query
                    .Select(o => new { o.FileName, o.Status })
                    .ToListAsync();

                // 按照 FileName 分組，過濾出那些組內所有資料的 Status 都是 '' 或 null 的 FileName
                var validFileNames = allOrders
                    .GroupBy(o => o.FileName)
                    .Where(g => g.All(o => o.Status == null || o.Status == string.Empty))
                    .Select(g => g.Key)
                    .Distinct()
                    .OrderBy(fn => fn)
                    .ToList();

                // 轉換為結果模型
                var results = validFileNames
                    .Select(fn => new FileNameResult { FileName = fn })
                    .ToList();

                return results;
            }
        }

        private void ToggleSearchArea_Click(object sender, RoutedEventArgs e)
        {
            _isSearchAreaCollapsed = !_isSearchAreaCollapsed;

            if (_isSearchAreaCollapsed)
            {
                // 收合：將查詢欄位與按鈕區域的高度設為0
                searchContentBorder.Height = 0;
                searchContentBorder.Visibility = Visibility.Collapsed;
                btnToggleSearch.Content = " - 展開";
            }
            else
            {
                // 展開：將查詢欄位與按鈕區域的高度設為Auto
                searchContentBorder.Height = double.NaN; // NaN 表示 Auto
                searchContentBorder.Visibility = Visibility.Visible;
                btnToggleSearch.Content = " - 收合";
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgFileName_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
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

        private async void btnDeleteFileName_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得按鈕所在的 DataGridRow
                var button = sender as Button;
                var row = FindAncestor<DataGridRow>(button);
                
                if (row == null || row.DataContext == null)
                {
                    MessageBox.Show("無法取得要刪除的批號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 取得該行的資料
                var fileNameResult = row.DataContext as FileNameResult;
                if (fileNameResult == null || string.IsNullOrEmpty(fileNameResult.FileName))
                {
                    MessageBox.Show("無法取得要刪除的批號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string fileName = fileNameResult.FileName;

                // 1.1 跳出確認訊息
                var confirmResult = MessageBox.Show(
                    $"是否確認要刪除此批號？\n批號：{fileName}",
                    "確認刪除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirmResult != MessageBoxResult.Yes)
                {
                    return;
                }

                // 1.2 檢查該批號是否有 Status != '' 的資料
                int count = await CheckStatusCountAsync(fileName);

                if (count > 0)
                {
                    // 如果 count(*) 大於 0，則不進行刪除，並跳出訊息
                    MessageBox.Show(
                        "此批號已經開始進行出貨作業，禁止刪除",
                        "禁止刪除",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // 如果 count(*) 等於 0，則刪除該批號的所有資料
                int deletedCount = await DeleteFileNameAsync(fileName);

                if (deletedCount > 0)
                {
                    MessageBox.Show(
                        $"已成功刪除批號：{fileName}",
                        "刪除成功",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    // 重新查詢資料以更新畫面
                    if (dpImportDate_Start.SelectedDate.HasValue && dpImportDate_End.SelectedDate.HasValue)
                    {
                        string searchFileName = txtFileName.Text?.Trim();
                        List<FileNameResult> results = await QueryFileNameAsync(
                            dpImportDate_Start.SelectedDate.Value,
                            dpImportDate_End.SelectedDate.Value,
                            searchFileName);

                        dgFileName.ItemsSource = results;
                    }
                }
                else
                {
                    MessageBox.Show(
                        "刪除失敗或找不到要刪除的資料",
                        "刪除失敗",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刪除時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 檢查批號是否有 Status != '' 的資料筆數
        /// </summary>
        /// <param name="fileName">批號</param>
        /// <returns>Status != '' 的資料筆數</returns>
        private async Task<int> CheckStatusCountAsync(string fileName)
        {
            using (var context = new ShippingAuditContext())
            {
                context.ChangeTracker.Clear();

                int count = await context.OrderM
                    .AsNoTracking()
                    .Where(o => o.FileName == fileName && 
                                o.Status != null && 
                                o.Status != string.Empty)
                    .CountAsync();

                return count;
            }
        }

        /// <summary>
        /// 刪除指定批號的所有資料
        /// </summary>
        /// <param name="fileName">批號</param>
        /// <returns>刪除的筆數</returns>
        private async Task<int> DeleteFileNameAsync(string fileName)
        {
            using (var context = new ShippingAuditContext())
            {
                try
                {
                    // 取得要刪除的資料
                    var ordersToDelete = await context.OrderM
                        .Where(o => o.FileName == fileName)
                        .ToListAsync();

                    if (ordersToDelete.Count == 0)
                    {
                        return 0;
                    }

                    // 刪除資料
                    context.OrderM.RemoveRange(ordersToDelete);
                    int deletedCount = await context.SaveChangesAsync();

                    return deletedCount;
                }
                catch (Exception ex)
                {
                    throw new Exception($"刪除批號資料時發生錯誤: {ex.Message}", ex);
                }
            }
        }

        /// <summary>
        /// 尋找父級控制項的輔助方法
        /// </summary>
        private T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            do
            {
                if (current is T ancestor)
                {
                    return ancestor;
                }
                current = VisualTreeHelper.GetParent(current);
            }
            while (current != null);

            return null;
        }
    }
}
