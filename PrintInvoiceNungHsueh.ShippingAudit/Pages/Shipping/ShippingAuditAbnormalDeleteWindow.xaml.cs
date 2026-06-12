using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using PrintInvoice.DataAccess.Models;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Shipping
{
    /// <summary>
    /// ShippingAuditAbnormalDeleteWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingAuditAbnormalDeleteWindow : Window
    {
        private OrderMService _orderMService;
        private PickingErrorReasonService _pickingErrorReasonService;
        private readonly int _id;
        private readonly string _cs_Ref;
        private readonly string _mas_No;

        public ShippingAuditAbnormalDeleteWindow(int id, string cs_Ref, string mas_No)
        {
            
            InitializeComponent();

            _orderMService = new OrderMService();
            _pickingErrorReasonService = new PickingErrorReasonService();

            _id = id;
            _cs_Ref = cs_Ref;
            _mas_No = mas_No;

            // 設定按鈕事件
            btnBack.Click += BtnBack_Click;
            btnDelete.Click += BtnDelete_Click;
            
            // 載入異常原因下拉選單資料
            LoadErrorReasonComboBox();
            _cs_Ref = cs_Ref;
        }

        /// <summary>
        /// 載入異常原因下拉選單資料
        /// </summary>
        private void LoadErrorReasonComboBox()
        {
            try
            {
                // 取得啟用的異常原因清單
                var errorReasons = _pickingErrorReasonService.GetActiveErrorReasons();

                // 建立包含「請選擇」選項的完整清單
                var comboBoxItems = new List<PickingErrorReason>();

                // 添加「請選擇」選項
                comboBoxItems.Add(new PickingErrorReason
                {
                    ReasonCode = "",
                    ReasonDescription = "請選擇"
                });

                // 添加從資料庫取得的異常原因
                comboBoxItems.AddRange(errorReasons);

                // 設定 ComboBox 的資料來源
                cmbErrorReason.ItemsSource = comboBoxItems;

                // 預設選中「請選擇」
                cmbErrorReason.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入異常原因資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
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
        /// 發票作廢按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //檢核 : 一般帳號 and 異常處理送出 (totalQty != scannedQty)
                if (cmbErrorReason.SelectedIndex == 0)
                {
                    MessageBox.Show("請選擇異常原因", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 確認是否要刪除訂單
                var result = MessageBox.Show(
                    $"確定要刪除訂單 {_cs_Ref} 嗎？\n異常原因：{cmbErrorReason.Text.Trim()}",
                    "確認刪除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.No)
                {
                    this.Cursor = Cursors.Arrow;
                    return;
                }

                // 執行刪除邏輯
                // TODO: 實作實際的刪除邏輯
                _orderMService.DeleteOrder(_id, cmbErrorReason.SelectedValue.ToString());
                //產生ERP回饋檔
                var (success, filePath, errorMessage) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.GenerateFeedbackCsv(_mas_No);
                if (success)
                {
                    MessageBox.Show("刪單完成", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true; // 設定對話結果為成功
                    this.Close();
                }
                else
                {
                    MessageBox.Show($"刪單發生錯誤: {errorMessage}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刪單發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
            }
        }
    }
}
