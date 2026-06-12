using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using System.ComponentModel;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Invoice
{
    /// <summary>
    /// InvoiceRangeSettingsPage.xaml 的互動邏輯
    /// </summary>
    public partial class InvoiceRangeSettingsPage : Page, IDisposable
    {
        private InvoiceRangeService? _invoiceRangeService;
        private ShippingAuditContext? _context;
        private bool _disposed = false;
        private bool _isSearchAreaCollapsed = false;

        public InvoiceRangeSettingsPage()
        {
            InitializeComponent();
            InitializeServices();
            InitializeSearchControls(); 
        }

        /// <summary>
        /// 初始化服務
        /// </summary>
        private void InitializeServices()
        {
            _context = new ShippingAuditContext();
            _invoiceRangeService = new InvoiceRangeService(_context);
        }

        /// <summary>
        /// 初始化搜尋控制項
        /// </summary>
        private void InitializeSearchControls()
        {
            // 設定年度預設值
            txtYear.Text = DateTime.Now.Year.ToString();
            
            // 初始化月份下拉選單
            InitializeMonthComboBox();
        }

        /// <summary>
        /// 初始化月份下拉選單
        /// </summary>
        private void InitializeMonthComboBox()
        {
            var months = new List<KeyValuePair<int, string>>
            {
                new KeyValuePair<int, string>(0, ""),
                new KeyValuePair<int, string>(1, "1-2"),
                new KeyValuePair<int, string>(2, "3-4"),
                new KeyValuePair<int, string>(3, "5-6"),
                new KeyValuePair<int, string>(4, "7-8"),
                new KeyValuePair<int, string>(5, "9-10"),
                new KeyValuePair<int, string>(6, "11-12")
            };
            
            cmbMonth.ItemsSource = months;
            cmbMonth.DisplayMemberPath = "Value";
            cmbMonth.SelectedValuePath = "Key";
            
            // 設定預設值為系統當前月份
            cmbMonth.SelectedIndex = GetCurrentMonthIndex();
        }

        /// <summary>
        /// 取得當前月份對應的選項索引
        /// </summary>
        /// <returns>月份選項索引</returns>
        private int GetCurrentMonthIndex()
        {
            var currentMonth = DateTime.Now.Month;
            
            // 根據當前月份選擇對應的選項
            if (currentMonth >= 1 && currentMonth <= 2)
                return 1;
            else if (currentMonth >= 3 && currentMonth <= 4)
                return 2;
            else if (currentMonth >= 5 && currentMonth <= 6)
                return 3;
            else if (currentMonth >= 7 && currentMonth <= 8)
                return 4;
            else if (currentMonth >= 9 && currentMonth <= 10)
                return 5;
            else if (currentMonth >= 11 && currentMonth <= 12)
                return 6;
            
            return 0; // 預設為空選項
        }

        /// <summary>
        /// 載入資料
        /// </summary>
        private async Task LoadDataAsync()
        {
            try
            {
                // 先清空 DataGrid 的資料來源
                dgInvoiceRange.ItemsSource = null;
                
                if (_invoiceRangeService != null && _context != null)
                {
                    // 清除 DbContext 的快取，確保取得最新資料
                    _context.ChangeTracker.Clear();
                    
                    // 取得畫面上的查詢條件
                    var yearText = txtYear.Text?.Trim();
                    int? selectedYear = null;
                    
                    if (!string.IsNullOrEmpty(yearText) && int.TryParse(yearText, out int year))
                    {
                        selectedYear = year;
                    }
                    
                    var selectedMonth = cmbMonth.SelectedValue as int?;
                    var isEnabled = chkIsEnabled.IsChecked ?? true;

                    // 使用畫面上的查詢條件執行查詢
                    var invoiceRanges = await _invoiceRangeService.GetByYearAndMonthAsync(selectedYear, selectedMonth, isEnabled);
                    var viewModels = invoiceRanges.Select(ir => new InvoiceRangeViewModel(ir)).ToList();
                    dgInvoiceRange.ItemsSource = viewModels;
                    
                    // 更新查詢結果筆數顯示
                    txtTotalCount.Text = $"查詢總筆數 : {viewModels.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 載入資料 (同步版本，用於向後相容)
        /// </summary>
        private async void LoadData()
        {
            await LoadDataAsync();
        }

        /// <summary>
        /// 新增按鈕點擊事件處理
        /// </summary>
        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var invoiceRangeSettingsEditWindow = new InvoiceRangeSettingsEditWindow(Enums.OperationMode.Add);
                var result = invoiceRangeSettingsEditWindow.ShowDialog();
                
                // 如果編輯視窗成功關閉，重新載入資料
                if (result == true)
                {
                    // 重新初始化服務以清除快取
                    InitializeServices();
                    await LoadDataAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"開啟新增頁面時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 查詢按鈕點擊事件處理
        /// </summary>
        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgInvoiceRange.ItemsSource = null;
                if (_invoiceRangeService == null || _context == null) return;

                // 清除 DbContext 的快取，確保取得最新資料
                _context.ChangeTracker.Clear();

                // 取得搜尋條件
                var yearText = txtYear.Text?.Trim();
                int? selectedYear = null;
                
                if (!string.IsNullOrEmpty(yearText) && int.TryParse(yearText, out int year))
                {
                    selectedYear = year;
                }
                
                var selectedMonth = cmbMonth.SelectedValue as int?;
                var isEnabled = chkIsEnabled.IsChecked ?? true;

                // 使用畫面上的查詢條件執行查詢
                var invoiceRanges = await _invoiceRangeService.GetByYearAndMonthAsync(selectedYear, selectedMonth, isEnabled);
                
                var viewModels = invoiceRanges.Select(ir => new InvoiceRangeViewModel(ir)).ToList();
                dgInvoiceRange.ItemsSource = viewModels;
                
                // 更新查詢結果筆數顯示
                txtTotalCount.Text = $"查詢總筆數 : {viewModels.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 年度字軌設定按鈕點擊事件處理
        /// </summary>
        private void YearTrackSettingButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var yearTrackSettingsPage = new InvoiceRangeSettingsTrackWindow();
                var mainWindow = Window.GetWindow(this);
                if (mainWindow != null)
                {
                    // 設定為子視窗
                    yearTrackSettingsPage.Owner = mainWindow;
                    yearTrackSettingsPage.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                yearTrackSettingsPage.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"開啟年度字軌設定頁面時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 清除條件按鈕點擊事件處理
        /// </summary>
        private async void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 重置搜尋條件
                txtYear.Text = DateTime.Now.Year.ToString();
                
                // 設定月份為系統當前月份
                cmbMonth.SelectedIndex = GetCurrentMonthIndex();
                chkIsEnabled.IsChecked = true;

                //清空 DataGrid 的資料來源
                dgInvoiceRange.ItemsSource = null;
                
                // 清除查詢結果筆數顯示
                txtTotalCount.Text = "查詢總筆數 : 0";
                
                // 重新載入所有資料
                //await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除條件時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 編輯按鈕點擊事件處理
        /// </summary>
        private async void EditButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var invoiceRange = button?.DataContext as InvoiceRangeViewModel;
                
                if (invoiceRange != null)
                {
                    var editWindow = new InvoiceRangeSettingsEditWindow(Enums.OperationMode.Edit, invoiceRange.Id);
                    var result = editWindow.ShowDialog();
                    
                    // 如果編輯視窗成功關閉，重新載入資料
                    if (result == true)
                    {
                        // 重新初始化服務以清除快取
                        InitializeServices();
                        await LoadDataAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"開啟編輯頁面時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 檢視按鈕點擊事件處理
        /// </summary>
        private void ViewButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var invoiceRange = button?.DataContext as InvoiceRangeViewModel;
                
                if (invoiceRange != null)
                {
                    var viewWindow = new InvoiceRangeSettingsViewWindow(invoiceRange.Id);
                    viewWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"開啟檢視頁面時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 釋放資源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgInvoiceRange_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// 切換搜尋區域的展開/收合狀態
        /// </summary>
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

        /// <summary>
        /// 釋放資源的受保護方法
        /// </summary>
        /// <param name="disposing">是否正在釋放</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _context?.Dispose();
                _disposed = true;
            }
        }
    }

    /// <summary>
    /// 發票區間 ViewModel
    /// </summary>
    public class InvoiceRangeViewModel : INotifyPropertyChanged
    {
        private readonly InvoiceRange _invoiceRange;

        public InvoiceRangeViewModel(InvoiceRange invoiceRange)
        {
            _invoiceRange = invoiceRange;
        }

        public int Id => _invoiceRange.Id;
        public int Year => _invoiceRange.Year;
        public string MonthRange => $"{_invoiceRange.StartMonth}-{_invoiceRange.EndMonth}";
        public string InvoiceStart => _invoiceRange.InvoiceStart;
        public string InvoiceEnd => _invoiceRange.InvoiceEnd;
        public string InvoiceLast => _invoiceRange.InvoiceLast;
        public string InvoiceType => _invoiceRange.InvoiceType;
        public int SafetyQty => _invoiceRange.SafetyQty;
        public int UseQty => _invoiceRange.UseQty;
        public bool IsActive => _invoiceRange.IsActive;
        public string Memo => _invoiceRange.Memo;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
} 