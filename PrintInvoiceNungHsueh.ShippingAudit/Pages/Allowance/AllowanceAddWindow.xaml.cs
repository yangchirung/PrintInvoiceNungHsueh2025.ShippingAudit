using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PrintInvoice.BusinessComponent.Services;
using PosInvoiceModel = PrintInvoice.DataAccess.Models.PosInvoice;
using PosInvoiceDetailModel = PrintInvoice.DataAccess.Models.PosInvoiceDetail;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance
{
    /// <summary>
    /// AllowanceAddWindow.xaml 的互動邏輯
    /// </summary>
    public partial class AllowanceAddWindow : Window
    {
        /// <summary>
        /// 發票號碼
        /// </summary>
        private string InvoiceNo;

        /// <summary>
        /// POS發票服務
        /// </summary>
        private readonly PosInvoiceService _posInvoiceService;

        /// <summary>
        /// 發票主檔資料
        /// </summary>
        private PosInvoiceModel _invoice;

        /// <summary>
        /// 發票明細資料
        /// </summary>
        private List<PosInvoiceDetailModel> _invoiceDetails;

        public AllowanceAddWindow()
        {
            InitializeComponent();
            _posInvoiceService = new PosInvoiceService();
        }

        /// <summary>
        /// 建構函式，接收發票號碼參數
        /// </summary>
        /// <param name="invoiceNumber">發票號碼</param>
        public AllowanceAddWindow(string invoiceNo)
        {
            InitializeComponent();
            InvoiceNo = invoiceNo;
            _posInvoiceService = new PosInvoiceService();
            
            // 綁定按鈕事件
            BindButtonEvents();
            
            // 綁定視窗載入事件
            this.Loaded += Window_Loaded;
        }

        /// <summary>
        /// 綁定按鈕事件
        /// </summary>
        private void BindButtonEvents()
        {
            // 注意：DataGrid 中的編輯按鈕事件已在 XAML 中直接綁定
            // 這裡只需要綁定其他按鈕事件（如果需要動態綁定的話）
            // 目前返回和折讓開立按鈕已在 XAML 中直接綁定事件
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
        /// 編輯商品按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private void BtnEditItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 獲取按鈕所在的DataGridRow
                var button = sender as Button;
                var row = DataGridRow.GetRowContainingElement(button);
                
                if (row != null)
                {
                    // 獲取該行的資料
                    var item = row.Item as AllowanceDetailData;
                    if (item != null)
                    {
                        // 開啟編輯視窗
                        var editWindow = new AllowanceItemEditWindow(item);
                        var result = editWindow.ShowDialog();
                        
                        // 如果使用者確認修改
                        if (result == true && editWindow.UpdatedItemData != null)
                        {
                            // 更新DataGrid中的資料
                            var updatedItem = editWindow.UpdatedItemData;
                            item.UnitPrice = updatedItem.UnitPrice;
                            item.AllowanceAmount = updatedItem.AllowanceAmount;
                            item.InvoiceAmount = updatedItem.InvoiceAmount;
                            item.Remarks = updatedItem.Remarks;
                            
                            // 重新整理DataGrid
                            dgAllowance.Items.Refresh();
                            
                            // 重新計算總折讓金額
                            RecalculateTotalAllowanceAmount();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"編輯商品時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 折讓開立按鈕點擊事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void BtnCreateAllowance_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 驗證發票資料是否存在
                if (_invoice == null || _invoiceDetails == null || _invoiceDetails.Count == 0)
                {
                    MessageBox.Show("發票資料不完整，無法進行折讓開立", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 確認是否要進行折讓開立
                var result = MessageBox.Show(
                    $"確定要對發票號碼 {InvoiceNo} 進行折讓開立嗎？", 
                    "確認折讓開立", 
                    MessageBoxButton.YesNo, 
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }

                // 同步修改後的資料到原始發票明細
                SyncModifiedDataToInvoiceDetails();

                // 驗證折讓金額是否超過允許上限
                var validationResult = await ValidateAllowanceAmount();
                if (!validationResult.IsValid)
                {
                    MessageBox.Show(validationResult.ErrorMessage, "驗證失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // TODO: 生成折讓單號
                var allowanceNo = "A" + DateTime.Now.ToString("yyMMddHHmmssfff");
                _invoice.AllowanceNo = allowanceNo;
                _invoice.AllowanceDate = DateTime.Now;
                lblAllowanceNo.Text = allowanceNo;
                // 設定更新者資訊
                _invoice.UpdatedBy = Utils.CurrentUser.UserName ?? "System";

                foreach (var detail in _invoiceDetails)
                {
                    detail.UpdatedBy = Utils.CurrentUser.UserName ?? "System";
                }

                // 呼叫 PosInvoiceService 的 CreateAllowanceAsync 方法
                var (success, errorMessage) = await _posInvoiceService.CreateAllowanceAsync(_invoice, _invoiceDetails);

                if (success)
                {
                    // 呼叫 ComposeInvoiceTxt 產生折讓列印檔 -> 列印
                    //20260420 註解 : 不產生列印檔，不列印折讓單據
                    //var (success1, errorMessage1) = PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ComposeInvoiceTxt(_invoice.InvoiceNo.Trim(), PrintInvoiceType.Allowance, _invoice.Mas_No);
                    //if (success1)
                    //{
                    //    //使用 Process.Start() 方式執行 PrintInvoice.Printing 來列印發票
                    //    PrintInvoice.BusinessComponent.Utility.InvoiceUtility.ExecutePrintInvoiceProcess();
                    //}

                    MessageBox.Show("折讓開立成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // 折讓開立成功後，隱藏折讓開立按鈕和DataGrid中的編輯按鈕
                    HideButtonsAfterAllowanceCreated();
                }
                else
                {
                    MessageBox.Show($"折讓開立失敗：{errorMessage}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"折讓開立時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 視窗載入完成事件處理
        /// </summary>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadInvoiceDataAsync();
        }

        /// <summary>
        /// 載入發票相關資料
        /// </summary>
        private async Task LoadInvoiceDataAsync()
        {
            if (!string.IsNullOrEmpty(InvoiceNo))
            {
                try
                {
                    // 呼叫 PosInvoiceService 的 GetInvoiceByInvoiceNo 方法取得發票資料
                    var (invoice, details) = _posInvoiceService.GetInvoiceByInvoiceNo(InvoiceNo);
                    
                    if (invoice == null)
                    {
                        MessageBox.Show($"找不到發票號碼 {InvoiceNo} 的資料", "查無資料", MessageBoxButton.OK, MessageBoxImage.Warning);
                        this.Close();
                        return;
                    }

                    // 儲存發票資料
                    _invoice = invoice;
                    _invoiceDetails = details;

                    // 設定視窗標題
                    this.Title = $"新增折讓單 - 發票號碼: {InvoiceNo}";
                    
                    // 顯示發票主檔資料
                    DisplayInvoiceData(invoice);
                    
                    // 顯示發票明細資料
                    DisplayInvoiceDetails(details);
                    
                    // 重新計算總折讓金額（初始化時）
                    RecalculateTotalAllowanceAmount();
                    
                    // 顯示折讓限額資訊
                    await DisplayAllowanceLimitInfoAsync();
                    
                    // 檢查是否已經有折讓單號，如果有則隱藏按鈕
                    if (!string.IsNullOrEmpty(invoice.AllowanceNo))
                    {
                        lblAllowanceNo.Text = invoice.AllowanceNo;
                        HideButtonsAfterAllowanceCreated();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"載入發票資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                }
            }
        }

        /// <summary>
        /// 顯示發票主檔資料
        /// </summary>
        /// <param name="invoice">發票主檔資料</param>
        private void DisplayInvoiceData(PosInvoiceModel invoice)
        {
            // 顯示發票號碼
            lblInvoiceNo.Text = invoice.InvoiceNo;
            
            // 顯示發票日期
            lblInvoiceDate.Text = invoice.InvoiceDate.ToString("yyyy/MM/dd");
            
            // 顯示買方統編
            lblBuyerNo.Text = invoice.BuyerBAN ?? "";
            
            // 顯示買方名稱
            lblBuyerName.Text = invoice.BuyerName ?? "";
            
            // 顯示發票金額
            lblTotalAmt.Text = invoice.TotalAmt?.ToString("N2") ?? "0";
            
            // 顯示稅額
            lblTaxAmt.Text = invoice.TaxAmt?.ToString("N2") ?? "0";
            
            // 顯示稅別
            lblTaxType.Text = invoice.TaxType == "1" ? "應稅" : "免稅";
            
            // 顯示折讓金額（預設為發票金額）
            lblAllowanceAmt.Text = invoice.TotalAmt?.ToString("N2") ?? "0";
        }

        /// <summary>
        /// 顯示發票明細資料
        /// </summary>
        /// <param name="details">發票明細資料</param>
        private void DisplayInvoiceDetails(List<PosInvoiceDetailModel> details)
        {
            var allowanceDetails = details.Select(detail => new AllowanceDetailData
            {
                ProductCode = detail.ItemID ?? "",
                ProductName = detail.ItemName ?? "",
                Quantity = detail.Qty?.ToString("N2") ?? "0",
                UnitPrice = detail.UnitPrice?.ToString("N2") ?? "0",
                AllowanceAmount = detail.TotalAmt?.ToString("N2") ?? "0", // 初始折讓金額等於發票金額
                InvoiceAmount = detail.TotalAmt?.ToString("N2") ?? "0",
                Remarks = detail.Remark ?? "",
                IsSelected = true, // 預設為勾選狀態
                CanEdit = true // 初始狀態可以編輯
            }).ToList();

            dgAllowance.ItemsSource = allowanceDetails;
        }

        /// <summary>
        /// 生成折讓單號
        /// </summary>
        /// <returns>折讓單號</returns>
        private string GenerateAllowanceNo()
        {
            // TODO: 實作折讓單號生成邏輯
            // 目前使用簡單的時間戳記格式
            return $"A{DateTime.Now:yyyyMMddHHmmsshhh}";
        }

        /// <summary>
        /// 重新計算總折讓金額
        /// </summary>
        private void RecalculateTotalAllowanceAmount()
        {
            try
            {
                var allowanceDetails = dgAllowance.ItemsSource as List<AllowanceDetailData>;
                if (allowanceDetails != null)
                {
                    decimal totalAmount = 0;
                    foreach (var item in allowanceDetails)
                    {
                        // 只計算被勾選的項目
                        if (item.IsSelected && decimal.TryParse(item.AllowanceAmount, out decimal amount))
                        {
                            totalAmount += amount;
                        }
                    }
                    
                    // 更新總折讓金額顯示
                    lblAllowanceAmt.Text = totalAmount.ToString("N2");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重新計算總折讓金額時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 同步修改後的資料到原始發票明細
        /// </summary>
        private void SyncModifiedDataToInvoiceDetails()
        {
            try
            {
                var allowanceDetails = dgAllowance.ItemsSource as List<AllowanceDetailData>;
                if (allowanceDetails != null && _invoiceDetails != null)
                {
                    // 計算主檔總金額
                    decimal totalAmtM = 0;
                    foreach (var allowanceItem in allowanceDetails)
                    {
                        if (allowanceItem.IsSelected && decimal.TryParse(allowanceItem.AllowanceAmount, out decimal allowanceAmount))
                        {
                            totalAmtM += allowanceAmount;
                        }
                    }
                    
                    // 計算主檔銷售額和稅額
                    decimal salesAmtM = 0;
                    decimal taxAmtM = 0;
                    decimal freeTaxSalesAmt = 0;
                    
                    if (_invoice.TaxType == "1") // 應稅
                    {
                        salesAmtM = Math.Round(totalAmtM / 1.05m, 0, MidpointRounding.AwayFromZero);
                        taxAmtM = totalAmtM - salesAmtM;
                    }
                    else if (_invoice.TaxType == "3") // 免稅
                    {
                        freeTaxSalesAmt = totalAmtM;
                    }

                    // 同步每個明細的修改資料
                    decimal accumulatedTaxAmount = 0; // 累積的稅額，用於處理稅差
                    var selectedDetails = new List<PosInvoiceDetailModel>();
                    var tempDetails = new List<(PosInvoiceDetailModel detail, decimal allowanceAmount, decimal salesAmt, decimal taxAmt)>();
                    
                    // 第一階段：計算所有明細的基本稅額
                    for (int i = 0; i < allowanceDetails.Count && i < _invoiceDetails.Count; i++)
                    {
                        var allowanceItem = allowanceDetails[i];
                        var invoiceDetail = _invoiceDetails[i];
                        
                        // 只處理被勾選的項目
                        if (allowanceItem.IsSelected)
                        {
                            // 更新單價
                            if (decimal.TryParse(allowanceItem.UnitPrice, out decimal unitPrice))
                            {
                                invoiceDetail.UnitPrice = unitPrice;
                            }
                            
                            // 更新折讓金額
                            if (decimal.TryParse(allowanceItem.AllowanceAmount, out decimal allowanceAmount))
                            {
                                invoiceDetail.TotalAmt = allowanceAmount;
                                
                                // 根據稅別計算明細的銷售額和稅額
                                if (_invoice.TaxType == "3") // 免稅
                                {
                                    invoiceDetail.FreeTaxSalesAmt = allowanceAmount;
                                    invoiceDetail.TaxAmt = 0;
                                    selectedDetails.Add(invoiceDetail);
                                }
                                else if (_invoice.TaxType == "1") // 應稅
                                {
                                    var salesAmtDetail = Math.Round(allowanceAmount / 1.05m, 0, MidpointRounding.AwayFromZero);
                                    var taxAmtDetail = allowanceAmount - salesAmtDetail;
                                    
                                    // 暫存明細資料，稍後處理稅差
                                    tempDetails.Add((invoiceDetail, allowanceAmount, salesAmtDetail, taxAmtDetail));
                                    accumulatedTaxAmount += taxAmtDetail;
                                }
                            }
                            
                            // 更新備註
                            invoiceDetail.Remark = allowanceItem.Remarks;
                        }
                    }
                    
                    // 第二階段：處理應稅明細的稅差
                    if (_invoice.TaxType == "1" && tempDetails.Count > 0)
                    {
                        // 計算稅差
                        decimal taxDifference = taxAmtM - accumulatedTaxAmount;
                        
                        if (Math.Abs(taxDifference) > 0.01m) // 如果有稅差
                        {
                            // 找到 TotalAmt 最大的明細
                            var maxAmountDetail = tempDetails.OrderByDescending(x => x.allowanceAmount).First();
                            var maxAmountIndex = tempDetails.IndexOf(maxAmountDetail);
                            
                            // 重新計算所有應稅明細
                            for (int i = 0; i < tempDetails.Count; i++)
                            {
                                var (detail, allowanceAmount, salesAmt, taxAmt) = tempDetails[i];
                                
                                if (i == maxAmountIndex)
                                {
                                    // 最大金額的明細：調整稅額以處理稅差
                                    detail.SalesAmt = salesAmt;
                                    detail.TaxAmt = taxAmt + taxDifference;
                                }
                                else
                                {
                                    // 其他明細：正常計算
                                    detail.SalesAmt = salesAmt;
                                    detail.TaxAmt = taxAmt;
                                }
                                
                                selectedDetails.Add(detail);
                            }
                        }
                        else
                        {
                            // 沒有稅差，正常處理
                            foreach (var (detail, allowanceAmount, salesAmt, taxAmt) in tempDetails)
                            {
                                detail.SalesAmt = salesAmt;
                                detail.TaxAmt = taxAmt;
                                selectedDetails.Add(detail);
                            }
                        }
                    }
                    
                    // 更新發票主檔的總金額、銷售額和稅額
                    _invoice.TotalAmt = totalAmtM;
                    _invoice.SalesAmt = salesAmtM;
                    _invoice.TaxAmt = taxAmtM;
                    _invoice.FreeTaxSalesAmt = freeTaxSalesAmt;
                    
                    // 只保留勾選的明細
                    _invoiceDetails = selectedDetails;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"同步修改資料時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// DataGrid 載入行事件 - 設置序號
        /// </summary>
        private void DgAllowance_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            // 設置行標題為序號（從1開始）
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        /// <summary>
        /// CheckBox 勾選狀態變更事件
        /// </summary>
        /// <param name="sender">事件來源</param>
        /// <param name="e">事件參數</param>
        private async void CheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            // 重新計算總折讓金額
            RecalculateTotalAllowanceAmount();
            
            // 更新折讓限額資訊顯示
            await DisplayAllowanceLimitInfoAsync();
        }

        /// <summary>
        /// 折讓開立成功後隱藏相關按鈕
        /// </summary>
        private void HideButtonsAfterAllowanceCreated()
        {
            try
            {
                // 隱藏折讓開立按鈕
                var createAllowanceButton = this.FindName("btnCreateAllowance") as Button;
                if (createAllowanceButton != null)
                {
                    createAllowanceButton.Visibility = Visibility.Collapsed;
                }

                // 隱藏DataGrid中的編輯按鈕
                var allowanceDetails = dgAllowance.ItemsSource as List<AllowanceDetailData>;
                if (allowanceDetails != null)
                {
                    // 設定所有明細為不可編輯
                    foreach (var detail in allowanceDetails)
                    {
                        detail.CanEdit = false;
                    }
                    
                    // 重新整理DataGrid以觸發樣式更新
                    dgAllowance.Items.Refresh();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"隱藏按鈕時發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 驗證折讓金額是否超過允許上限
        /// </summary>
        /// <returns>驗證結果</returns>
        private async Task<(bool IsValid, string ErrorMessage)> ValidateAllowanceAmount()
        {
            try
            {
                if (string.IsNullOrEmpty(InvoiceNo))
                {
                    return (false, "發票號碼不能為空");
                }

                // 取得目前要開立的折讓總金額
                var currentAllowanceAmount = 0m;
                var allowanceDetails = dgAllowance.ItemsSource as List<AllowanceDetailData>;
                if (allowanceDetails != null)
                {
                    foreach (var item in allowanceDetails)
                    {
                        if (item.IsSelected && decimal.TryParse(item.AllowanceAmount, out decimal amount))
                        {
                            currentAllowanceAmount += amount;
                        }
                    }
                }

                // 直接從資料庫查詢原始發票金額 (State=1)，不依賴可能已改變的 _invoice 變數
                var originalInvoiceTotalAmt = await GetOriginalInvoiceTotalAmountAsync(InvoiceNo);
                if (originalInvoiceTotalAmt == null)
                {
                    return (false, "找不到原始發票資料");
                }

                // 取得該發票號碼已開立的折讓總金額 (State=4)
                var existingAllowancesSum = await GetExistingAllowancesSumAsync(InvoiceNo);

                // 計算可用的折讓上限
                var allowableAmount = originalInvoiceTotalAmt.Value - existingAllowancesSum;

                // 驗證目前要開立的折讓金額是否超過上限
                if (currentAllowanceAmount > allowableAmount)
                {
                    var errorMessage = $"折讓金額不能超過允許上限！\n" +
                                     $"原始發票金額：{originalInvoiceTotalAmt.Value:N2}\n" +
                                     $"已開立折讓總額：{existingAllowancesSum:N2}\n" +
                                     $"可開立折讓上限：{allowableAmount:N2}\n" +
                                     $"目前要開立金額：{currentAllowanceAmount:N2}";
                    
                    return (false, errorMessage);
                }

                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, $"驗證折讓金額時發生錯誤：{ex.Message}");
            }
        }

        /// <summary>
        /// 取得指定發票號碼的原始發票總金額 (State=1)
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <returns>原始發票總金額，如果找不到則返回 null</returns>
        private async Task<decimal?> GetOriginalInvoiceTotalAmountAsync(string invoiceNo)
        {
            try
            {
                // 直接從資料庫查詢原始發票資料 (State=1)
                var originalInvoice = await Task.Run(() =>
                {
                    using (var context = new PrintInvoice.DataAccess.ShippingAuditContext())
                    {
                        return context.PosInvoice
                            .Where(x => x.InvoiceNo == invoiceNo && x.State == 1)
                            .Select(x => x.TotalAmt)
                            .FirstOrDefault();
                    }
                });

                return originalInvoice;
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢原始發票資料時發生錯誤：{ex.Message}", ex);
            }
        }

        /// <summary>
        /// 取得指定發票號碼已開立的折讓總金額
        /// </summary>
        /// <param name="invoiceNo">發票號碼</param>
        /// <returns>已開立的折讓總金額</returns>
        private async Task<decimal> GetExistingAllowancesSumAsync(string invoiceNo)
        {
            try
            {
                // 查詢該發票號碼已開立的所有折讓單 (State=4)
                var existingAllowances = await Task.Run(() =>
                {
                    using (var context = new PrintInvoice.DataAccess.ShippingAuditContext())
                    {
                        return context.PosInvoice
                            .Where(x => x.InvoiceNo == invoiceNo && x.State == 4)
                            .Select(x => x.TotalAmt ?? 0)
                            .ToList();
                    }
                });

                return existingAllowances.Sum();
            }
            catch (Exception ex)
            {
                throw new Exception($"查詢已開立折讓資料時發生錯誤：{ex.Message}", ex);
            }
        }

        /// <summary>
        /// 顯示折讓限額資訊
        /// </summary>
        private async Task DisplayAllowanceLimitInfoAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(InvoiceNo))
                {
                    return;
                }

                // 直接從資料庫查詢原始發票金額 (State=1)，不依賴可能已改變的 _invoice 變數
                var originalInvoiceTotalAmt = await GetOriginalInvoiceTotalAmountAsync(InvoiceNo);
                if (originalInvoiceTotalAmt == null)
                {
                    return; // 如果找不到原始發票資料，不顯示限額資訊
                }

                // 取得該發票號碼已開立的折讓總金額
                var existingAllowancesSum = await GetExistingAllowancesSumAsync(InvoiceNo);

                // 計算可用的折讓上限
                var allowableAmount = originalInvoiceTotalAmt.Value - existingAllowancesSum;

                // 更新視窗標題，顯示折讓限額資訊
                var titleInfo = $"新增折讓單 - 發票號碼: {InvoiceNo}";
                if (existingAllowancesSum > 0)
                {
                    titleInfo += $" (已開立折讓: {existingAllowancesSum:N2}, 可用額度: {allowableAmount:N2})";
                }
                else
                {
                    titleInfo += $" (可用額度: {allowableAmount:N2})";
                }
                
                this.Title = titleInfo;
            }
            catch (Exception ex)
            {
                // 如果查詢失敗，不影響主要功能，僅記錄錯誤
                System.Diagnostics.Debug.WriteLine($"顯示折讓限額資訊時發生錯誤：{ex.Message}");
            }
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
    }

    /// <summary>
    /// 折讓明細資料模型
    /// </summary>
    public class AllowanceDetailData : INotifyPropertyChanged
    {
        private bool _canEdit;
        private bool _isSelected = true; // 預設為勾選狀態
        
        private string _productCode;
        private string _productName;
        private string _quantity;
        private string _unitPrice;
        private string _allowanceAmount;
        private string _invoiceAmount;
        private string _remarks;

        public string ProductCode 
        { 
            get => _productCode; 
            set 
            { 
                _productCode = value; 
                OnPropertyChanged(nameof(ProductCode)); 
            } 
        }
        
        public string ProductName 
        { 
            get => _productName; 
            set 
            { 
                _productName = value; 
                OnPropertyChanged(nameof(ProductName)); 
            } 
        }
        
        public string Quantity 
        { 
            get => _quantity; 
            set 
            { 
                _quantity = value; 
                OnPropertyChanged(nameof(Quantity)); 
            } 
        }
        
        public string UnitPrice 
        { 
            get => _unitPrice; 
            set 
            { 
                _unitPrice = value; 
                OnPropertyChanged(nameof(UnitPrice)); 
            } 
        }
        
        public string AllowanceAmount 
        { 
            get => _allowanceAmount; 
            set 
            { 
                _allowanceAmount = value; 
                OnPropertyChanged(nameof(AllowanceAmount)); 
            } 
        }
        
        public string InvoiceAmount 
        { 
            get => _invoiceAmount; 
            set 
            { 
                _invoiceAmount = value; 
                OnPropertyChanged(nameof(InvoiceAmount)); 
            } 
        }
        
        public string Remarks 
        { 
            get => _remarks; 
            set 
            { 
                _remarks = value; 
                OnPropertyChanged(nameof(Remarks)); 
            } 
        }
        
        /// <summary>
        /// 是否勾選
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }
        
        /// <summary>
        /// 是否可以編輯
        /// </summary>
        public bool CanEdit
        {
            get => _canEdit;
            set
            {
                if (_canEdit != value)
                {
                    _canEdit = value;
                    OnPropertyChanged(nameof(CanEdit));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }


}
