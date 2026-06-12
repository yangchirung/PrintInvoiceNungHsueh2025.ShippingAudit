using System.Windows;
using System.Windows.Controls;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// ChangePassword.xaml 的互動邏輯
    /// </summary>
    public partial class ChangePasswordPage : Page
    {

        public ChangePasswordPage()
        {
            InitializeComponent();
            LoadFormData();
            txtOldPaswd.Focus();
        }

        /// <summary>System.Windows.Markup.XamlParseException: ''設定屬性 'System.Windows.FrameworkElement.Style' 時擲回例外狀況。' 行號 '105' 和行位置 '30'。'
        /// 載入表單資料
        /// </summary>
        private void LoadFormData()
        {
            lblAccount.Content = Setting.Account;
            lblAccountName.Content = Setting.AccountName;
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 確定變更按鈕點擊事件處理
        /// </summary>
        private async void BtnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得輸入的密碼
                string oldPassword = txtOldPaswd.Password;
                string newPassword = txtNewPaswd.Password;
                string confirmPassword = txtConfirmPaswd.Password;

                // 基本驗證
                if (string.IsNullOrWhiteSpace(oldPassword))
                {
                    MessageBox.Show("請輸入舊密碼！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtOldPaswd.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(newPassword))
                {
                    MessageBox.Show("請輸入新密碼！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtNewPaswd.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(confirmPassword))
                {
                    MessageBox.Show("請輸入確認密碼！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtConfirmPaswd.Focus();
                    return;
                }

                // 檢查新密碼是否與舊密碼相同
                if (oldPassword == newPassword)
                {
                    MessageBox.Show("新密碼不能與舊密碼相同，請輸入新的密碼！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtNewPaswd.Password = string.Empty;
                    txtConfirmPaswd.Password = string.Empty;
                    txtNewPaswd.Focus();
                    return;
                }

                // 使用 UserAccountService 進行密碼變更
                var userAccountService = new UserAccountService();
                var result = await userAccountService.ChangePasswordAsync(
                    Setting.Account, 
                    oldPassword, 
                    newPassword, 
                    confirmPassword);

                if (result.success)
                {
                    MessageBox.Show(result.message, "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // 清空輸入欄位
                    txtOldPaswd.Password = string.Empty;
                    txtNewPaswd.Password = string.Empty;
                    txtConfirmPaswd.Password = string.Empty;
                    
                    // 設定焦點到舊密碼欄位
                    txtOldPaswd.Focus();
                }
                else
                {
                    MessageBox.Show(result.message, "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    
                    // 清空舊密碼欄位並設定焦點
                    txtOldPaswd.Password = string.Empty;
                    txtOldPaswd.Focus();
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"密碼變更時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
} 