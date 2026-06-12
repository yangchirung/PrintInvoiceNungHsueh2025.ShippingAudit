using System.Windows;
using System.Windows.Controls;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Invoice
{
    /// <summary>
    /// InvoiceRangeSettingsTrackWindow.xaml 的互動邏輯
    /// </summary>
    public partial class InvoiceRangeSettingsTrackWindow : Window
    {
        public InvoiceRangeSettingsTrackWindow()
        {
            InitializeComponent();
            InitializeYearComboBox();
        }

        private void InitializeYearComboBox()
        {
            // 取得系統日西元年
            int currentYear = DateTime.Now.Year;
            
            // 添加系統日西元年和系統日西元年+1到ComboBox
            cmbYear.Items.Add(currentYear.ToString());
            cmbYear.Items.Add((currentYear + 1).ToString());
            
            // 預設選擇當前年度
            cmbYear.SelectedIndex = 0;
        }

        private void CmbYear_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbYear.SelectedItem != null)
            {
                string selectedYearText = cmbYear.SelectedItem.ToString();
                if (int.TryParse(selectedYearText, out int selectedYear))
                {
                    // 這裡可以添加年度選擇變更時的邏輯
                }
            }
        }

        private void BtnReturn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void BtnImportTrack_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 取得選擇的年度
                if (cmbYear.SelectedItem == null)
                {
                    MessageBox.Show("請先選擇年度", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string selectedYear = cmbYear.SelectedItem.ToString();
                
                // 建立 WordTrackService 實例並執行匯入
                using (var context = new ShippingAuditContext())
                {
                    using (var wordTrackService = new WordTrackService(context))
                    {
                        // 顯示處理中訊息
                        MessageBox.Show($"開始匯入 {selectedYear} 年度字軌資料...", "處理中", MessageBoxButton.OK, MessageBoxImage.Information);
                        
                        // 執行匯入
                        int addedCount = await wordTrackService.ImportWordTracksFromWebServiceAsync(selectedYear, "System");
                        
                        // 顯示結果
                        MessageBox.Show($"匯入完成！新增了 {addedCount} 筆字軌資料", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"匯入字軌資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 