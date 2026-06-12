using System.Windows;
using PrintInvoice.BusinessComponent.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// UserAccountViewWindow.xaml 的互動邏輯
    /// </summary>
    public partial class UserAccountViewWindow : Window
    {
        private readonly string _account;

        public UserAccountViewWindow(string account)
        {
            InitializeComponent();
            _account = account;
            
            // 載入使用者帳號資料
            LoadUserAccountDataAsync();
        }

        /// <summary>
        /// 載入使用者帳號資料
        /// </summary>
        private async void LoadUserAccountDataAsync()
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
                lblAccount.Text = userAccount.Account;
                lblAccountName.Text = userAccount.AccountName;
                
                // 設定帳號類型顯示文字
                string accountTypeText = userAccount.AccountType switch
                {
                    "Admin" => "管理者帳號",
                    "User" => "一般帳號",
                    _ => userAccount.AccountType
                };
                lblAccountType.Text = accountTypeText;
                
                // 設定啟用狀態顯示文字
                lblIsEnabled.Text = userAccount.IsEnabled ? "啟用" : "停用";
                
                // 設定備註
                lblMemo.Text = string.IsNullOrWhiteSpace(userAccount.Memo) ? "(無)" : userAccount.Memo;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入使用者帳號資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
