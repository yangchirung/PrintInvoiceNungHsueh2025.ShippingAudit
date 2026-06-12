using System.Windows;
using System.Windows.Controls;
using PrintInvoice.Core;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// WorkStationSettingsPage.xaml 的互動邏輯
    /// </summary>
    public partial class WorkStationSettingsPage : Page
    {
        public WorkStationSettingsPage()
        {
            InitializeComponent();
            
            // Form load - populate seller information
            lblSellerBan.Content = Setting.SellerBan;
            lblSellerName.Content = Setting.SellerName;
            
            // Form load - populate machine combobox
            LoadMachineData();
            
            // Form load - populate printer comboboxes
            LoadPrinterData();
            
            // Form load - set status labels
            SetStatusLabels();
        }

        /// <summary>
        /// 載入機台資料到下拉選單
        /// </summary>
        private void LoadMachineData()
        {
            try
            {
                var machineService = new MachineService();
                var enabledMachines = machineService.GetEnabledMachines(Setting.MachineNo);
                
                // 建立包含「請選擇」選項的列表
                var machineList = new List<object>();
                machineList.Add(new { Id = 0, MachineNo = "請選擇" });
                machineList.AddRange(enabledMachines);
                
                // 設定 ComboBox 的資料來源
                cmbMachineNo.ItemsSource = machineList;
                
                // 設定顯示的屬性為 MachineNo
                cmbMachineNo.DisplayMemberPath = "MachineNo";
                
                // 設定選中項目的值屬性為 Id
                cmbMachineNo.SelectedValuePath = "MachineNo";
                
                // 如果 Setting.MachineNo 存在於 machineList 之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.MachineNo))
                {
                    var existingMachine = enabledMachines.FirstOrDefault(m => m.MachineNo == Setting.MachineNo);
                    if (existingMachine != null)
                    {
                        cmbMachineNo.SelectedValue = Setting.MachineNo;
                    }
                    else
                    {
                        cmbMachineNo.SelectedIndex = 0; // 預設選取「請選擇」
                    }
                }
                else
                {
                    cmbMachineNo.SelectedIndex = 0; // 預設選取「請選擇」
                }
                
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"載入機台資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 載入印表機資料到下拉選單
        /// </summary>
        private void LoadPrinterData()
        {
            try
            {
                // 取得已安裝的印表機列表
                var installedPrinters = Utility.GetInstalledPrinters();
                
                // 設定電子發票印表機下拉選單
                cmbInvoicePrinter.ItemsSource = installedPrinters;
                
                // 如果 Setting.InvoicePrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.InvoicePrinter) && installedPrinters.Contains(Setting.InvoicePrinter))
                {
                    cmbInvoicePrinter.SelectedItem = Setting.InvoicePrinter;
                }
                else
                {
                    cmbInvoicePrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }

                // 設定店到店託運單印表機下拉選單
                cmbShopeeToStoreLabelPrinter.ItemsSource = installedPrinters;
                // 設定店到家宅配託運單印表機下拉選單
                cmbShopeeToHomeLabelPrinter.ItemsSource = installedPrinters;
                // 設定統一託運單印表機下拉選單
                cmbSevenLabelPrinter.ItemsSource = installedPrinters;
                // 設定全家託運單印表機下拉選單
                cmbFamilyMartLabelPrinter.ItemsSource = installedPrinters;
                // 設定萊爾富託運單印表機下拉選單
                cmbHiLifeLabelPrinter.ItemsSource = installedPrinters;

                // 如果 Setting.ShopeeToStoreLabelPrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.ShopeeToStoreLabelPrinter) && installedPrinters.Contains(Setting.ShopeeToStoreLabelPrinter))
                {
                    cmbShopeeToStoreLabelPrinter.SelectedItem = Setting.ShopeeToStoreLabelPrinter;
                }
                else
                {
                    cmbShopeeToStoreLabelPrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }
                // 如果 Setting.ShopeeToHomeLabelPrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.ShopeeToHomeLabelPrinter) && installedPrinters.Contains(Setting.ShopeeToHomeLabelPrinter))
                {
                    cmbShopeeToHomeLabelPrinter.SelectedItem = Setting.ShopeeToHomeLabelPrinter;
                }
                else
                {
                    cmbShopeeToHomeLabelPrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }
                // 如果 Setting.SevenLabelPrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.SevenLabelPrinter) && installedPrinters.Contains(Setting.SevenLabelPrinter))
                {
                    cmbSevenLabelPrinter.SelectedItem = Setting.SevenLabelPrinter;
                }
                else
                {
                    cmbSevenLabelPrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }
                // 如果 Setting.FamilyMartLabelPrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.FamilyMartLabelPrinter) && installedPrinters.Contains(Setting.FamilyMartLabelPrinter))
                {
                    cmbFamilyMartLabelPrinter.SelectedItem = Setting.FamilyMartLabelPrinter;
                }
                else
                {
                    cmbFamilyMartLabelPrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }
                // 如果 Setting.HiLifeLabelPrinter 存在於 installedPrinters之中，則預選該選項
                if (!string.IsNullOrEmpty(Setting.HiLifeLabelPrinter) && installedPrinters.Contains(Setting.HiLifeLabelPrinter))
                {
                    cmbHiLifeLabelPrinter.SelectedItem = Setting.HiLifeLabelPrinter;
                }
                else
                {
                    cmbHiLifeLabelPrinter.SelectedIndex = 0; // 預設選取「請選擇」
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"載入印表機資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 設定狀態標籤
        /// </summary>
        private void SetStatusLabels()
        {
            // 設定機台狀態標籤
            if (string.IsNullOrEmpty(Setting.MachineNo))
            {
                lblMachineNoStatus.Content = "未設定";
                lblMachineNoStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblMachineNoStatus.Content = $"已設定 : {Setting.MachineNo}";
                lblMachineNoStatus.Foreground = System.Windows.Media.Brushes.Green;
            }
            
            // 設定電子發票印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.InvoicePrinter))
            {
                lblInvoicePrinterStatus.Content = "未設定";
                lblInvoicePrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblInvoicePrinterStatus.Content = $"已設定 : {Setting.InvoicePrinter}";
                lblInvoicePrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }
            
            // 設定店到店託運單印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.ShopeeToStoreLabelPrinter))
            {
                lblShopeeToStoreLabelPrinterStatus.Content = "未設定";
                lblShopeeToStoreLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblShopeeToStoreLabelPrinterStatus.Content = $"已設定 : {Setting.ShopeeToStoreLabelPrinter}";
                lblShopeeToStoreLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }

            // 設定店到家宅配託運單印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.ShopeeToHomeLabelPrinter))
            {
                lblShopeeToHomeLabelPrinterStatus.Content = "未設定";
                lblShopeeToHomeLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblShopeeToHomeLabelPrinterStatus.Content = $"已設定 : {Setting.ShopeeToHomeLabelPrinter}";
                lblShopeeToHomeLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }

            // 設定統一託運單印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.SevenLabelPrinter))
            {
                lblSevenLabelPrinterStatus.Content = "未設定";
                lblSevenLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblSevenLabelPrinterStatus.Content = $"已設定 : {Setting.SevenLabelPrinter}";
                lblSevenLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }

            // 設定全家託運單印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.FamilyMartLabelPrinter))
            {
                lblFamilyMartLabelPrinterStatus.Content = "未設定";
                lblFamilyMartLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblFamilyMartLabelPrinterStatus.Content = $"已設定 : {Setting.FamilyMartLabelPrinter}";
                lblFamilyMartLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }

            // 設定萊爾富託運單印表機狀態標籤
            if (string.IsNullOrEmpty(Setting.HiLifeLabelPrinter))
            {
                lblHiLifeLabelPrinterStatus.Content = "未設定";
                lblHiLifeLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                lblHiLifeLabelPrinterStatus.Content = $"已設定 : {Setting.HiLifeLabelPrinter}";
                lblHiLifeLabelPrinterStatus.Foreground = System.Windows.Media.Brushes.Green;
            }
        }

        private void WorkStationSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("工作站設定功能尚未實作", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        /// <summary>
        /// 儲存按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證輸入資料
                if (!ValidateInput())
                    return;

                // 取得選擇的機台編號
                string selectedMachineNo = cmbMachineNo.SelectedValue?.ToString();
                if (selectedMachineNo == "請選擇" || string.IsNullOrEmpty(selectedMachineNo))
                {
                    MessageBox.Show("請選擇機台！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 取得選擇的印表機
                string selectedInvoicePrinter = cmbInvoicePrinter.SelectedItem?.ToString();
                string selectedShopeeToStoreLabelPrinter = cmbShopeeToStoreLabelPrinter.SelectedItem?.ToString();
                string selectedShopeeToHomeLabelPrinter = cmbShopeeToHomeLabelPrinter.SelectedItem?.ToString();
                string selectedSevenLabelPrinter = cmbSevenLabelPrinter.SelectedItem?.ToString();
                string selectedFamilyMartLabelPrinter = cmbFamilyMartLabelPrinter.SelectedItem?.ToString();
                string selectedHiLifeLabelPrinter = cmbHiLifeLabelPrinter.SelectedItem?.ToString();

                // 檢查是否選擇了印表機
                if (selectedInvoicePrinter == "請選擇" || string.IsNullOrEmpty(selectedInvoicePrinter))
                {
                    MessageBox.Show("請選擇電子發票印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedShopeeToStoreLabelPrinter == "請選擇" || string.IsNullOrEmpty(selectedShopeeToStoreLabelPrinter))
                {
                    MessageBox.Show("請選擇店到店託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedShopeeToHomeLabelPrinter == "請選擇" || string.IsNullOrEmpty(selectedShopeeToHomeLabelPrinter))
                {
                    MessageBox.Show("請選擇店到家宅配託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedSevenLabelPrinter == "請選擇" || string.IsNullOrEmpty(selectedSevenLabelPrinter))
                {
                    MessageBox.Show("請選擇統一託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedFamilyMartLabelPrinter == "請選擇" || string.IsNullOrEmpty(selectedFamilyMartLabelPrinter))
                {
                    MessageBox.Show("請選擇全家託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedHiLifeLabelPrinter == "請選擇" || string.IsNullOrEmpty(selectedHiLifeLabelPrinter))
                {
                    MessageBox.Show("請選擇萊爾富託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 取得電腦名稱
                string computerName = Utility.GetComputerName();

                // 取得更新者資訊
                string updatedBy = Setting.Account;

                // 調用 MachineService.UpdateMachine
                var machineService = new MachineService();
                string result = machineService.UpdateMachine(
                    selectedMachineNo,
                    selectedInvoicePrinter,
                    selectedShopeeToStoreLabelPrinter,
                    selectedShopeeToHomeLabelPrinter,
                    selectedSevenLabelPrinter,
                    selectedFamilyMartLabelPrinter,
                    selectedHiLifeLabelPrinter,
                    computerName,
                    updatedBy
                );

                // 檢查更新結果
                if (string.IsNullOrEmpty(result))
                {
                    // 更新成功，更新本地設定
                    Setting.MachineNo = selectedMachineNo;
                    Setting.InvoicePrinter = selectedInvoicePrinter;
                    Setting.ShopeeToStoreLabelPrinter = selectedShopeeToStoreLabelPrinter;
                    Setting.ShopeeToHomeLabelPrinter = selectedShopeeToHomeLabelPrinter;
                    Setting.SevenLabelPrinter = selectedSevenLabelPrinter;
                    Setting.FamilyMartLabelPrinter = selectedFamilyMartLabelPrinter;
                    Setting.HiLifeLabelPrinter = selectedHiLifeLabelPrinter;

                    // 重新設定狀態標籤
                    SetStatusLabels();

                    MessageBox.Show("工作站設定儲存成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // 更新失敗，顯示錯誤訊息
                    MessageBox.Show($"儲存失敗：{result}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"儲存時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 驗證輸入資料
        /// </summary>
        /// <returns>驗證是否通過</returns>
        private bool ValidateInput()
        {
            // 檢查機台是否已選擇
            if (cmbMachineNo.SelectedValue?.ToString() == "請選擇" || cmbMachineNo.SelectedValue == null)
            {
                MessageBox.Show("請選擇機台！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查電子發票印表機是否已選擇
            if (cmbInvoicePrinter.SelectedItem?.ToString() == "請選擇" || cmbInvoicePrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇電子發票印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查店到店託運單印表機是否已選擇
            if (cmbShopeeToStoreLabelPrinter.SelectedItem?.ToString() == "請選擇" || cmbShopeeToStoreLabelPrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇店到店託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查店到家宅配託運單印表機是否已選擇
            if (cmbShopeeToHomeLabelPrinter.SelectedItem?.ToString() == "請選擇" || cmbShopeeToHomeLabelPrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇店到家宅配託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查統一託運單印表機是否已選擇
            if (cmbSevenLabelPrinter.SelectedItem?.ToString() == "請選擇" || cmbSevenLabelPrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇統一託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查全家託運單印表機是否已選擇
            if (cmbFamilyMartLabelPrinter.SelectedItem?.ToString() == "請選擇" || cmbFamilyMartLabelPrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇全家託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 檢查萊爾富託運單印表機是否已選擇
            if (cmbHiLifeLabelPrinter.SelectedItem?.ToString() == "請選擇" || cmbHiLifeLabelPrinter.SelectedItem == null)
            {
                MessageBox.Show("請選擇萊爾富託運單印表機！", "驗證錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }
    }
} 