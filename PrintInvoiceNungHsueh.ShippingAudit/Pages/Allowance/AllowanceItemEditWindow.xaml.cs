using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceEditWindow.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceItemEditWindow : Window
    {
        /// <summary>
        /// 商品資料
        /// </summary>
        private AllowanceDetailData _itemData;

        /// <summary>
        /// 修改後的商品資料
        /// </summary>
        public AllowanceDetailData UpdatedItemData { get; private set; }

        public AllowanceItemEditWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 建構函式，接收商品資料參數
        /// </summary>
        /// <param name="itemData">商品資料</param>
        public AllowanceItemEditWindow(AllowanceDetailData itemData)
        {
            InitializeComponent();
            _itemData = itemData;
            
            // 綁定按鈕事件
            BindButtonEvents();
            
            // 載入商品資料到UI
            LoadItemData();

            // 視窗排版完成後再設焦點，避免 ShowDialog 時 ctor 內 Focus 未生效
            Dispatcher.BeginInvoke(() => txtQty.Focus(), DispatcherPriority.Loaded);
        }

        /// <summary>
        /// 綁定按鈕事件
        /// </summary>
        private void BindButtonEvents()
        {
            // 直接綁定具名按鈕的事件
            btnBack.Click += BtnBack_Click;
            btnUpdate.Click += BtnUpdateItem_Click;
            
            // 綁定單價、數量與折讓金額的TextChanged事件
            lblUnitPrice.TextChanged += LblUnitPrice_TextChanged;
            txtQty.TextChanged += TxtQty_TextChanged;
            txtAllowanceAmt.TextChanged += LblAllowanceAmt_TextChanged;
            
            // 綁定輸入法控制事件
            lblUnitPrice.GotFocus += TextBox_GotFocus;
            txtQty.GotFocus += TextBox_GotFocus;
            txtAllowanceAmt.GotFocus += TextBox_GotFocus;
            lblUnitPrice.LostFocus += TextBox_LostFocus;
            txtQty.LostFocus += TextBox_LostFocus;
            txtAllowanceAmt.LostFocus += TextBox_LostFocus;
        }

        /// <summary>
        /// 數量變更事件（維持單價，依數量重算折讓金額）
        /// </summary>
        private void TxtQty_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingFromAllowanceAmt) return;

            try
            {
                _isUpdatingFromUnitPrice = true;

                if (!decimal.TryParse(lblUnitPrice.Text, out decimal unitPrice))
                {
                    return;
                }

                if (!decimal.TryParse(txtQty.Text, out decimal quantity) || quantity <= 0)
                {
                    return;
                }

                decimal allowanceAmount = unitPrice * quantity;
                txtAllowanceAmt.Text = allowanceAmount.ToString("F2");
            }
            catch (Exception)
            {
            }
            finally
            {
                _isUpdatingFromUnitPrice = false;
            }
        }

        /// <summary>
        /// 單價變更事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void LblUnitPrice_TextChanged(object sender, TextChangedEventArgs e)
        {
            // 防止遞迴調用
            if (_isUpdatingFromAllowanceAmt) return;
            
            try
            {
                _isUpdatingFromUnitPrice = true;
                
                // 檢查單價是否為有效數字
                if (!decimal.TryParse(lblUnitPrice.Text, out decimal unitPrice))
                {
                    return; // 單價無效，不進行計算
                }
                
                // 檢查數量是否為有效數字（使用decimal.TryParse而不是int.TryParse）
                if (!decimal.TryParse(txtQty.Text, out decimal quantity) || quantity <= 0)
                {
                    return; // 數量無效或為0，不進行計算
                }
                
                // 計算折讓金額
                decimal allowanceAmount = unitPrice * quantity;
                                    txtAllowanceAmt.Text = allowanceAmount.ToString("F2");
            }
            catch (Exception ex)
            {
                // 忽略計算錯誤，保持UI穩定
            }
            finally
            {
                _isUpdatingFromUnitPrice = false;
            }
        }

        /// <summary>
        /// 折讓金額變更事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void LblAllowanceAmt_TextChanged(object sender, TextChangedEventArgs e)
        {
            // 防止遞迴調用
            if (_isUpdatingFromUnitPrice) return;
            
            try
            {
                _isUpdatingFromAllowanceAmt = true;
                
                // 檢查折讓金額是否為有效數字
                if (!decimal.TryParse(txtAllowanceAmt.Text, out decimal allowanceAmount))
                {
                    return; // 折讓金額無效，不進行計算
                }
                
                // 檢查數量是否為有效數字（使用decimal.TryParse而不是int.TryParse）
                if (!decimal.TryParse(txtQty.Text, out decimal quantity) || quantity <= 0)
                {
                    return; // 數量無效或為0，不進行計算
                }
                
                // 計算單價
                decimal unitPrice = allowanceAmount / quantity;
                lblUnitPrice.Text = unitPrice.ToString("F2");
            }
            catch (Exception ex)
            {
                // 忽略計算錯誤，保持UI穩定
            }
            finally
            {
                _isUpdatingFromAllowanceAmt = false;
            }
        }

        /// <summary>
        /// 防止遞迴調用的標記
        /// </summary>
        private bool _isUpdatingFromUnitPrice = false;
        private bool _isUpdatingFromAllowanceAmt = false;

        /// <summary>
        /// 數字驗證正則表達式
        /// </summary>
        private static readonly Regex _numberRegex = new Regex(@"^[0-9]*\.?[0-9]*$");
        private static readonly Regex _integerRegex = new Regex(@"^[0-9]*$");

        /// <summary>
        /// 數字輸入驗證事件處理程序
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        /// <summary>
        /// 將來源數量字串轉成可通過整數欄位驗證的顯示字串（半形、無小數/千分位）。
        /// </summary>
        private static string NormalizeQuantityForDisplay(string quantity)
        {
            if (string.IsNullOrWhiteSpace(quantity)) return string.Empty;
            string t = quantity.Trim();
            if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal d)
                || decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            {
                if (d <= 0) return string.Empty;
                return Math.Floor(d).ToString("0", CultureInfo.InvariantCulture);
            }

            var sb = new StringBuilder();
            foreach (char c in t)
            {
                if (c >= '0' && c <= '9') sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 正整數輸入驗證（數量）
        /// </summary>
        private void IntegerValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null) return;

            // 須先移除選取範圍再插入；否則全選後輸入或原文字含小數點/逗號時，合併字串永遠不符合 ^[0-9]*$，導致無法鍵入。
            int start = textBox.SelectionStart;
            int length = textBox.SelectionLength;
            string current = textBox.Text;
            if (start < 0) start = 0;
            if (start > current.Length) start = current.Length;
            if (length < 0) length = 0;
            if (start + length > current.Length) length = current.Length - start;

            string newText = current.Remove(start, length).Insert(start, e.Text);
            if (!_integerRegex.IsMatch(newText))
            {
                e.Handled = true;
            }
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            // 獲取當前文本框
            TextBox textBox = sender as TextBox;
            if (textBox == null) return;

            // 預測輸入後的文字
            string newText = textBox.Text.Insert(textBox.CaretIndex, e.Text);
            
            // 檢查是否符合數字格式（允許小數點）
            if (!_numberRegex.IsMatch(newText))
            {
                e.Handled = true; // 阻止輸入
                return;
            }

            // 檢查小數點數量（只允許一個小數點）
            int dotCount = newText.Count(c => c == '.');
            if (dotCount > 1)
            {
                e.Handled = true; // 阻止輸入
                return;
            }

            // 檢查小數位數（限制為2位）
            if (newText.Contains('.'))
            {
                string[] parts = newText.Split('.');
                if (parts.Length > 1 && parts[1].Length > 2)
                {
                    e.Handled = true; // 阻止輸入
                    return;
                }
            }
        }

        /// <summary>
        /// 文本框獲得焦點事件處理程序
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                // 禁用輸入法
                InputMethod.SetIsInputMethodEnabled(textBox, false);
                InputMethod.SetPreferredImeState(textBox, InputMethodState.Off);
            }
        }

        /// <summary>
        /// 文本框失去焦點事件處理程序
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                // 重新啟用輸入法（可選，如果需要在其他地方使用輸入法）
                InputMethod.SetIsInputMethodEnabled(textBox, true);
            }
        }

        /// <summary>
        /// 返回按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 修改明細按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void BtnUpdateItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證輸入資料
                if (!ValidateInput())
                {
                    return;
                }

                // 更新商品資料
                UpdatedItemData = new AllowanceDetailData
                {
                    ProductCode = _itemData.ProductCode,
                    ProductName = _itemData.ProductName,
                    Quantity = txtQty.Text.Trim(),
                    UnitPrice = lblUnitPrice.Text,
                    AllowanceAmount = txtAllowanceAmt.Text,
                    InvoiceAmount = lblTotalAmt.Content?.ToString() ?? "0",
                };

                // 設定對話結果
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"修改商品資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 載入商品資料到UI
        /// </summary>
        private void LoadItemData()
        {
            if (_itemData != null)
            {
                // 暫時禁用聯動計算
                _isUpdatingFromUnitPrice = true;
                _isUpdatingFromAllowanceAmt = true;
                
                try
                {
                    // 設定商品代號（唯讀）
                    lblItemID.Content = _itemData.ProductCode;
                    
                    // 設定商品名稱（唯讀）
                    lblItemName.Content = _itemData.ProductName;
                    
                    // 設定稅率別（唯讀，預設為應稅）
                    lblTaxType.Content = "應稅";
                    
                    // 設定數量（可編輯）：顯示為不含小數/千分位的半形整數，避免 Preview 驗證與 ^[0-9]*$ 互斥而無法鍵入
                    txtQty.Text = NormalizeQuantityForDisplay(_itemData.Quantity);
                    
                    // 設定單價（可編輯）
                    lblUnitPrice.Text = _itemData.UnitPrice;
                    
                    // 設定折讓金額（可編輯，預設為發票金額）
                    txtAllowanceAmt.Text = _itemData.AllowanceAmount ?? _itemData.InvoiceAmount ?? "0";
                    
                    // 設定發票金額（唯讀）
                    lblTotalAmt.Content = _itemData.InvoiceAmount;
                }
                finally
                {
                    // 重新啟用聯動計算
                    _isUpdatingFromUnitPrice = false;
                    _isUpdatingFromAllowanceAmt = false;
                }
            }
        }

        /// <summary>
        /// 驗證輸入資料
        /// </summary>
        /// <returns>驗證結果</returns>
        private bool ValidateInput()
        {
            // 驗證單價
            if (string.IsNullOrWhiteSpace(lblUnitPrice.Text))
            {
                MessageBox.Show("請輸入單價", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                lblUnitPrice.Focus();
                return false;
            }

            if (!decimal.TryParse(lblUnitPrice.Text, out decimal unitPrice) || unitPrice < 0)
            {
                MessageBox.Show("單價必須為有效的正數", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                lblUnitPrice.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtQty.Text))
            {
                MessageBox.Show("請輸入數量", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtQty.Focus();
                return false;
            }

            if (!decimal.TryParse(txtQty.Text, out decimal qty) || qty <= 0 || qty != Math.Floor(qty))
            {
                MessageBox.Show("數量必須為大於 0 的整數", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtQty.Focus();
                return false;
            }

            if (decimal.TryParse(_itemData.Quantity?.Trim(), out decimal origQty) && qty > origQty)
            {
                MessageBox.Show("數量不可超過原發票明細數量", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtQty.Focus();
                return false;
            }

            // 驗證折讓金額
            if (string.IsNullOrWhiteSpace(txtAllowanceAmt.Text))
            {
                MessageBox.Show("請輸入折讓金額", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAllowanceAmt.Focus();
                return false;
            }

                         if (!decimal.TryParse(txtAllowanceAmt.Text, out decimal allowanceAmt) || allowanceAmt < 0)
             {
                 MessageBox.Show("折讓金額必須為有效的正數", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                 txtAllowanceAmt.Focus();
                 return false;
             }

                         // 驗證折讓金額不能超過發票金額
             if (decimal.TryParse(_itemData.InvoiceAmount, out decimal invoiceAmt) && allowanceAmt > invoiceAmt)
             {
                 MessageBox.Show("折讓金額不能超過發票金額", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                 txtAllowanceAmt.Focus();
                 return false;
             }

            return true;
        }
    }


}
