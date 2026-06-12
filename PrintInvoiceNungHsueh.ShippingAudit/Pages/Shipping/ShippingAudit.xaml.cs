using PrintInvoice.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.BusinessComponent.Services;
using Microsoft.EntityFrameworkCore;
using System.Windows.Media;
using System.IO;
using System.Media;
using static PrintInvoice.Core.Enums;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.Systems;
using System.Text.RegularExpressions;
using PrintInvoiceNungHsueh.ShippingAudit.Services;
using PdfSharp.Drawing.BarCodes;
using UglyToad.PdfPig.Graphics;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Shipping
{

    /// <summary>
    /// ShippingAudit.xaml 的互動邏輯
    /// </summary>
    public partial class ShippingAuditPage : Page
    {

        private OrderMService _orderMService;
        private PickingErrorReasonService _pickingErrorReasonService;
        private InvoiceRangeService _invoiceRangeService;
        private PosInvoiceService _posInvoiceService;
        private OrderDetailService _orderDetailService;
        private OrderM _currentOrderM;
        private List<OrderDetail> _currentOrderDetails;
        private ShippingAuditContext _context;
        private string _initialMasNo; // 新增：初始揀貨單號

        public ShippingAuditPage(string masNo = null)
        {
            InitializeComponent();
            
            LogService.Instance.LogInfo("ShippingAuditPage", this.Title + " 頁面開啟");

            _initialMasNo = masNo; // 儲存初始揀貨單號
            lblMemo.Content = "備註 : ";
            
            // 初始化服務和資料庫上下文
            _context = new ShippingAuditContext();
            _context.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
            _context.ChangeTracker.AutoDetectChangesEnabled = true;
            _orderMService = new OrderMService(_context);
            _pickingErrorReasonService = new PickingErrorReasonService();
            _invoiceRangeService = new InvoiceRangeService(_context);
            _posInvoiceService = new PosInvoiceService();
            _orderDetailService = new OrderDetailService(_context);
            
            // 設置事件處理器
            this.Loaded += (sender, e) => 
            {
                if (!string.IsNullOrEmpty(_initialMasNo))
                {
                    // 如果有初始揀貨單號，自動填入並查詢
                    txtMas_No.Text = _initialMasNo;
                    _ = ProcessMasNoBarcode();
                }
                else
                {
                    txtMas_No.Focus();
                }
            };
            txtMas_No.KeyDown += TxtMas_No_KeyDown;//揀貨單刷讀
            txtBarCode.KeyDown += TxtBarCode_KeyDown;//商品條碼刷讀
            cmbErrorReason.SelectionChanged += CmbErrorReason_SelectionChanged;
            
            // 添加 DataGrid LoadingRow 事件處理器 - 設置序號
            dgBarCoding.LoadingRow += DgBarCoding_LoadingRow;
            
            // 添加頁面級別的鍵盤事件處理
            this.KeyDown += ShippingAuditPage_KeyDown;
            
            // 初始化顯示
            InitializeDisplay();
            
            // 載入異常原因下拉選單資料
            LoadErrorReasonComboBox();
            //MessageBox.Show(Setting.AccountType.ToString());
        }

        private async void InitializeDisplay()
        {
            // 清空相關顯示
            ClearOrderDisplay();
            
            // 初始化重印按鈕狀態
            UpdateReprintButtonsState();

            // 載入發票統計資訊
            await LoadInvoiceStatistics();
        }

        /// <summary>
        /// 載入發票統計資訊
        /// </summary>
        private async Task LoadInvoiceStatistics()
        {
            try
            {
                // 呼叫 InvoiceRangeService 取得當期發票統計資訊
                var (totalQuantity, usedQuantity, lastSafetyQty) = await _invoiceRangeService.GetCurrentPeriodStatisticsAsync();
                
                // 更新控制項顯示
                lblTotalQuantity.Content = totalQuantity.ToString();
                lblUsedQuantity.Content = usedQuantity.ToString();
                lblLastSafetyQty.Content = lastSafetyQty.ToString();
                if (_currentOrderM != null)
                {
                    lblInvoiceNo.Content = _currentOrderM.InvoiceNos ?? "";
                }                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"載入發票統計資訊時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                
                // 發生錯誤時設定預設值
                lblTotalQuantity.Content = "0";
                lblUsedQuantity.Content = "0";
                lblLastSafetyQty.Content = "0";
            }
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
        /// 取得選中的異常原因代碼
        /// </summary>
        /// <returns>異常原因代碼，如果未選擇則返回空字串</returns>
        private string GetSelectedErrorReasonCode()
        {
            if (cmbErrorReason.SelectedItem is PickingErrorReason selectedReason)
            {
                return selectedReason.ReasonCode;
            }
            return string.Empty;
        }

        /// <summary>
        /// 取得選中的異常原因描述
        /// </summary>
        /// <returns>異常原因描述，如果未選擇則返回空字串</returns>
        private string GetSelectedErrorReasonDescription()
        {
            if (cmbErrorReason.SelectedItem is PickingErrorReason selectedReason)
            {
                return selectedReason.ReasonDescription;
            }
            return string.Empty;
        }

        /// <summary>
        /// 異常原因下拉選單選擇變更事件處理器
        /// </summary>
        /// <param name="sender">事件發送者</param>
        /// <param name="e">選擇變更事件參數</param>
        private void CmbErrorReason_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // 可以在這裡添加選擇變更時的邏輯
            // 例如：更新相關的顯示或驗證
            var selectedCode = GetSelectedErrorReasonCode();
            var selectedDescription = GetSelectedErrorReasonDescription();
            
            // 這裡可以根據需要添加額外的邏輯
            // 例如：當選擇了異常原因時，啟用或禁用某些控制項
        }

        private void ClearOrderDisplay()
        {
            // 清空相關顯示
            lblMemo.Content = "備註 : ";
            lblTotal.Content = "0";
            lblBarcoding.Content = "0";
            lblShippingNumber.Content = "";
            lblInvoiceNo.Content = "";
            dgBarCoding.ItemsSource = null;
            
            // 重置所有項目的處理狀態
            if (_currentOrderDetails != null)
            {
                foreach (var item in _currentOrderDetails)
                {
                    item.SetProcessingStatus(false);
                }
            }
            
            // 清空當前訂單資料
            _currentOrderM = null;
            _currentOrderDetails = null;

            if (Setting.AccountType == Enums.AccountTypeEnum.User)
            {
                btnFinish.Content = "異常處理送出 F1";
            }
            else
            {
                //btnFinish.Content = "出貨列印 F1";
                btnFinish.Content = "部份出貨 F1";
            }
            cmbErrorReason.SelectedIndex = 0;
            cmbErrorReason.IsEnabled = false;
            btnFinish.IsEnabled = false;
            btnFinish.Background = System.Windows.Media.Brushes.LightGray;
            txtBarCode.IsReadOnly = true;
            txtBarCode.Background = System.Windows.Media.Brushes.LightGray;
            
            // 重置重印按鈕狀態
            UpdateReprintButtonsState();
        }

        private async void TxtMas_No_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                await ProcessMasNoBarcode();
            }
        }

        private async void TxtBarCode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                await ProcessProductBarcode();
            }
        }

        private async Task ProcessProductBarcode()
        {
            try
            {
                // 載入發票統計資訊
                await LoadInvoiceStatistics();

                string barCode = txtBarCode.Text?.Trim();

                LogService.Instance.LogInfo("ShippingAuditPage", $"掃描商品條碼 = {barCode}");

                if (string.IsNullOrEmpty(barCode))
                {
                    MessageBox.Show("請輸入商品條碼", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtBarCode.Text = "請輸入商品條碼";
                    txtBarCode.SelectAll();
                    txtBarCode.Focus();
                    return;
                }

                if (_currentOrderM == null || _currentOrderDetails == null)
                {
                    MessageBox.Show("請先刷讀揀貨單號", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtMas_No.Focus();
                    return;
                }

                // 查找對應的商品
                var orderDetail = _currentOrderDetails.FirstOrDefault(od => od.Stk_C == barCode);
                
                if (orderDetail == null || orderDetail.Stk_Scanned_Qty >= orderDetail.Stk_Qty)
                {
                    LogService.Instance.LogError("ShippingAuditPage", $"查不到掃描的商品代號 = {barCode}");

                    // 播放警告音效
                    PlayAlarmSound();                    
                    //MessageBox.Show("查無可稽核的商品代號", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    txtBarCode.Text += "  查無可稽核的商品代號";
                    txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                    //txtBarCode.Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("Transparent"));
                    txtBarCode.SelectAll();
                    txtBarCode.Focus();
                    
                    return;
                }

                // 使用 Transaction 機制更新資料庫
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 2.1. 更新 OrderM.Status - 根據總出貨數量和已檢核總數量比較
                    UpdateOrderStatus_ScanningProduct(1);
                    
                    // 2.2. 更新 OrderM.Ship_Device = Setting.MachineNo
                    _currentOrderM.Ship_Device = Setting.MachineNo;
                    
                    // 2.3. 更新 OrderM.Ship_Staff = Setting.Account
                    _currentOrderM.Ship_Staff = Setting.Account;
                    
                    // 2.4. 更新 OrderM.UpdatedBy = Setting.Account
                    _currentOrderM.UpdatedBy = Setting.Account;
                    
                    // 2.5. 更新 OrderM.UpdatedTime = 系統時間
                    _currentOrderM.UpdatedTime = DateTime.Now;
                    
                    // 2.6. 更新 OrderDetail.Stk_Scanned_Qty = OrderDetail.Stk_Scanned_Qty + 1
                    orderDetail.UpdateScannedQty(orderDetail.Stk_Scanned_Qty + 1);
                    
                    // 2.7. 更新 OrderDetail.UpdatedBy = Setting.Account
                    orderDetail.UpdatedBy = Setting.Account;
                    orderDetail.UpdatedTime = DateTime.Now;

                    // 標記實體為已修改
                    _context.Entry(_currentOrderM).State = EntityState.Modified;
                    _context.Entry(orderDetail).State = EntityState.Modified;
                    
                    // 確保變更被追蹤
                    _context.ChangeTracker.DetectChanges();

                    // 儲存變更
                    await _context.SaveChangesAsync();
                    
                    // 提交 Transaction
                    await transaction.CommitAsync();

                    LogService.Instance.LogInfo("ShippingAuditPage", $"掃描商品條碼 = {barCode}，更新資料完成 (OrderM、OrderDetail)");

                    // 3.1. txtBarCode.focus() and txtBarCode.selectedAll()
                    txtBarCode.Foreground = System.Windows.Media.Brushes.Black; // 恢復正常顏色
                    txtBarCode.SelectAll();
                    txtBarCode.Focus();

                    // 更新顯示
                    UpdateOrderDisplay();
                    UpdateDataGridVisuals();
                    //UpdateControls_ScanningProduct();

                    // 檢查是否所有商品都已掃描完成
                    if (IsAllProductsScanned())
                    {
                        LogService.Instance.LogInfo("ShippingAuditPage", "所有商品已掃描完成");
                        //MessageBox.Show("所有商品已掃描完成！", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
                        txtBarCode.Text = "所有商品已掃描完成";
                        btnFinish.IsEnabled = true;
                        txtBarCode.SelectAll();
                        txtBarCode.Focus();
                    }

                }
                catch (Exception ex)
                {
                    LogService.Instance.LogInfo("ShippingAuditPage", $"掃描商品條碼，更新資料庫時發生錯誤：{ex.Message}");

                    // 回滾 Transaction
                    await transaction.RollbackAsync();
                    throw new Exception($"更新資料庫時發生錯誤：{ex.Message}");
                }

            }
            catch (Exception ex)
            {
                // 播放警告音效
                PlayAlarmSound();    
                //MessageBox.Show($"處理商品條碼時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                txtBarCode.Text += "  處理商品條碼時發生錯誤";
                txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                txtBarCode.SelectAll();
                txtBarCode.Focus();
            }
        }

        private void UpdateDataGridVisuals()
        {
            if (_currentOrderDetails == null) return;

            // 更新所有 OrderDetail 的 IsMinusEnabled 屬性
            UpdateOrderDetailsMinusEnabled();

            // 重新分組排序：
            // 1. 出貨數量 != 檢核數量 且檢核數量>0 且正在處理的商品
            // 2. 出貨數量 != 檢核數量 且檢核數量>0
            // 3. 出貨數量 != 檢核數量 且檢核數量=0
            // 4. 出貨數量 = 檢核數量

            // 重置所有項目的處理狀態
            foreach (var item in _currentOrderDetails)
            {
                item.SetProcessingStatus(false);
            }

            // 判斷正在處理的商品（依目前刷讀的條碼，且已掃描數量>0且未完成）
            var processingItem = _currentOrderDetails.FirstOrDefault(od =>
                od.Stk_C == txtBarCode.Text.Trim() &&
                od.Stk_Qty != od.Stk_Scanned_Qty &&
                od.HasScannedQty);

            if (processingItem != null)
            {
                processingItem.SetProcessingStatus(true);
            }

            var groupProcessing = processingItem != null ? new List<OrderDetail> { processingItem } : new List<OrderDetail>();
            var groupMismatchScanned = _currentOrderDetails
                .Where(od => od.Stk_Qty != od.Stk_Scanned_Qty && od.HasScannedQty && od != processingItem)
                .OrderBy(od => od.UpdatedTime)
                .ToList();
            var groupMismatchNotScanned = _currentOrderDetails
                .Where(od => od.Stk_Qty != od.Stk_Scanned_Qty && !od.HasScannedQty)
                .OrderBy(od => od.UpdatedTime)
                .ToList();
            var groupCompleted = _currentOrderDetails
                .Where(od => od.Stk_Qty == od.Stk_Scanned_Qty)
                .OrderBy(od => od.UpdatedTime)
                .ToList();

            _currentOrderDetails = groupProcessing
                .Concat(groupMismatchScanned)
                .Concat(groupMismatchNotScanned)
                .Concat(groupCompleted)
                .ToList();

            // 更新 DataGrid 的資料來源
            dgBarCoding.ItemsSource = null;
            dgBarCoding.ItemsSource = _currentOrderDetails;

            // 將焦點與視圖停留在最上層的處理項目，若無則保持現況
            if (processingItem != null && dgBarCoding.Columns.Count > 0)
            {
                dgBarCoding.CurrentCell = new DataGridCellInfo(processingItem, dgBarCoding.Columns[0]);
                dgBarCoding.ScrollIntoView(processingItem, dgBarCoding.Columns[0]);
                dgBarCoding.Focus();
            }

            // 強制重新整理 DataGrid 以更新視覺效果
            dgBarCoding.Items.Refresh();
            txtBarCode.Focus();
            txtBarCode.SelectAll();
        }

        private async Task ProcessMasNoBarcode()
        {
            try
            {
                LogService.Instance.LogInfo("ShippingAuditPage", "開始刷讀揀貨單號");

                // 載入發票統計資訊
                await LoadInvoiceStatistics();

                ClearOrderDisplay();

                string masNo = txtMas_No.Text?.Trim();
                
                if (string.IsNullOrEmpty(masNo))
                {
                    MessageBox.Show("請輸入揀貨單號", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtMas_No.Focus();
                    return;
                }

                LogService.Instance.LogInfo("ShippingAuditPage", $"揀貨單號 = {masNo}");

                // 呼叫 InvoiceRangeService 取得當期發票統計資訊
                //var (totalQuantity, usedQuantity, lastSafetyQty) = await _invoiceRangeService.GetCurrentPeriodStatisticsAsync();
                //if (totalQuantity - usedQuantity == 0)
                //{
                //    // 隱藏全域載入動畫
                //    LoadingService.HideGlobalLoading();

                //    txtBarCode.Text = "發票數量不足";
                //    txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                //    txtBarCode.SelectAll();
                //    txtBarCode.Focus();
                //    return;
                //}

                //// 基本格式驗證（可以根據實際需求調整）
                //if (masNo.Length <= 0)
                //{
                //    MessageBox.Show("揀貨單號格式不正確", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                //    txtMas_No.SelectAll();
                //    txtMas_No.Focus();
                //    return;
                //}           

                // 調用服務取得訂單資料
                _orderMService = new OrderMService(_context);
                var result = await _orderMService.GetOrderByMasNoAsync(masNo, true);
                _currentOrderM = result.OrderM;
                _currentOrderDetails = result.OrderDetails;

                //result.OrderM，result.OrderDetails寫入log
                //try
                //{
                //    var jsonOptions = new JsonSerializerOptions
                //    {
                //        WriteIndented = true,
                //        ReferenceHandler = ReferenceHandler.IgnoreCycles
                //    };
                //    var orderMJson = JsonSerializer.Serialize(_currentOrderM, jsonOptions);
                //    LogService.Instance.LogInfo("ShippingAuditPage", $"揀貨單 {masNo} GetOrderByMasNo OrderM JSON: {orderMJson}");
                //    var orderDetailsJson = JsonSerializer.Serialize(_currentOrderDetails, jsonOptions);
                //    LogService.Instance.LogInfo("ShippingAuditPage", $"揀貨單 {masNo} GetOrderByMasNo OrderDetails JSON: {orderDetailsJson}");
                //}
                //catch (Exception ex)
                //{
                //    LogService.Instance.LogError("ShippingAuditPage", $"揀貨單 {masNo} GetOrderByMasNo 訂單 JSON 日誌序列化失敗", ex);
                //}

                // 將資料附加到當前上下文以便追蹤變更
                if (_currentOrderM != null)
                {
                    //1.查詢託運單PDF路徑
                    var splitPdfPath = await GetShippingLabelPdfAsync(_currentOrderM.Cs_Ref);
                    if (_currentOrderM.TranspotChannel != TranspotChannel.賣家宅配.ToString())
                    {
                        if (string.IsNullOrEmpty(splitPdfPath))
                        {
                            LogService.Instance.LogInfo("ShippingAuditPage", $"找不到訂單 {_currentOrderM.Cs_Ref} 的託運單PDF檔案 {splitPdfPath}");
                            MessageBox.Show($"找不到訂單 {_currentOrderM.Cs_Ref} 的託運單PDF檔案", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (!File.Exists(splitPdfPath))
                        {
                            LogService.Instance.LogInfo("ShippingAuditPage", $"找不到訂單 {_currentOrderM.Cs_Ref} 的託運單PDF檔案 {splitPdfPath}");
                            MessageBox.Show($"託運單PDF檔案不存在: {splitPdfPath}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }

                    lblMemo.Content = "備註 : " + _currentOrderM.Remark;
                    if (!string.IsNullOrEmpty(_currentOrderM.Excp_Remark))
                    {
                        cmbErrorReason.SelectedValue = _currentOrderM.Excp_Remark;
                    }
                    
                    //揀貨單狀態檢核
                    var error = "";
                    if (Setting.AccountType == Enums.AccountTypeEnum.User && _currentOrderM.Status == Enums.OrderStatus.AbnormalSend.ToString())
                    {
                        error = "此單據狀態 : 異常處理送出";
                    }
                    if (_currentOrderM.Status == Enums.OrderStatus.FinishAll.ToString())
                    {
                        error = "此單據狀態 : 完全出貨";
                    }
                    if (_currentOrderM.Status == Enums.OrderStatus.FinishPart.ToString())
                    {
                        error = "此單據狀態 : 部份出貨";
                    }
                    if (_currentOrderM.Status == Enums.OrderStatus.Deleted.ToString())
                    {
                        error = "此單據狀態 : 已刪單";
                    }

                    if (!string.IsNullOrEmpty(error))
                    {
                        LogService.Instance.LogError("ShippingAuditPage", $"揀貨單狀態檢核 = {error}");

                        txtBarCode.Text = error;
                        txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                        txtMas_No.SelectAll();
                        return;
                    }

                    var entry = _context.Entry(_currentOrderM);
                    if (entry.State == EntityState.Detached)
                    {
                        _context.Attach(_currentOrderM);
                        entry.State = EntityState.Unchanged;
                    }
                }
                if (_currentOrderDetails != null)
                {
                    foreach (var detail in _currentOrderDetails)
                    {
                        var entry = _context.Entry(detail);
                        if (entry.State == EntityState.Detached)
                        {
                            _context.Attach(detail);
                            entry.State = EntityState.Unchanged;
                        }
                    }
                }

                if (_currentOrderM == null)
                {
                    LogService.Instance.LogError("ShippingAuditPage", $"找不到揀貨單號 = {masNo}");

                    //MessageBox.Show($"找不到揀貨單號 {masNo} 的訂單資料", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    txtBarCode.Text = $"找不到揀貨單號 {masNo}";
                    txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                    lblMemo.Content = "備註 : " + Setting.MachineNo;
                    ClearOrderDisplay();
                    txtMas_No.SelectAll();
                    txtMas_No.Focus();
                    return;
                }

                txtBarCode.Text = "";
                txtBarCode.Foreground = System.Windows.Media.Brushes.Black;

                // 更新UI顯示訂單資訊
                UpdateOrderDisplay();
                
                // 延遲恢復原始備註
                //await Task.Delay(2000);
                //lblMemo.Content = "備註 : " + Setting.MachineNo;
                txtMas_No.IsReadOnly = true;
                txtMas_No.Background = System.Windows.Media.Brushes.LightGray;
                txtBarCode.IsReadOnly = false;
                txtBarCode.Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("Transparent"));
                txtBarCode.Focus();

            }
            catch (Exception ex)
            {
                string error = $"處理揀貨單號時發生錯誤 = {ex.Message}";                
                LogService.Instance.LogError("ShippingAuditPage", error);

                MessageBox.Show(error, "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                lblMemo.Content = "備註 : " + Setting.MachineNo;
                txtMas_No.Focus();
            }
            finally
            {
            }
        }

        private void UpdateOrderDisplay()
        {
            if (_currentOrderM != null)
            {
                // 更新總出貨數量
                int totalQty = _currentOrderDetails?.Sum(od => od.Stk_Qty) ?? 0;
                lblTotal.Content = totalQty.ToString();
                
                // 更新已檢核數量（這裡可以根據實際業務邏輯調整）
                int scannedQty = _currentOrderDetails?.Sum(od => od.Stk_Scanned_Qty) ?? 0;
                lblBarcoding.Content = scannedQty.ToString();

                // 更新託運單號（假設從 OrderM 的某個欄位取得）
                // 這裡需要根據實際的資料結構調整
                lblShippingNumber.Content = _currentOrderM.Cs_Ref;
                
                // 更新發票號碼（假設從 OrderM 的某個欄位取得）
                // 這裡需要根據實際的資料結構調整
                lblInvoiceNo.Content = _currentOrderM.InvoiceNos ?? "";
                
                // 更新所有 OrderDetail 的 IsMinusEnabled 屬性
                UpdateOrderDetailsMinusEnabled();
                
                // 更新DataGrid顯示訂單明細
                if (_currentOrderDetails != null)
                {
                    // 排序：當出貨數量 = 檢核數量時，移到最下方
                    var completedItems = _currentOrderDetails.Where(od => od.Stk_Qty == od.Stk_Scanned_Qty).ToList();
                    var incompleteItems = _currentOrderDetails.Where(od => od.Stk_Qty != od.Stk_Scanned_Qty).ToList();
                    // 合併：未完成的項目在前，已完成的項目在後
                    var sortedOrderDetails = incompleteItems.Concat(completedItems).ToList();
                    dgBarCoding.ItemsSource = sortedOrderDetails;
                }
                else
                {
                    dgBarCoding.ItemsSource = null;
                }

                // 更新DataGrid視覺效果
                //UpdateDataGridVisuals();

                UpdateControls_ScanningProduct();
                
                // 更新重印按鈕狀態
                UpdateReprintButtonsState();
            }
        }

        private void ShippingAuditPage_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.F1:
                    // 完成出貨功能
                    e.Handled = true;
                    btnFinish_Click(sender, e);
                    break;
                case Key.F9:
                    // 異常處理送出功能
                    e.Handled = true;
                    // 這裡可以添加異常處理的邏輯
                    MessageBox.Show("異常處理送出功能", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;
                case Key.F2:
                    // 重新開始功能
                    e.Handled = true;
                    ResetForNewOrder();
                    break;
            }
        }

        private void ResetForNewOrder()
        {
            // 重置揀貨單號輸入框
            txtMas_No.IsReadOnly = false;
            txtMas_No.Background = System.Windows.Media.Brushes.White;
            txtMas_No.Clear();
            txtMas_No.Focus();
            
            // 清空商品條碼輸入框並重置顏色
            txtBarCode.Clear();
            txtBarCode.Foreground = System.Windows.Media.Brushes.Black;
            
            // 重置異常原因下拉選單
            cmbErrorReason.SelectedIndex = 0;
            
            // 清空顯示
            ClearOrderDisplay();
            
            // 重置所有項目的處理狀態
            if (_currentOrderDetails != null)
            {
                foreach (var item in _currentOrderDetails)
                {
                    item.SetProcessingStatus(false);
                }
            }
        }

        private bool IsAllProductsScanned()
        {
            if (_currentOrderDetails == null) return false;
            
            return _currentOrderDetails.All(od => od.Stk_Scanned_Qty >= od.Stk_Qty);
        }

        //異常處理送出 F1 / 完成出貨 F1
        private async void btnFinish_Click(object sender, RoutedEventArgs e)
        {
            // 根據總出貨數量和已檢核數量比較來顯示不同訊息
            int totalQty = _currentOrderDetails?.Sum(od => od.Stk_Qty) ?? 0;
            int scannedQty = _currentOrderDetails?.Sum(od => od.Stk_Scanned_Qty) ?? 0;

            ////檢核 : 一般帳號 and 異常處理送出 (totalQty != scannedQty)
            //if (Setting.AccountType == AccountTypeEnum.User && totalQty != scannedQty && cmbErrorReason.SelectedIndex == 0)
            //{
            //    MessageBox.Show("[異常處理] 送出，請選擇異常原因", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            //    return;
            //}
            ////檢核 : 管理者帳號 and 異常處理送出 (Status = AbnormalSend)
            //if (Setting.AccountType == AccountTypeEnum.Admin && _currentOrderM.Status == Enums.OrderStatus.AbnormalSend.ToString() && cmbErrorReason.SelectedIndex == 0)
            //{
            //    MessageBox.Show("[異常處理] 出貨，請選擇異常原因", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            //    return;
            //}

            //未全數出貨都要傳「異常原因」
            if (totalQty != scannedQty && cmbErrorReason.SelectedIndex == 0)
            {
                MessageBox.Show("未全數出貨，請選擇異常原因", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            //應稅一張發票(運費歸應稅明細)，免稅一張發票；99901 歸應稅、99902 歸免稅（無實體條碼，完成出貨時自動帶入）
            //匯入資料TaxType(應稅:1，免稅:3)
            //取出發票號碼需要確認是否 lock table
            //取出發票號碼後，判斷發票號碼是否重複

            //開出應稅發票
            //Tax_Type  = 1 
            //取出 Skt_Scanned_Qty > 0
            //運費／99901／99902：條碼 999 開頭且長度<7（運費另需品名含「運費」；99901/99902 依代碼）

            //開出免稅發票
            //Tax_Type  = 3
            //取出 Skt_Scanned_Qty > 0

            try
            {
                // 顯示全域載入動畫
                LoadingService.ShowGlobalLoading("出貨單據產生中...");
                // 測試轉圈圈效果 - 等待 1 秒
                await Task.Delay(1000);

                var error = await CheckDbDataStatus();
                if (!string.IsNullOrEmpty(error))
                {
                    throw new Exception(error);
                }
            }
            catch (Exception ex)
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
                MessageBox.Show($"出貨時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                LogService.Instance.LogInfo("ShippingAuditPage", $"出貨單據產生中... {btnFinish.Content.ToString()}");

                // 使用 Transaction 機制更新資料庫
                //跨境發票(已經在蝦皮列印)雖然新增入檔，但是在這裡只列印明細聯，且不上傳金財通
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 更新 OrderM.Status = FinishAll、AbnormalSend、FinishPart
                    UpdateOrderStatus_Finish();

                    _currentOrderM.UpdatedBy = Setting.Account;
                    _currentOrderM.UpdatedTime = DateTime.Now;

                    //不是異常處理送出
                    if (_currentOrderM.Status != Enums.OrderStatus.AbnormalSend.ToString())
                    {
                        // 更新運費／99901／99902 等無實體條碼品項之掃描數量
                        await _orderDetailService.UpdateShippingFeeScannedQtyAsync(_context, _currentOrderM.Id);

                        // 呼叫 OrderMService 取得應稅和免稅資料集
                        var (taxedItems1, taxFreeItems2) = await _orderMService.GetOrderDetailsByTaxTypeAsync(_currentOrderM.Mas_No);

                        // 判斷要開出幾張「須正式配號」的發票（本國零元不占用字軌；跨境維持原邏輯）
                        var invoiceTotalQty = 0;
                        var isCrossBorderOrder = !string.IsNullOrEmpty(_currentOrderM.Cross_Border) && _currentOrderM.Cross_Border == "跨境";
                        if (isCrossBorderOrder)
                        {
                            if (taxedItems1.Count > 0) { invoiceTotalQty++; }
                            if (taxFreeItems2.Count > 0) { invoiceTotalQty++; }
                        }
                        else
                        {
                            if (taxedItems1.Count > 0 && PosInvoiceService.SumOrderDetailInvoiceAmount(taxedItems1) != 0)
                                invoiceTotalQty++;
                            if (taxFreeItems2.Count > 0 && PosInvoiceService.SumOrderDetailInvoiceAmount(taxFreeItems2) != 0)
                                invoiceTotalQty++;
                        }

                        // 呼叫 InvoiceRangeService 取得當期發票統計資訊
                        var (totalQuantity, usedQuantity, lastSafetyQty) = await _invoiceRangeService.GetCurrentPeriodStatisticsAsync();
                        if (invoiceTotalQty > (totalQuantity - usedQuantity))
                        {
                            // 隱藏全域載入動畫
                            LoadingService.HideGlobalLoading();

                            LogService.Instance.LogError("ShippingAuditPage", $"發票數量不足，invoiceTotalQty={invoiceTotalQty.ToString()}，totalQuantity={totalQuantity.ToString()}，usedQuantity={usedQuantity.ToString()}");
                            txtBarCode.Text = "發票數量不足";
                            txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                            txtBarCode.SelectAll();
                            txtBarCode.Focus();
                            return;
                        }

                        //出貨單號 : 工作站 + 西元年月日時分秒毫秒
                        var shipmentNo = Setting.MachineNo + DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        LogService.Instance.LogInfo("ShippingAuditPage", $"出貨單號={shipmentNo}");

                        (bool Success, List<string> OfficialInvoiceNos, List<string> PrintInvoiceNos, string ErrorMessage) invoiceResult =
                            (false, new List<string>(), new List<string>(), string.Empty);

                        //開出發票 - 應稅發票(taxtype=1)、免稅發票(taxtype=3)
                        invoiceResult = await _posInvoiceService.CreateInvoicesAsync(
                                                                    _context,
                                                                    _currentOrderM,
                                                                    taxedItems1,
                                                                    taxFreeItems2,
                                                                    shipmentNo,
                                                                    _currentOrderM.Mas_No);

                        if (!invoiceResult.Success)
                        {
                            if (string.IsNullOrEmpty(_currentOrderM.Cross_Border) || _currentOrderM.Cross_Border.ToLower() == "null")
                            {
                                LogService.Instance.LogError("ShippingAuditPage", $"開立發票失敗:{invoiceResult.ErrorMessage}");
                                txtBarCode.Text = $"開立發票失敗：{invoiceResult.ErrorMessage}";
                            }
                            else
                            {
                                //跨境訂單
                                LogService.Instance.LogError("ShippingAuditPage", $"訂單資料處理失敗:{invoiceResult.ErrorMessage}");
                                txtBarCode.Text = $"訂單資料處理失敗：{invoiceResult.ErrorMessage}";
                            }

                            txtBarCode.Foreground = System.Windows.Media.Brushes.Red;
                            txtBarCode.SelectAll();
                            txtBarCode.Focus();
                            return;
                        }

                        if (string.IsNullOrEmpty(_currentOrderM.Cross_Border) || _currentOrderM.Cross_Border.ToLower() == "null")
                        {
                            // 更新 OrderM 的發票號碼欄位（僅正式配號；零元內部號不寫入）
                            if (invoiceResult.OfficialInvoiceNos.Count > 0)
                            {
                                _currentOrderM.InvoiceNos = string.Join(" / ", invoiceResult.OfficialInvoiceNos);
                                LogService.Instance.LogInfo("ShippingAuditPage", $"開立發票號碼:{_currentOrderM.InvoiceNos}");
                            }
                        }

                        _currentOrderM.ShipmentNo = shipmentNo;

                        // 標記實體為已修改
                        _context.Entry(_currentOrderM).State = EntityState.Modified;

                        // 確保變更被追蹤
                        _context.ChangeTracker.DetectChanges();

                        // 儲存變更
                        await _context.SaveChangesAsync();

                        // 提交 Transaction
                        await transaction.CommitAsync();

                        // 產生發票開立的txt檔案（零元僅列印明細聯，不上傳金財通、不印證明聯）
                        if (invoiceResult.Success && invoiceResult.PrintInvoiceNos.Count > 0)
                        {
                            try
                            {
                                var fileExportService = new FileExportService();
                                bool hasSuccess = false;
                                foreach (string invoiceNo in invoiceResult.PrintInvoiceNos)
                                {
                                    var trimmedNo = invoiceNo.Trim();
                                    var posInvForUpload = _context.PosInvoice.AsNoTracking()
                                        .FirstOrDefault(p => p.InvoiceNo == trimmedNo);
                                    var skipOfficialInvoiceFile = posInvForUpload != null && (
                                        posInvForUpload.TotalAmt == 0
                                        || (!string.IsNullOrEmpty(posInvForUpload.Cross_Border)
                                            && (posInvForUpload.Cross_Border == "跨境" || posInvForUpload.Cross_Border == "零元")));

                                    try
                                    {
                                        if (!skipOfficialInvoiceFile)
                                        {
                                            // 依序產生上傳發票檔案
                                            string filePath = await fileExportService.GenerateTxtFileAsync(
                                                UploadFileType.Pos_Invoice,
                                                Setting.SellerBan,
                                                trimmedNo,
                                                ""
                                            );
                                            LogService.Instance.LogInfo("ShippingAuditPage", $"產生上傳發票檔案: {filePath}");
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        // 記錄個別發票的錯誤，但繼續處理其他發票
                                        LogService.Instance.LogError("ShippingAuditPage", $"產生上傳發票檔案失敗: {ex.Message}");
                                    }

                                    try
                                    {
                                        // 呼叫 ComposeInvoiceTxt 產生發票列印檔
                                        var (success, errorMessage) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt(trimmedNo, PrintInvoiceType.Invoice, _currentOrderM.Mas_No);
                                        if (success)
                                        {
                                            hasSuccess = success;
                                            LogService.Instance.LogInfo("ShippingAuditPage", $"產生發票列印檔成功");
                                        }
                                        else 
                                        {
                                            LogService.Instance.LogError("ShippingAuditPage", $"產生發票列印檔失敗: {errorMessage}");
                                        }
                                        
                                    }
                                    catch (Exception ex)
                                    {
                                        // 記錄個別發票的錯誤，但繼續處理其他發票
                                        LogService.Instance.LogError("ShippingAuditPage", $"產生發票列印檔失敗: {ex.Message}");
                                    }
                                }

                                if (hasSuccess)
                                {
                                    //使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
                                    PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ExecutePrintInvoiceProcess();
                                }
                            }
                            catch (Exception ex)
                            {
                                // 檔案列印失敗，檔案產生失敗不影響主要業務流程，只記錄錯誤
                                LogService.Instance.LogError("ShippingAuditPage", $"出貨時發生錯誤: {ex.Message}");
                            }
                        }

                        //產生ERP回饋檔
                        try
                        {
                            var (success, filePath, errorMessage) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.GenerateFeedbackCsv(_currentOrderM.Mas_No);
                            LogService.Instance.LogInfo("ShippingAuditPage", $"產生ERP回饋檔: {filePath}");

                            if (!success)
                            {
                                // 記錄錯誤但不中斷流程
                                LogService.Instance.LogError("ShippingAuditPage", $"產生ERP回饋檔失敗: {errorMessage}");
                            }
                            else
                            {
                                // 更新ERP回饋狀態
                                try
                                {
                                    await _orderMService.UpdateErpFeedBackStatusAsync(_currentOrderM.Mas_No);
                                    LogService.Instance.LogInfo("ShippingAuditPage", $"更新ERP回饋狀態: {_currentOrderM.Mas_No}");
                                }
                                catch (Exception ex)
                                {
                                    // 更新狀態失敗不影響主要業務流程，只記錄錯誤
                                    LogService.Instance.LogError("ShippingAuditPage", $"更新ERP回饋狀態時發生異常: {ex.Message}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // 檔案產生失敗不影響主要業務流程，只記錄錯誤
                            LogService.Instance.LogError("ShippingAuditPage", $"產生ERP回饋檔時發生異常: {ex.Message}");
                        }

                        // 列印託運單PDF
                        try
                        {
                            if (_currentOrderM != null && !string.IsNullOrEmpty(_currentOrderM.Cs_Ref))
                            {
                                if (_currentOrderM.TranspotChannel != TranspotChannel.賣家宅配.ToString())
                                {
                                    var printSuccess = await PrintShippingLabelPdfAsync(_currentOrderM.Cs_Ref, _currentOrderM.TranspotChannel);
                                    if (printSuccess)
                                    {
                                        //System.Diagnostics.Debug.WriteLine($"成功列印託運單PDF: {_currentOrderM.Cs_Ref}");
                                        LogService.Instance.LogInfo("ShippingAuditPage", $"成功列印託運單PDF: {_currentOrderM.Cs_Ref}");
                                    }
                                    else
                                    {
                                        //System.Diagnostics.Debug.WriteLine($"列印託運單PDF失敗: {_currentOrderM.Cs_Ref}");
                                        LogService.Instance.LogError("ShippingAuditPage", $"列印託運單PDF失敗: {_currentOrderM.Cs_Ref}");
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // 記錄錯誤但不中斷流程                                
                            LogService.Instance.LogError("ShippingAuditPage", $"列印託運單PDF時發生錯誤: {ex.Message}");
                        }
                    }
                    else
                    {
                        // 標記實體為已修改
                        _context.Entry(_currentOrderM).State = EntityState.Modified;

                        // 確保變更被追蹤
                        _context.ChangeTracker.DetectChanges();

                        // 儲存變更
                        await _context.SaveChangesAsync();

                        // 提交 Transaction
                        await transaction.CommitAsync();
                    }

                    if (totalQty == scannedQty)
                    {
                        txtBarCode.Text = $"完全出貨：{_currentOrderM.Mas_No}";
                    }
                    else
                    {
                        if (Setting.AccountType == AccountTypeEnum.User)
                        {
                            txtBarCode.Text = $"異常處理送出：{_currentOrderM.Mas_No}";
                        }
                        else
                        {
                            txtBarCode.Text = $"部份出貨：{_currentOrderM.Mas_No}";
                        }
                    }

                    // 載入發票統計資訊
                    await LoadInvoiceStatistics();

                    // 更新所有 OrderDetail 的 IsMinusEnabled 屬性
                    UpdateOrderDetailsMinusEnabled();

                    cmbErrorReason.IsEnabled = false;
                    btnFinish.IsEnabled = false;
                    btnFinish.Background = System.Windows.Media.Brushes.LightGray;

                    txtBarCode.IsReadOnly = true;
                    txtBarCode.Foreground = System.Windows.Media.Brushes.Black;
                    txtBarCode.Background = System.Windows.Media.Brushes.LightGray;

                    txtMas_No.IsReadOnly = false;
                    txtMas_No.Background = System.Windows.Media.Brushes.White;
                    txtMas_No.Focus();
                    txtMas_No.SelectAll();

                    // 更新重印按鈕狀態
                    UpdateReprintButtonsState();
                }
                catch (Exception ex)
                {
                    // 回滾 Transaction
                    await transaction.RollbackAsync();
                    throw new Exception($"完成出貨時發生錯誤：{ex.Message}");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("ShippingAuditPage", $"完成出貨時發生錯誤: {ex.Message}");
                MessageBox.Show($"完成出貨時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
                txtMas_No.Focus();
                txtMas_No.SelectAll();
            }
        }
        
        //檢查目前資料庫內資料的狀態 (避免同時兩人同時作業，產生兩筆發票)
        private async Task<string> CheckDbDataStatus()
        {
            var error = "";

            try
            {
                // 調用服務取得訂單資料
                string masNo = txtMas_No.Text?.Trim();
                _orderMService = new OrderMService(_context);
                var result = await _orderMService.GetOrderByMasNoAsync(masNo, true);
                //result.OrderM;
              
                //揀貨單狀態檢核              
                if (Setting.AccountType == Enums.AccountTypeEnum.User && result.OrderM.Status == Enums.OrderStatus.AbnormalSend.ToString())
                {
                    error = "此單據狀態 : 異常處理送出";
                }
                if (result.OrderM.Status == Enums.OrderStatus.FinishAll.ToString())
                {
                    error = "此單據狀態 : 完全出貨";
                }
                if (result.OrderM.Status == Enums.OrderStatus.FinishPart.ToString())
                {
                    error = "此單據狀態 : 部份出貨";
                }
                if (result.OrderM.Status == Enums.OrderStatus.Deleted.ToString())
                {
                    error = "此單據狀態 : 已刪單";
                }
            }
            catch (Exception ex)
            {
            }
            
            return error;
        }

        private void PageHeaderControl_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            Utility.ClosePage(this);
        }

        private void DataGrid_CopyMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgBarCoding.CurrentCell != null)
                {
                    var cell = dgBarCoding.CurrentCell;
                    string textToCopy = "";
                    
                    // 首先尝试从单元格内容获取文本
                    var cellContent = cell.Column.GetCellContent(cell.Item);
                    
                    if (cellContent != null)
                    {
                        // 如果是 TextBox，获取选中的文本或全部文本
                        if (cellContent is TextBox textBox)
                        {
                            textToCopy = textBox.SelectedText;
                            if (string.IsNullOrEmpty(textToCopy))
                            {
                                textToCopy = textBox.Text;
                            }
                        }
                        // 如果是 TextBlock，获取选中的文本或全部文本
                        else if (cellContent is TextBlock textBlock)
                        {
                            textToCopy = textBlock.Text;
                        }
                        // 如果是其他类型，尝试获取 Content 或 ToString()
                        else
                        {
                            textToCopy = cellContent.ToString();
                        }
                    }
                    
                    // 如果无法从单元格内容获取，尝试从绑定获取
                    if (string.IsNullOrEmpty(textToCopy))
                    {
                        var textColumn = cell.Column as System.Windows.Controls.DataGridTextColumn;
                        if (textColumn != null && textColumn.Binding != null && cell.Item != null)
                        {
                            // 将 BindingBase 转换为 Binding 以访问 Path 属性
                            if (textColumn.Binding is System.Windows.Data.Binding binding)
                            {
                                var bindingPath = binding.Path.Path;
                                if (!string.IsNullOrEmpty(bindingPath))
                                {
                                    var property = cell.Item.GetType().GetProperty(bindingPath);
                                    if (property != null)
                                    {
                                        var value = property.GetValue(cell.Item);
                                        if (value != null)
                                        {
                                            textToCopy = value.ToString();
                                        }
                                    }
                                }
                            }
                        }
                        // 对于序號列，从 DataGridRow.Header 获取
                        else if (cell.Column.Header?.ToString() == "序號")
                        {
                            var row = dgBarCoding.ItemContainerGenerator.ContainerFromItem(cell.Item) as System.Windows.Controls.DataGridRow;
                            if (row != null && row.Header != null)
                            {
                                textToCopy = row.Header.ToString();
                            }
                        }
                    }
                    
                    // 如果还是无法获取，尝试从 DataGridCell 获取
                    if (string.IsNullOrEmpty(textToCopy))
                    {
                        var cellElement = dgBarCoding.CurrentCell.Column.GetCellContent(dgBarCoding.CurrentCell.Item);
                        if (cellElement != null)
                        {
                            // 查找 TextBox 或 TextBlock 子元素
                            var textBox = FindVisualChild<TextBox>(cellElement);
                            if (textBox != null)
                            {
                                textToCopy = textBox.SelectedText;
                                if (string.IsNullOrEmpty(textToCopy))
                                {
                                    textToCopy = textBox.Text;
                                }
                            }
                            else
                            {
                                var textBlock = FindVisualChild<TextBlock>(cellElement);
                                if (textBlock != null)
                                {
                                    textToCopy = textBlock.Text;
                                }
                            }
                        }
                    }
                    
                    if (!string.IsNullOrEmpty(textToCopy))
                    {
                        Clipboard.SetText(textToCopy);
                    }
                }
            }
            catch (Exception ex)
            {
                // 静默处理错误，不显示消息框
                System.Diagnostics.Debug.WriteLine($"复制失败: {ex.Message}");
            }
        }

        private static T FindVisualChild<T>(DependencyObject obj) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(obj, i);
                if (child != null && child is T)
                {
                    return (T)child;
                }
                else
                {
                    T childOfChild = FindVisualChild<T>(child);
                    if (childOfChild != null)
                        return childOfChild;
                }
            }
            return null;
        }

        private void UpdateControls_ScanningProduct()
        {
            if (_currentOrderM == null || _currentOrderDetails == null) return;

            cmbErrorReason.IsEnabled = true;
            int totalQty = _currentOrderDetails.Sum(od => od.Stk_Qty);
            int scannedQty = _currentOrderDetails.Sum(od => od.Stk_Scanned_Qty);

            if (scannedQty >= totalQty)
            {
                btnFinish.Content = "完全出貨 F1";
                btnFinish.IsEnabled = true;
                btnFinish.Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F7941E"));
            }
            else
            {
                if (scannedQty == 0)
                {
                    if (Setting.AccountType == Enums.AccountTypeEnum.User)
                    {
                        btnFinish.Content = "異常處理送出 F1";
                    }
                    else
                    {
                        btnFinish.Content = "部份出貨 F1";
                    }
                    btnFinish.IsEnabled = false;
                    btnFinish.Background = System.Windows.Media.Brushes.LightGray;
                }
                else
                {
                    if (Setting.AccountType == Enums.AccountTypeEnum.User)
                    {
                        btnFinish.Content = "異常處理送出 F1";
                    }
                    else
                    {
                        btnFinish.Content = "部份出貨 F1";
                    }
                    btnFinish.IsEnabled = true;
                    btnFinish.Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F7941E"));
                }
            }
        }

        /// <summary>
        /// 更新訂單狀態 (刷讀商品) - 根據總出貨數量和已檢核總數量比較
        /// </summary>
        private void UpdateOrderStatus_ScanningProduct(int qty)
        {
            if (_currentOrderM == null || _currentOrderDetails == null) return;
            
            int totalQty = _currentOrderDetails.Sum(od => od.Stk_Qty);
            int scannedQty = _currentOrderDetails.Sum(od => od.Stk_Scanned_Qty) + qty;
            
            if (scannedQty >= totalQty)
            {
                _currentOrderM.Status = Enums.OrderStatus.ScanningProductAll.ToString();
            }
            else
            {
                if (scannedQty == 0)
                {
                    _currentOrderM.Status = Enums.OrderStatus.ScanningMasNo.ToString();
                }
                else
                {
                    _currentOrderM.Status = Enums.OrderStatus.ScanningProductPart.ToString();
                }
            }
        }

        /// <summary>
        /// 更新訂單狀態 (結單) - 根據總出貨數量和已檢核總數量比較
        /// </summary>
        private void UpdateOrderStatus_Finish()
        {
            if (_currentOrderM == null || _currentOrderDetails == null) return;

            _currentOrderM.UpdatedBy = Setting.Account;
            _currentOrderM.UpdatedTime = DateTime.Now;

            int totalQty = _currentOrderDetails.Sum(od => od.Stk_Qty);
            int scannedQty = _currentOrderDetails.Sum(od => od.Stk_Scanned_Qty);

            if (Setting.AccountType == Enums.AccountTypeEnum.User)
            {
                //一般帳號
                if (scannedQty >= totalQty)
                {
                    //全部出貨
                    _currentOrderM.Status = Enums.OrderStatus.FinishAll.ToString();//商品全數刷讀完成
                    _currentOrderM.Ship_Staff = Setting.Account;//正常單處理人員
                    _currentOrderM.Ship_Device = Setting.MachineNo;//正常單處理機台
                    _currentOrderM.Ship_Complete_Time = DateTime.Now;//正常單完成時間
                }
                else
                {
                    //異常處理送出
                    _currentOrderM.Status = Enums.OrderStatus.AbnormalSend.ToString();//異常處理送出
                    _currentOrderM.Excp_Remark = cmbErrorReason.SelectedValue.ToString();//異常原因
                    _currentOrderM.Excp_Staff = Setting.Account;//異常單處理人員
                    _currentOrderM.Excp_Device = Setting.MachineNo;//異常單處理機台
                    _currentOrderM.Excp_Apply_Time = DateTime.Now;//申請異常處理時間
                    //清空
                    _currentOrderM.Ship_Staff = null;//正常單處理人員
                    _currentOrderM.Ship_Device = null;//正常單處理機台
                }
            }
            else
            {
                //管理者帳號
                if (scannedQty >= totalQty)
                {
                    _currentOrderM.Status = Enums.OrderStatus.FinishAll.ToString();//商品全數刷讀完成
                    _currentOrderM.Ship_Staff = Setting.Account;//正常單處理人員
                    _currentOrderM.Ship_Device = Setting.MachineNo;//正常單處理機台
                    _currentOrderM.Ship_Complete_Time = DateTime.Now;//正常單完成時間
                }
                else
                {
                    _currentOrderM.Status = Enums.OrderStatus.FinishPart.ToString();//商品部份刷讀完成
                    _currentOrderM.Ship_Staff = Setting.Account;//正常單處理人員
                    _currentOrderM.Ship_Device = Setting.MachineNo;//正常單處理機台
                    _currentOrderM.Ship_Complete_Time = DateTime.Now;//正常單完成時間
                    _currentOrderM.Excp_Remark = cmbErrorReason.SelectedValue.ToString();//異常原因
                }
            }
        }

        /// <summary>
        /// 更新所有 OrderDetail 的 IsMinusEnabled 屬性
        /// </summary>
        private void UpdateOrderDetailsMinusEnabled()
        {
            if (_currentOrderDetails == null || _currentOrderM == null) return;

            // 檢查訂單狀態
            //bool isOrderCompleted = _currentOrderM.Status == Enums.OrderStatus.FinishAll.ToString() || 
            //                       _currentOrderM.Status == Enums.OrderStatus.FinishPart.ToString();

            bool isOrderCompleted = false;

            if (Setting.AccountType == AccountTypeEnum.Admin)
            {
                isOrderCompleted = _currentOrderM.Status == Enums.OrderStatus.FinishAll.ToString() ||
                                   _currentOrderM.Status == Enums.OrderStatus.FinishPart.ToString();
            }
            else
            {
                isOrderCompleted = _currentOrderM.Status == Enums.OrderStatus.FinishAll.ToString() ||
                                   _currentOrderM.Status == Enums.OrderStatus.AbnormalSend.ToString();
            }

            foreach (var orderDetail in _currentOrderDetails)
            {
                // 如果訂單已完成，則隱藏所有 minus 按鈕
                // 如果訂單未完成且已檢核數量 > 0，則顯示 minus 按鈕
                //bool isEnabled = !isOrderCompleted && orderDetail.Stk_Scanned_Qty > 0;
                bool isEnabled = !isOrderCompleted;
                orderDetail.SetMinusEnabled(isEnabled);
            }
        }

        /// <summary>
        /// 播放警告音效
        /// </summary>
        private void PlayAlarmSound()
        {
            try
            {
                // 取得音效檔案的路徑
                string soundPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Utils", "mp3", "alarm1.mp3");
                
                // 檢查檔案是否存在
                if (File.Exists(soundPath))
                {
                    // 使用 MediaPlayer 播放 MP3 音效
                    var mediaPlayer = new MediaPlayer();
                    mediaPlayer.Open(new Uri(soundPath));
                    mediaPlayer.Play();
                    
                    // 播放完成後釋放資源
                    mediaPlayer.MediaEnded += (sender, e) =>
                    {
                        mediaPlayer.Close();
                    };
                }
                else
                {
                    // 如果找不到音效檔案，使用系統音效
                    SystemSounds.Exclamation.Play();
                }
            }
            catch (Exception ex)
            {
                // 如果播放音效失敗，使用系統音效作為備案
                try
                {
                    SystemSounds.Exclamation.Play();
                }
                catch
                {
                    // 如果連系統音效都無法播放，則忽略錯誤
                }
            }
        }

        /// <summary>
        /// 處理 imgMinus 點擊事件 - 減少已檢核數量
        /// </summary>
        /// <param name="sender">事件發送者</param>
        /// <param name="e">滑鼠事件參數</param>
        private async void ImgMinus_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                // 獲取點擊的圖片元素
                if (sender is Image imgMinus)
                {
                    // 獲取對應的 DataContext（OrderDetail）
                    if (imgMinus.DataContext is OrderDetail orderDetail)
                    {
                        // 檢查是否還有可減少的數量
                        if (orderDetail.Stk_Scanned_Qty <= 0)
                        {
                            MessageBox.Show("已檢核數量已為 0，無法再減少", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        // 使用 Transaction 機制更新資料庫
                        using var transaction = await _context.Database.BeginTransactionAsync();
                        try
                        {
                            // 更新 OrderM.Status - 根據總出貨數量和已檢核總數量比較
                            UpdateOrderStatus_ScanningProduct(-1);

                            // 更新 OrderDetail.Stk_Scanned_Qty = OrderDetail.Stk_Scanned_Qty - 1
                            orderDetail.UpdateScannedQty(orderDetail.Stk_Scanned_Qty - 1);
                            
                            // 更新 OrderDetail.UpdatedBy = Setting.Account
                            orderDetail.UpdatedBy = Setting.Account;
                            orderDetail.UpdatedTime = DateTime.Now;
                            
                            // 更新 OrderM.UpdatedBy = Setting.Account
                            _currentOrderM.UpdatedBy = Setting.Account;
                            
                            // 更新 OrderM.UpdatedTime = 系統時間
                            _currentOrderM.UpdatedTime = DateTime.Now;

                            // 標記實體為已修改
                            _context.Entry(orderDetail).State = EntityState.Modified;
                            
                            // 確保變更被追蹤
                            _context.ChangeTracker.DetectChanges();

                            // 儲存變更
                            await _context.SaveChangesAsync();
                            
                            // 提交 Transaction
                            await transaction.CommitAsync();

                            // 在 txtBarCode 中顯示減少檢核數量的操作
                            txtBarCode.Text = $"{orderDetail.Stk_C} 檢核數量 -1";
                            LogService.Instance.LogInfo("ShippingAuditPage", $"商品條碼 {orderDetail.Stk_C} 檢核數量 -1");
                            //txtBarCode.Foreground = System.Windows.Media.Brushes.Blue;
                            txtBarCode.SelectAll();
                            txtBarCode.Focus();

                            // 更新顯示
                            UpdateOrderDisplay();
                            UpdateDataGridVisuals();
                            //UpdateControls_ScanningProduct();

                            // 播放成功音效（可選）
                            // SystemSounds.Asterisk.Play();
                        }
                        catch (Exception ex)
                        {
                            // 回滾 Transaction
                            await transaction.RollbackAsync();
                            LogService.Instance.LogError("ShippingAuditPage", $"商品條碼 {orderDetail.Stk_C} 檢核數量 -1，發生錯誤:{ex.Message}");
                            throw new Exception($"商品條碼 {orderDetail.Stk_C} 檢核數量 -1，發生錯誤:{ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"減少已檢核數量時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 更新重印按鈕狀態
        /// </summary>
        private void UpdateReprintButtonsState()
        {
            bool canReprint = false;
            
            // 檢查是否可以重印：DataGrid有資料且訂單狀態為完成
            if (dgBarCoding.ItemsSource != null && _currentOrderM != null)
            {
                canReprint = _currentOrderM.Status == Enums.OrderStatus.FinishAll.ToString() || 
                             _currentOrderM.Status == Enums.OrderStatus.FinishPart.ToString();
            }
            
            // 更新重印託運單按鈕狀態
            btnReprintShipping.IsEnabled = canReprint;
            if (canReprint)
            {
                btnReprintShipping.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#305545"));
            }
            else
            {
                btnReprintShipping.Background = System.Windows.Media.Brushes.LightGray;
            }
            
            // 更新重印發票按鈕狀態
            btnReprintInvoice.IsEnabled = canReprint;
            if (canReprint)
            {
                btnReprintInvoice.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#305545"));
            }
            else
            {
                btnReprintInvoice.Background = System.Windows.Media.Brushes.LightGray;
            }
        }

        /// <summary>
        /// 重印託運單按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件發送者</param>
        /// <param name="e">路由事件參數</param>
        private async void btnReprintShipping_Click(object sender, RoutedEventArgs e)
        {
            // 取得託運單號
            string shippingNumber = lblShippingNumber.Content?.ToString() ?? "";
            
            // 檢查託運單號是否為空值
            if (string.IsNullOrEmpty(shippingNumber))
            {
                MessageBox.Show("沒有託運單可以重印", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // 顯示確認對話框，串接託運單號
            string confirmMessage = $"確認要重印託運單嗎？{shippingNumber}";
                
            MessageBoxResult result = MessageBox.Show(confirmMessage, "確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            // 如果用戶選擇"否"，直接返回
            if (result == MessageBoxResult.No)
            {
                return;
            }

            // 列印託運單PDF
            try
            {
                if (_currentOrderM != null && !string.IsNullOrEmpty(_currentOrderM.Cs_Ref))
                {
                    if (_currentOrderM.TranspotChannel != TranspotChannel.賣家宅配.ToString())
                    {
                        var printSuccess = await PrintShippingLabelPdfAsync(_currentOrderM.Cs_Ref, _currentOrderM.TranspotChannel);
                        if (printSuccess)
                        {
                            //System.Diagnostics.Debug.WriteLine($"成功列印託運單PDF: {_currentOrderM.Cs_Ref}");
                            LogService.Instance.LogInfo("ShippingAuditPage", $"成功重印託運單PDF: {_currentOrderM.Cs_Ref}");
                        }
                        else
                        {
                            //System.Diagnostics.Debug.WriteLine($"列印託運單PDF失敗: {_currentOrderM.Cs_Ref}");
                            LogService.Instance.LogError("ShippingAuditPage", $"重印託運單PDF失敗: {_currentOrderM.Cs_Ref}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 記錄錯誤但不中斷流程                                
                LogService.Instance.LogError("ShippingAuditPage", $"列印託運單PDF時發生錯誤: {ex.Message}");
            }
        }

        /// <summary>
        /// 重印發票按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件發送者</param>
        /// <param name="e">路由事件參數</param>
        private async void btnReprintInvoice_Click(object sender, RoutedEventArgs e)
        {
             string invoiceNo = lblInvoiceNo.Content?.ToString() ?? "";
            
            // 檢查發票號碼是否為空值
            if (string.IsNullOrEmpty(invoiceNo))
            {
                MessageBox.Show("沒有發票號碼可以重印", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // 顯示確認對話框，串接發票號碼
            string confirmMessage = $"確認要重印發票號碼嗎？{invoiceNo}";

            MessageBoxResult result = MessageBox.Show(confirmMessage, "確認", MessageBoxButton.YesNo, MessageBoxImage.Question);

            // 如果用戶選擇"否"，直接返回
            if (result == MessageBoxResult.No)
            {
                return;
            }

            // 檢查用戶權限並顯示相應訊息
            if (Setting.AccountType == AccountTypeEnum.User)
            {
                // 一般帳號需要管理員登入驗證
                var adminLoginWindow = new AdminLoginWindow();
                bool? loginResult = adminLoginWindow.ShowDialog();
                
                if (loginResult != true)
                {
                    return;
                }
            }

            //重印發票號碼 : 管理者帳號 / 一般帳號 (通過管理者輸入帳密)
            try
            {
                // Step1: 分割發票號碼（可能有多筆發票號碼，用逗號分隔）
                string[] invoiceNumbers = invoiceNo.Split(',', StringSplitOptions.RemoveEmptyEntries);

                // Step2: 迴圈處理每個發票號碼
                bool hasSuccess = false;
                foreach (string singleInvoiceNo in invoiceNumbers)
                {
                    string trimmedInvoiceNo = singleInvoiceNo.Trim(); // 移除前後空白

                    if (!string.IsNullOrEmpty(trimmedInvoiceNo))
                    {
                        LogService.Instance.LogInfo("ShippingAuditPage", $"重印發票: {trimmedInvoiceNo}");
                        var (success, errorMessage) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt(trimmedInvoiceNo, PrintInvoiceType.Invoice, _currentOrderM.Mas_No);
                        if (success)
                        {
                            hasSuccess = success;
                        }
                    }
                }

                if (hasSuccess)
                {
                    //使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
                    PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ExecutePrintInvoiceProcess();
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.LogError("ShippingAuditPage", $"重印發票時發生錯誤: {ex.Message}");
                // 記錄錯誤但不中斷流程
                MessageBox.Show($"重印發票時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgBarCoding_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }


        /// <summary>
        /// 列印託運單PDF
        /// </summary>
        /// <param name="orderNo">訂單號碼</param>
        /// <param name="transpotChannel">運輸通路</param>
        /// <returns>列印是否成功</returns>
        private async Task<bool> PrintShippingLabelPdfAsync(string orderNo, string transpotChannel)
        {
            try
            {
                //1.查詢託運單PDF路徑
                var splitPdfPath = await GetShippingLabelPdfAsync(orderNo);
                if (string.IsNullOrEmpty(splitPdfPath))
                {
                    MessageBox.Show($"找不到訂單 {orderNo} 的託運單PDF檔案", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                // splitPdfPath
                if (!File.Exists(splitPdfPath))
                {
                    MessageBox.Show($"託運單PDF檔案不存在: {splitPdfPath}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                // 2. 根據運輸通路選擇印表機
                var printerName = Utility.GetPrinterByTranspotChannel(transpotChannel);

                if (string.IsNullOrEmpty(printerName))
                {
                    MessageBox.Show($"不支援的運輸通路: {transpotChannel}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                // 3. 列印PDF
                return await Utility.PrintPdfFileAsync(splitPdfPath, printerName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"列印託運單PDF時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private async Task<string> GetShippingLabelPdfAsync(string orderNo)
        {
            try
            {
                // 1. 查詢託運單PDF路徑
                using (var splitPdfService = new SplitPdfService())
                {
                    return await splitPdfService.GetShippingLabelPdfPathAsync(orderNo, DateTime.Today);
                }
            }
            catch (Exception ex)
            {                
                return "";
            }
        }

        /// <summary>
        /// 使用指定印表機列印PDF檔案
        /// </summary>
        /// <param name="pdfPath">PDF檔案路徑</param>
        /// <param name="printerName">印表機名稱</param>
        /// <returns>列印是否成功</returns>
        //private async Task<bool> PrintPdfFileAsync(string pdfPath, string printerName)
        //{
        //    try
        //    {
        //        using (var document = PdfiumViewer.PdfDocument.Load(pdfPath))
        //        {
        //            using (var printDoc = document.CreatePrintDocument())
        //            {
        //                printDoc.PrinterSettings.PrinterName = printerName;
        //                printDoc.Print();
        //            }
        //        }
        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show(ex.Message);
        //        return false;
        //    }
        //}

        //private async Task<bool> PrintPdfFileAsync_Test(string pdfPath, string printerName)
        //{
        //    try
        //    {
        //        string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetFileName(pdfPath));
        //        tempPath = Regex.Replace(tempPath, @"(?<!^)(\\\\)", @"\");
        //        //複製到本機 temp folder，再列印
        //        File.Copy(pdfPath, tempPath, true);

        //        // 使用Process.Start來列印PDF
        //        var processInfo = new System.Diagnostics.ProcessStartInfo
        //        {
        //            FileName = tempPath,
        //            Verb = "print",
        //            UseShellExecute = true,
        //            CreateNoWindow = true
        //        };

        //        // 如果指定了印表機，可以通過設定預設印表機來實現
        //        // 這裡使用系統預設的PDF列印方式
        //        var process = System.Diagnostics.Process.Start(processInfo);

        //        if (process != null)
        //        {
        //            // 等待列印完成（可選）
        //            await Task.Delay(2000); // 等待2秒讓列印開始
        //            File.Delete(tempPath);
        //            return true;
        //        }

        //        File.Delete(tempPath);

        //        return false;
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"列印PDF時發生錯誤: {ex.Message}");
        //        return false;
        //    }
        //}
    }
} 