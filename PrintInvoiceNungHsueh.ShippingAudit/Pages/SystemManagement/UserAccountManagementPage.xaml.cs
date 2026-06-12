using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.Core;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// UserAccountManagementPage.xaml 的互動邏輯
    /// </summary>
    public partial class UserAccountManagementPage : Page
    {
        private bool _isSearchAreaCollapsed = false;

        public UserAccountManagementPage()
        {
            InitializeComponent();
            InitializeAccountTypeComboBox();
            txtAccount.Focus();
        }

        /// <summary>
        /// 初始化帳號類型下拉選單
        /// </summary>
        private void InitializeAccountTypeComboBox()
        {
            var accountTypeItems = new List<ComboBoxItem>
            {
                new ComboBoxItem { Content = "", Tag = "" }
            };

            // 添加 AccountTypeEnum 的選項
            accountTypeItems.Add(new ComboBoxItem { Content = "管理者帳號", Tag = Enums.AccountTypeEnum.Admin });
            accountTypeItems.Add(new ComboBoxItem { Content = "一般帳號", Tag = Enums.AccountTypeEnum.User });

            cmbAccountType.ItemsSource = accountTypeItems;
            cmbAccountType.SelectedIndex = 0; // 預設選中空選項
        }

        /// <summary>
        /// 關閉按鈕點擊事件處理
        /// </summary>
        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 新增按鈕點擊事件處理
        /// </summary>
        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var userAccountEditWindow = new UserAccountEditWindow(Enums.OperationMode.Add);
            userAccountEditWindow.ShowDialog();
        }

        /// <summary>
        /// 查詢按鈕點擊事件處理
        /// </summary>
        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得查詢條件
                string account = txtAccount.Text?.Trim();
                string accountName = txtAccountName.Text?.Trim();
                string accountType = "";
                bool? isEnabled = chkIsEnabled.IsChecked;

                // 取得帳號類型
                if (cmbAccountType.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag != null)
                {
                    // 將 enum 值轉換為對應的字串
                    if (selectedItem.Tag is Enums.AccountTypeEnum accountTypeEnum)
                    {
                        accountType = accountTypeEnum.ToString();
                    }
                }

                // 呼叫 UserAccountService 進行查詢
                var userAccountService = new UserAccountService();
                var userAccounts = await userAccountService.QueryUserAccountByFilterAsync(
                    account: account,
                    accountName: accountName,
                    accountType: accountType,
                    isEnabled: isEnabled
                );

                // 將查詢結果設定到 DataGrid
                dgUserAccount.ItemsSource = userAccounts;

                // 更新查詢結果筆數顯示
                int count = userAccounts?.Count ?? 0;
                txtTotalCount.Text = $"查詢總筆數 : {count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查詢時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 清除條件按鈕點擊事件處理
        /// </summary>
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            // 清除所有查詢條件
            txtAccount.Text = "";
            txtAccountName.Text = "";
            cmbAccountType.SelectedIndex = 0; // 選中空選項
            chkIsEnabled.IsChecked = true;

            dgUserAccount.ItemsSource = null;

            // 清除查詢結果筆數顯示
            txtTotalCount.Text = "查詢總筆數 : 0";

            // 重新聚焦到第一個輸入欄位
            txtAccount.Focus();
        }

        /// <summary>
        /// 編輯按鈕點擊事件處理
        /// </summary>
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得按鈕所在的 DataGridRow
                var button = sender as Button;
                var row = DataGridRow.GetRowContainingElement(button);
                
                if (row.Item != null)
                {
                    // 取得使用者帳號資料
                    var userAccount = row.Item as UserAccountViewModel;
                    if (userAccount == null)
                    {
                        MessageBox.Show("無法取得要編輯的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 開啟編輯視窗
                    var userAccountEditWindow = new UserAccountEditWindow(Enums.OperationMode.Edit, userAccount.Account);
                    userAccountEditWindow.ShowDialog();
                    
                    // 編輯完成後重新查詢資料
                    //SearchButton_Click(null, null);
                }
                else
                {
                    MessageBox.Show("無法取得要編輯的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"編輯時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 查看按鈕點擊事件處理
        /// </summary>
        private void ViewButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得按鈕所在的 DataGridRow
                var button = sender as Button;
                var row = DataGridRow.GetRowContainingElement(button);
                
                if (row.Item != null)
                {
                    // 取得使用者帳號資料
                    var userAccount = row.Item as UserAccountViewModel;
                    if (userAccount == null)
                    {
                        MessageBox.Show("無法取得要查看的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 開啟查看視窗（唯讀模式）
                    var UserAccountViewWindow = new UserAccountViewWindow(userAccount.Account);
                    UserAccountViewWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show("無法取得要查看的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查看時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 密碼重設按鈕點擊事件處理
        /// </summary>
        private async void ResetPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得按鈕所在的 DataGridRow
                var button = sender as Button;
                var row = DataGridRow.GetRowContainingElement(button);
                
                if (row.Item != null)
                {
                    // 取得使用者帳號資料
                    var userAccount = row.Item as UserAccountViewModel;
                    if (userAccount == null)
                    {
                        MessageBox.Show("無法取得要重設密碼的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 確認是否要重設密碼
                    var result = MessageBox.Show($"確定要重設使用者 '{userAccount.Account}' 的密碼？", "確認重設密碼", 
                        MessageBoxButton.YesNo, MessageBoxImage.Question);
                    
                    if (result == MessageBoxResult.Yes)
                    {
                        // 呼叫 UserAccountService 的重設密碼方法
                        var userAccountService = new UserAccountService();
                        bool success = await userAccountService.UpdatePaswdAsync(userAccount.Account, CurrentUser.Account);
                        
                        if (success)
                        {
                            MessageBox.Show($"使用者 '{userAccount.Account}' 的密碼成功重設為帳號名稱", "重設成功", MessageBoxButton.OK, MessageBoxImage.Information);

                            // 重新查詢資料以更新顯示
                            //SearchButton_Click(null, null);
                        }
                        else
                        {
                            MessageBox.Show($"重設使用者 '{userAccount.Account}' 的密碼失敗", "重設失敗", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                else
                {
                    MessageBox.Show("無法取得要重設密碼的使用者帳號資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重設密碼時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgUserAccount_LoadingRow(object sender, DataGridRowEventArgs e)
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
    }
} 