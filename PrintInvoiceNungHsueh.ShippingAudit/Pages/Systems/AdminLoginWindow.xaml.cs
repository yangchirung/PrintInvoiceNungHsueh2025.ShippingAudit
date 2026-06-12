using System.Windows;
using System.Windows.Input;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using PrintInvoiceNungHsueh.ShippingAudit.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Systems
{
    /// <summary>
    /// AdminLoginWindow.xaml 的互動邏輯
    /// </summary>
    public partial class AdminLoginWindow : Window
    {
        public AdminLoginWindow()
        {
            InitializeComponent();
            this.Loaded += AdminLoginWindow_Loaded;
        }

        private void AdminLoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            txtAdminAccount.Focus();
            txtAdminAccount.KeyDown += TextBox_KeyDown;
            txtAdminPassword.KeyDown += TextBox_KeyDown;
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string username = txtAdminAccount.Text;
                string password = txtAdminPassword.Password;

                if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
                {
                    btnAdminLogin_Click(sender, e);
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void btnAdminLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtAdminAccount.Text;
            string password = txtAdminPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("請輸入帳號和密碼", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 顯示全域載入動畫
            try
            {
                LoadingService.ShowGlobalLoading("管理員登入中...");
            }
            catch (Exception ex)
            {
                // 顯示全域載入動畫時發生錯誤的處理
            }

            try
            {               
                var userAccountService = new UserAccountService();

                // 使用新的密碼驗證方法
                bool isValid = await userAccountService.ValidateUserCredentialsAsync(username, password);

                LogService.Instance.LogInfo("AdminLoginWindow", $"帳號登入: {username}");
                if (!isValid)
                {
                    LogService.Instance.LogError("AdminLoginWindow", $"帳號登入失敗: {username}");
                    throw new Exception("帳號登入失敗");
                }

                // 取得使用者資訊
                var user = await userAccountService.GetUserAccountByAccountAsync(username);
                if (user == null)
                {
                    LogService.Instance.LogError("AdminLoginWindow", $"帳號登入失敗: {username}");
                    throw new Exception("帳號登入失敗");
                }

                // 檢查是否為管理員帳號
                if (user.AccountType != "Admin")
                {
                    LogService.Instance.LogError("AdminLoginWindow", $"此帳號禁止重印發票: {username}");
                    throw new Exception("此帳號禁止重印發票");
                }

                LogService.Instance.LogInfo("AdminLoginWindow", $"管理員帳號登入成功: {username}");
                // 登入成功，關閉管理員登入視窗
                this.DialogResult = true;
                this.Close();

            }
            catch (System.Exception ex)
            {
                LogService.Instance.LogError("AdminLoginWindow", $"管理員帳號登入時發生錯誤：{ex.Message}");
                MessageBox.Show($"管理員登入時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
            }
        }
    }
}
