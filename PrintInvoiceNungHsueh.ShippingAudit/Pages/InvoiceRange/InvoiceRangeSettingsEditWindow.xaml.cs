using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.Core;
using System.ComponentModel;
using System.Windows.Threading;
using System.Globalization;
using System.Windows.Data;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Invoice
{
    /// <summary>
    /// 反向布林值轉換器
    /// </summary>
    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return true;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }
    }

    public partial class InvoiceRangeSettingsEditWindow : Window, INotifyPropertyChanged
    {
        private readonly Enums.OperationMode _operationMode;
        private readonly int? _invoiceRangeId;
        private readonly InvoiceRangeService _invoiceRangeService;
        private readonly WordTrackService _wordTrackService;
        private InvoiceRange _currentInvoiceRange;

        public event PropertyChangedEventHandler PropertyChanged;

        public Enums.OperationMode OperationMode => _operationMode;

        public bool IsEditMode => _operationMode == Enums.OperationMode.Edit;

        public bool IsAddMode => _operationMode == Enums.OperationMode.Add;

        public InvoiceRangeSettingsEditWindow(Enums.OperationMode operationMode, int? invoiceRangeId = null)
        {
            InitializeComponent();
            _operationMode = operationMode;
            _invoiceRangeId = invoiceRangeId;
            _invoiceRangeService = new InvoiceRangeService(new PrintInvoice.DataAccess.ShippingAuditContext());
            _wordTrackService = new WordTrackService(new PrintInvoice.DataAccess.ShippingAuditContext());

            // 設定DataContext為自己，以便XAML可以綁定屬性
            this.DataContext = this;

            // 根據操作模式設定視窗標題
            SetWindowTitle();
            
            // 根據操作模式初始化控制項
            InitializeControls();
        }

        private void SetWindowTitle()
        {
            Title = _operationMode switch
            {
                Enums.OperationMode.Add => "新增發票流水號設定",
                Enums.OperationMode.Edit => "修改發票流水號設定",
                Enums.OperationMode.View => "發票流水號設定詳細資料",
                _ => "發票流水號設定詳細資料"
            };

            // 如果有標題標籤，設定其內容
            if (lblEditTitle != null)
            {
                lblEditTitle.Content = Title;
            }
        }

        private async void InitializeControls()
        {
            // 初始化年度選項
            InitializeYearOptions();

            // 初始化發票年月選項
            InitializeInvoiceMonthOptionsAndLoadTracks();

            // 根據操作模式設定控制項狀態
            switch (_operationMode)
            {
                case Enums.OperationMode.Add:
                    // 新增模式：所有欄位都可編輯
                    // 載入字軌選項
                    await LoadTrackOptionsAsync();
                    // 設定焦點在發票起始號碼
                    txtInvoiceStart.Focus();
                    break;
                    
                case Enums.OperationMode.Edit:
                    // 編輯模式：載入現有資料
                    await LoadInvoiceRangeDataAsync();
                    break;
            }
        }

        /// <summary>
        /// 初始化年度選項
        /// </summary>
        private void InitializeYearOptions()
        {
            var currentYear = DateTime.Now.Year;
            var nextYear = currentYear + 1;

            cmbYear.Items.Clear();
            cmbYear.Items.Add(currentYear);
            cmbYear.Items.Add(nextYear);
            
            // 預設選擇當前年度
            cmbYear.SelectedItem = currentYear;
        }

        /// <summary>
        /// 初始化發票年月選項
        /// </summary>
        private void InitializeInvoiceMonthOptions()
        {
            // 根據系統當前日期選擇對應的月份範圍
            var currentMonth = DateTime.Now.Month;
            var monthRange = GetMonthRangeByMonth(currentMonth);
            
            // 找到對應的選項並設為預設
            for (int i = 0; i < cmbInvoiceMonth.Items.Count; i++)
            {
                var item = cmbInvoiceMonth.Items[i] as ComboBoxItem;
                if (item != null && item.Content.ToString() == monthRange)
                {
                    cmbInvoiceMonth.SelectedIndex = i;
                    // 強制更新 UI
                    cmbInvoiceMonth.UpdateLayout();
                    break;
                }
            }
        }

        /// <summary>
        /// 初始化發票年月選項並載入字軌資料
        /// </summary>
        private async void InitializeInvoiceMonthOptionsAndLoadTracks()
        {
            // 先設定發票年月預設值
            InitializeInvoiceMonthOptions();

            // 等待 UI 更新完成並確認選擇已設定
            await Dispatcher.InvokeAsync(async () =>
            {
                // 確保 ComboBox 已經有選中的項目
                if (cmbInvoiceMonth.SelectedItem != null)
                {
                    // 再等待一個 UI 週期確保完全更新
                    await Task.Delay(10);

                    // 載入字軌選項
                    await LoadTrackOptionsAsync();
                }
            });
        }

        /// <summary>
        /// 根據月份取得對應的月份範圍
        /// </summary>
        /// <param name="month">月份 (1-12)</param>
        /// <returns>月份範圍字串</returns>
        private string GetMonthRangeByMonth(int month)
        {
            if (month <= 2) return "1-2";
            if (month <= 4) return "3-4";
            if (month <= 6) return "5-6";
            if (month <= 8) return "7-8";
            if (month <= 10) return "9-10";
            return "11-12";
        }

        /// <summary>
        /// 年度選擇變更事件
        /// </summary>
        private async void CmbYear_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            await LoadTrackOptionsAsync();
        }

        /// <summary>
        /// 發票年月選擇變更事件
        /// </summary>
        private async void CmbInvoiceMonth_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            await LoadTrackOptionsAsync();
        }

        /// <summary>
        /// 限制只能輸入數字
        /// </summary>
        private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // 檢查輸入的字符是否都是數字
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c))
                {
                    e.Handled = true; // 阻止非數字字符輸入
                    return;
                }
            }
        }

        /// <summary>
        /// 載入字軌選項
        /// </summary>
        private async Task LoadTrackOptionsAsync()
        {
            try
            {
                cmbTrack.ItemsSource = null;
                cmbTrack.Text = "無可用字軌";
                cmbTrack.SelectedIndex = 0;

                if (cmbYear.SelectedItem == null)
                {
                    return;
                }

                var year = (int)cmbYear.SelectedItem;
                
                // 取得月份範圍：如果使用者已選擇發票年月則使用選擇的值，否則使用系統日期
                string monthRange;
                if (cmbInvoiceMonth.SelectedItem != null)
                {
                    var selectedItem = (ComboBoxItem)cmbInvoiceMonth.SelectedItem;
                    monthRange = selectedItem.Content.ToString();
                }
                else
                {
                    // 如果使用者還沒選擇，使用系統日期
                    var currentMonth = DateTime.Now.Month;
                    monthRange = GetMonthRangeByMonth(currentMonth);
                }

                // 從 WordTrack 資料表讀取字軌資料
                var tracks = await _wordTrackService.GetTracksByYearAndMonthAsync(year, monthRange);

                // 使用 Dispatcher.Invoke 確保在 UI 執行緒中更新控制項
                await Dispatcher.InvokeAsync(() =>
                {
                    // 設定字軌選項
                    cmbTrack.ItemsSource = tracks;
                    
                    // 如果有選項，預設選擇第一個
                    if (tracks.Any())
                    {
                        cmbTrack.SelectedIndex = 0;
                    }
                    else
                    {
                        // 如果沒有字軌選項，清空並顯示提示
                        cmbTrack.ItemsSource = null;
                        cmbTrack.Text = "無可用字軌";
                    }
                });
            }
            catch (Exception ex)
            {
                // 提供更友善的錯誤訊息
                var errorMessage = ex.Message;
                if (errorMessage.Contains("未找到符合條件的字軌資料"))
                {
                    var year = cmbYear.SelectedItem?.ToString() ?? "未知";
                    string monthRange;
                    if (cmbInvoiceMonth.SelectedItem != null)
                    {
                        var selectedItem = (ComboBoxItem)cmbInvoiceMonth.SelectedItem;
                        monthRange = selectedItem.Content.ToString();
                    }
                    else
                    {
                        var currentMonth = DateTime.Now.Month;
                        monthRange = GetMonthRangeByMonth(currentMonth);
                    }
                    errorMessage = $"在年度 {year} 月份 {monthRange} 中沒有找到字軌種類為「丁」的資料。\n\n請確認：\n1. 資料庫中是否有 WordTrack 資料\n2. 是否有 TrackKind = '丁' 的記錄\n3. 年度和月份是否正確";
                }
                else if (errorMessage.Contains("無法連接到資料庫"))
                {
                    errorMessage = "無法連接到資料庫，請檢查資料庫連接設定。";
                }


                //使用 Dispatcher.Invoke 確保在 UI 執行緒中顯示訊息
                //await Dispatcher.InvokeAsync(() =>
                //{
                //    MessageBox.Show($"載入字軌選項時發生錯誤：\n{errorMessage}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);

                //    // 清空字軌選項
                //    cmbTrack.ItemsSource = null;
                //    cmbTrack.Text = "載入失敗";
                //});
            }
        }

        private void BtnReturn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 檢核必填欄位
            if (!await ValidateRequiredFieldsAsync())
            {
                return;
            }
            
            // 根據 _operationMode 執行新增或更新操作
            switch (_operationMode)
            {
                case Enums.OperationMode.Add:
                    // 新增發票流水號設定邏輯
                    await AddInvoiceRangeAsync();
                    break;
                    
                case Enums.OperationMode.Edit:
                    // 更新發票流水號設定邏輯
                    await UpdateInvoiceRangeAsync();
                    break;
            }
        }

        /// <summary>
        /// 新增發票流水號設定
        /// </summary>
        private async Task AddInvoiceRangeAsync()
        {
            try
            {
                var (startMonth, endMonth) = ParseInvoiceMonth();

                var invoiceRange = new InvoiceRange
                {
                    Year = (int)cmbYear.SelectedItem,
                    StartMonth = startMonth,
                    EndMonth = endMonth,
                    InvoiceStart = cmbTrack.SelectedValue + txtInvoiceStart.Text.Trim(),
                    InvoiceEnd = cmbTrack.SelectedValue + txtInvoiceEnd.Text.Trim(),
                    // InvoiceLast, InvoiceType, UseQty 由資料庫預設值處理
                    InvoiceType = "1",
                    InvoiceLast = "",
                    SafetyQty = int.Parse(txtSafetyQty.Text),
                    IsActive = chkIsActive.IsChecked ?? false,
                    Memo = txtMemo.Text.Trim(),
                    CreatedBy = CurrentUser.UserName ?? "System",
                    CreatedTime = DateTime.Now,
                    UpdatedBy = CurrentUser.UserName ?? "System",
                    UpdatedTime = DateTime.Now
                };

                await _invoiceRangeService.CreateAsync(invoiceRange);
                
                MessageBox.Show("發票流水號設定新增成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新增發票流水號設定時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新發票流水號設定
        /// </summary>
        private async Task UpdateInvoiceRangeAsync()
        {
            try
            {
                if (_currentInvoiceRange == null)
                {
                    MessageBox.Show("無法取得要更新的發票流水號設定資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 編輯模式只允許修改安全存量、啟用、備註三個欄位
                _currentInvoiceRange.SafetyQty = int.Parse(txtSafetyQty.Text);
                _currentInvoiceRange.IsActive = chkIsActive.IsChecked ?? false;
                _currentInvoiceRange.Memo = txtMemo.Text.Trim();
                _currentInvoiceRange.UpdatedBy = CurrentUser.UserName ?? "System";
                _currentInvoiceRange.UpdatedTime = DateTime.Now;

                await _invoiceRangeService.UpdateAsync(_currentInvoiceRange);
                
                MessageBox.Show("發票流水號設定更新成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"更新發票流水號設定時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 載入發票流水號設定資料
        /// </summary>
        private async Task LoadInvoiceRangeDataAsync()
        {
            try
            {
                if (_invoiceRangeId == null)
                {
                    MessageBox.Show("無法取得發票流水號設定ID", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _currentInvoiceRange = await _invoiceRangeService.GetByIdAsync(_invoiceRangeId.Value);
                
                if (_currentInvoiceRange == null)
                {
                    MessageBox.Show("找不到指定的發票流水號設定資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                    return;
                }

                // 載入資料到控制項
                cmbYear.SelectedItem = _currentInvoiceRange.Year;
                
                // 設定發票年月
                SetInvoiceMonthSelection(_currentInvoiceRange.StartMonth, _currentInvoiceRange.EndMonth);
                
                // 載入字軌選項並設定選中的字軌
                await LoadTrackOptionsAsync();
                
                // 設定字軌選項（如果編輯模式，需要找到對應的字軌）
                if (_operationMode == Enums.OperationMode.Edit)
                {
                    // 等待字軌選項載入完成後設定選中的字軌
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        await Task.Delay(100); // 等待字軌選項載入
                        
                        // 根據發票類型找到對應的字軌
                        if (cmbTrack.ItemsSource != null)
                        {
                            foreach (var track in cmbTrack.ItemsSource)
                            {
                                if (track is WordTrack wordTrack && wordTrack.Track == _currentInvoiceRange.InvoiceType)
                                {
                                    cmbTrack.SelectedItem = track;
                                    break;
                                }
                            }
                        }
                    });
                }
                
                txtInvoiceStart.Text = _currentInvoiceRange.InvoiceStart;
                txtInvoiceEnd.Text = _currentInvoiceRange.InvoiceEnd;
                
                txtSafetyQty.Text = _currentInvoiceRange.SafetyQty.ToString();
                chkIsActive.IsChecked = _currentInvoiceRange.IsActive;
                txtMemo.Text = _currentInvoiceRange.Memo ?? "";

                // 編輯模式下將焦點設定到安全存量欄位
                if (_operationMode == Enums.OperationMode.Edit)
                {
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        await Task.Delay(200); // 等待UI完全載入
                        txtSafetyQty.Focus();
                        txtSafetyQty.SelectAll(); // 選中所有文字，方便用戶直接輸入新值
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入發票流水號設定資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 驗證必填欄位
        /// </summary>
        private async Task<bool> ValidateRequiredFieldsAsync()
        {
            try
            {
                // 編輯模式只驗證可以修改的欄位
                if (_operationMode == Enums.OperationMode.Edit)
                {
                    // 驗證安全庫存量
                    if (string.IsNullOrWhiteSpace(txtSafetyQty.Text))
                    {
                        MessageBox.Show("請輸入安全庫存量", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtSafetyQty.Focus();
                        return false;
                    }

                    if (!int.TryParse(txtSafetyQty.Text, out int safetyQty) || safetyQty < 0)
                    {
                        MessageBox.Show("請輸入有效的安全庫存量（大於等於0）", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtSafetyQty.Focus();
                        return false;
                    }

                    return true;
                }

                // 新增模式驗證所有必填欄位
                // 驗證年度
                if (cmbYear.SelectedItem == null)
                {
                    MessageBox.Show("請選擇年度", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    cmbYear.Focus();
                    return false;
                }

                // 驗證發票年月
                if (cmbInvoiceMonth.SelectedItem == null)
                {
                    MessageBox.Show("請選擇發票年月", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    cmbInvoiceMonth.Focus();
                    return false;
                }

                // 驗證字軌
                if (cmbTrack.SelectedItem == null)
                {
                    MessageBox.Show("請選擇字軌", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    cmbTrack.Focus();
                    return false;
                }

                // 驗證發票起始號碼
                if (string.IsNullOrWhiteSpace(txtInvoiceStart.Text))
                {
                    MessageBox.Show("請輸入發票起始號碼", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceStart.Focus();
                    return false;
                }

                // 驗證發票起始號碼格式
                string startNumber = txtInvoiceStart.Text.Trim();
                if (startNumber.Length != 8 || !startNumber.All(char.IsDigit))
                {
                    MessageBox.Show("發票起始號碼必須是8碼的數字", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceStart.Focus();
                    return false;
                }

                // 驗證發票起始號碼必須是 00 或 50 結束
                string startLastTwo = startNumber.Substring(startNumber.Length - 2);
                if (startLastTwo != "00" && startLastTwo != "50")
                {
                    MessageBox.Show("發票起始號碼必須是 00 或 50 結束", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceStart.Focus();
                    return false;
                }

                // 驗證發票結束號碼
                if (string.IsNullOrWhiteSpace(txtInvoiceEnd.Text))
                {
                    MessageBox.Show("請輸入發票結束號碼", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceEnd.Focus();
                    return false;
                }

                // 驗證發票結束號碼格式
                string endNumber = txtInvoiceEnd.Text.Trim();
                if (endNumber.Length != 8 || !endNumber.All(char.IsDigit))
                {
                    MessageBox.Show("發票結束號碼必須是8碼的數字", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceEnd.Focus();
                    return false;
                }

                // 驗證發票結束號碼必須是 49 或 99 結束
                string endLastTwo = endNumber.Substring(endNumber.Length - 2);
                if (endLastTwo != "49" && endLastTwo != "99")
                {
                    MessageBox.Show("發票結束號碼必須是 49 或 99 結束", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceEnd.Focus();
                    return false;
                }

                // 驗證發票號碼範圍
                if (string.Compare(startNumber, endNumber) > 0)
                {
                    MessageBox.Show("發票起始號碼不能大於結束號碼", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtInvoiceStart.Focus();
                    return false;
                }

                // 驗證安全庫存量
                if (string.IsNullOrWhiteSpace(txtSafetyQty.Text))
                {
                    MessageBox.Show("請輸入安全庫存量", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtSafetyQty.Focus();
                    return false;
                }

                if (!int.TryParse(txtSafetyQty.Text, out int safetyQty2) || safetyQty2 < 0)
                {
                    MessageBox.Show("請輸入有效的安全庫存量（大於等於0）", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtSafetyQty.Focus();
                    return false;
                }

                // 驗證安全庫存量不可大於發票號碼範圍的數量
                if (long.TryParse(startNumber, out long start) && long.TryParse(endNumber, out long end))
                {
                    long rangeCount = end - start + 1;
                    if (safetyQty2 >= rangeCount)
                    {
                        MessageBox.Show($"安全庫存量不可大於發票號碼範圍的數量 ({rangeCount})", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtSafetyQty.Focus();
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"驗證欄位時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        /// <summary>
        /// 解析發票年月字串為起始月份和結束月份
        /// </summary>
        private (int startMonth, int endMonth) ParseInvoiceMonth()
        {
            if (cmbInvoiceMonth.SelectedItem == null)
            {
                throw new InvalidOperationException("請選擇發票年月");
            }

            var selectedItem = (ComboBoxItem)cmbInvoiceMonth.SelectedItem;
            var monthRange = selectedItem.Content.ToString();

            var months = monthRange.Split('-');
            if (months.Length != 2)
            {
                throw new InvalidOperationException("發票年月格式錯誤");
            }

            if (!int.TryParse(months[0], out int startMonth) || !int.TryParse(months[1], out int endMonth))
            {
                throw new InvalidOperationException("發票年月格式錯誤");
            }

            return (startMonth, endMonth);
        }

        /// <summary>
        /// 設定發票年月選擇
        /// </summary>
        private void SetInvoiceMonthSelection(int startMonth, int endMonth)
        {
            var monthRange = $"{startMonth}-{endMonth}";
            
            foreach (ComboBoxItem item in cmbInvoiceMonth.Items)
            {
                if (item.Content.ToString() == monthRange)
                {
                    cmbInvoiceMonth.SelectedItem = item;
                    break;
                }
            }
        }
    }
} 