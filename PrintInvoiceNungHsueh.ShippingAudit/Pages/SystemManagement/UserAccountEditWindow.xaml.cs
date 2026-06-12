using System.Windows;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.Core;
using System.ComponentModel;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{

    public partial class UserAccountEditWindow : Window, INotifyPropertyChanged
    {
        private readonly Enums.OperationMode _operationMode;
        private readonly string _account;

        public event PropertyChangedEventHandler PropertyChanged;

        public Enums.OperationMode OperationMode => _operationMode;

        public bool IsEditMode => _operationMode == Enums.OperationMode.Edit;

        public bool IsAddMode => _operationMode == Enums.OperationMode.Add;

        public UserAccountEditWindow(Enums.OperationMode operationMode, string account = null)
        {
            InitializeComponent();
            _operationMode = operationMode;
            _account = account;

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
                Enums.OperationMode.Add => "新增使用者帳號",
                Enums.OperationMode.Edit => "修改使用者帳號",
                Enums.OperationMode.View => "使用者帳號詳細資料",
                _ => "使用者帳號詳細資料"
            };

            lblEditTitle.Content = Title;
        }

        private async void InitializeControls()
        {
            // 根據操作模式設定控制項狀態
            switch (_operationMode)
            {
                case Enums.OperationMode.Add:
                    // 新增模式：所有欄位都可編輯
                    // 設定焦點到帳號欄位
                    txtAccount.Focus();
                    break;
                    
                case Enums.OperationMode.Edit:
                    // 編輯模式：帳號欄位設為唯讀，背景色為灰色
                    txtAccount.IsReadOnly = true;
                    txtAccount.Background = System.Windows.Media.Brushes.LightGray;
                    
                    // 載入現有使用者帳號資料
                    await LoadUserAccountDataAsync();
                    
                    // 設定焦點到帳號名稱欄位
                    txtAccountName.Focus();
                    break;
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
                    // 新增使用者帳號邏輯
                    await AddUserAccountAsync();
                    break;
                    
                case Enums.OperationMode.Edit:
                    // 更新使用者帳號邏輯
                    await UpdateUserAccountAsync();
                    break;
            }
        }

        /// <summary>
        /// 新增使用者帳號
        /// </summary>
        private async Task AddUserAccountAsync()
        {
            try
            {
                // 建立新的 UserAccount 物件
                var newUserAccount = new UserAccount
                {
                    Account = txtAccount.Text.Trim(),
                    AccountName = txtAccountName.Text.Trim(),
                    AccountType = rdoAdmin.IsChecked == true ? "Admin" : "User",
                    Paswd = txtAccount.Text.Trim(), // 預設密碼與帳號相同，將由 UserAccountService 進行加密
                    IsEnabled = chkIsEnabled.IsChecked ?? true,
                    Memo = txtMemo.Text?.Trim(),
                    CreatedBy = CurrentUser.Account, // 使用當前登入的使用者帳號
                    UpdatedBy = CurrentUser.Account // 使用當前登入的使用者帳號
                };

                // 呼叫 UserAccountService 進行新增（密碼加密會在服務層處理）
                var userAccountService = new UserAccountService();
                var result = await userAccountService.AddUserAccountAsync(newUserAccount);

                if (result != null)
                {
                    MessageBox.Show("使用者帳號新增成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    MessageBox.Show("新增使用者帳號失敗，請稍後再試。", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新增使用者帳號時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新使用者帳號
        /// </summary>
        private async Task UpdateUserAccountAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_account))
                {
                    MessageBox.Show("無法取得使用者帳號", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 呼叫 UserAccountService 取得使用者帳號資料
                var userAccountService = new UserAccountService();
                var userAccount = await userAccountService.GetUserAccountByAccountAsync(_account);

                if (userAccount == null)
                {
                    MessageBox.Show($"找不到帳號為 '{_account}' 的使用者資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 更新使用者帳號資料
                userAccount.AccountName = txtAccountName.Text.Trim();
                userAccount.AccountType = rdoAdmin.IsChecked == true ? "Admin" : "User";
                userAccount.IsEnabled = chkIsEnabled.IsChecked ?? true;
                userAccount.Memo = txtMemo.Text?.Trim();
                userAccount.UpdatedBy = CurrentUser.Account;

                // 呼叫 UserAccountService 進行更新
                var result = await userAccountService.UpdateUserAccountAsync(userAccount);

                if (result != null)
                {
                    MessageBox.Show("使用者帳號更新成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    MessageBox.Show("更新使用者帳號失敗，請稍後再試。", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"更新使用者帳號時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 載入使用者帳號資料
        /// </summary>
        private async Task LoadUserAccountDataAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_account))
                {
                    MessageBox.Show("無法取得使用者帳號", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 呼叫 UserAccountService 取得使用者帳號資料
                var userAccountService = new UserAccountService();
                var userAccount = await userAccountService.GetUserAccountByAccountAsync(_account);

                if (userAccount == null)
                {
                    MessageBox.Show($"找不到帳號為 '{_account}' 的使用者資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 載入資料到控制項
                txtAccount.Text = userAccount.Account;
                txtAccountName.Text = userAccount.AccountName;
                
                // 設定帳號類型
                if (userAccount.AccountType == "Admin")
                {
                    rdoAdmin.IsChecked = true;
                }
                else
                {
                    rdoGeneral.IsChecked = true;
                }
                
                // 設定啟用狀態
                chkIsEnabled.IsChecked = userAccount.IsEnabled;
                
                // 設定備註
                txtMemo.Text = userAccount.Memo;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入使用者帳號資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 檢核必填欄位
        /// </summary>
        /// <returns>檢核是否通過</returns>
        private async Task<bool> ValidateRequiredFieldsAsync()
        {
            // 根據操作模式進行不同的檢核
            switch (_operationMode)
            {
                case Enums.OperationMode.Add:
                    // 新增模式：使用者帳號和使用者名稱都必須輸入
                    if (string.IsNullOrWhiteSpace(txtAccount.Text))
                    {
                        MessageBox.Show("請輸入使用者帳號", "檢核錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtAccount.Focus();
                        return false;
                    }
                    
                    if (string.IsNullOrWhiteSpace(txtAccountName.Text))
                    {
                        MessageBox.Show("請輸入使用者名稱", "檢核錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtAccountName.Focus();
                        return false;
                    }

                    // 檢查使用者帳號是否重複
                    try
                    {
                        var userAccountService = new UserAccountService();
                        var existingUser = await userAccountService.GetUserAccountByAccountAsync(txtAccount.Text.Trim());
                        
                        if (existingUser != null)
                        {
                            MessageBox.Show("使用者帳號已存在，請使用其他帳號", "檢核錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                            txtAccount.Focus();
                            return false;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"檢查帳號重複時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    
                    break;
                    
                case Enums.OperationMode.Edit:
                    // 修改模式：只有使用者名稱必須輸入
                    if (string.IsNullOrWhiteSpace(txtAccountName.Text))
                    {
                        MessageBox.Show("請輸入使用者名稱", "檢核錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtAccountName.Focus();
                        return false;
                    }
                    break;
            }
            
            return true;
        }
    }
} 