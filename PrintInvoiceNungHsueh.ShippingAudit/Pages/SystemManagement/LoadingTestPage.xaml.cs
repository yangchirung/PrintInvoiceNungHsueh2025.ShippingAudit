using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PrintInvoiceNungHsueh.ShippingAudit.Services;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// LoadingTestPage.xaml 的互動邏輯
    /// </summary>
    public partial class LoadingTestPage : Page
    {
        public LoadingTestPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 顯示載入動畫
        /// </summary>
        private void BtnShowLoading_Click(object sender, RoutedEventArgs e)
        {
            string message = txtLoadingMessage.Text.Trim();
            if (string.IsNullOrEmpty(message))
                message = "處理中...";

            LoadingService.ShowLoading(this as Page, message);
        }

        /// <summary>
        /// 隱藏載入動畫
        /// </summary>
        private void BtnHideLoading_Click(object sender, RoutedEventArgs e)
        {
            LoadingService.HideLoading();
        }

        /// <summary>
        /// 顯示全域載入動畫
        /// </summary>
        private void BtnShowGlobalLoading_Click(object sender, RoutedEventArgs e)
        {
            string message = txtLoadingMessage.Text.Trim();
            if (string.IsNullOrEmpty(message))
                message = "全域處理中...";

            LoadingService.ShowGlobalLoading(message);
        }

        /// <summary>
        /// 隱藏全域載入動畫
        /// </summary>
        private void BtnHideGlobalLoading_Click(object sender, RoutedEventArgs e)
        {
            LoadingService.HideGlobalLoading();
        }

        /// <summary>
        /// 測試 3 秒延遲的非同步操作
        /// </summary>
        private async void BtnAsyncTest1_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入動畫
                LoadingService.ShowLoading(this as Page, "執行 3 秒延遲測試...");

                // 模擬耗時操作
                await Task.Delay(3000);

                // 更新結果
                txtResult.Text = $"3 秒延遲測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏載入動畫
                LoadingService.HideLoading();
            }
        }

        /// <summary>
        /// 測試 5 秒延遲的非同步操作
        /// </summary>
        private async void BtnAsyncTest2_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入動畫
                LoadingService.ShowLoading(this as Page, "執行 5 秒延遲測試...");

                // 模擬耗時操作
                await Task.Delay(5000);

                // 更新結果
                txtResult.Text = $"5 秒延遲測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏載入動畫
                LoadingService.HideLoading();
            }
        }

        /// <summary>
        /// 全域載入測試 1 - 3 秒延遲
        /// </summary>
        private async void BtnGlobalAsyncTest1_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示全域載入動畫
                LoadingService.ShowGlobalLoading("全域執行 3 秒延遲測試...");

                // 模擬耗時操作
                await Task.Delay(3000);

                // 更新結果
                txtResult.Text = $"全域 3 秒延遲測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"全域測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
            }
        }

        /// <summary>
        /// 全域載入測試 2 - 5 秒延遲
        /// </summary>
        private async void BtnGlobalAsyncTest2_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示全域載入動畫
                LoadingService.ShowGlobalLoading("全域執行 5 秒延遲測試...");

                // 模擬耗時操作
                await Task.Delay(5000);

                // 更新結果
                txtResult.Text = $"全域 5 秒延遲測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"全域測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
            }
        }

        /// <summary>
        /// 使用便捷方法測試 1
        /// </summary>
        private async void BtnConvenientTest1_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = await LoadingService.ExecuteWithLoadingAsync(
                    this as Page,
                    async () =>
                    {
                        // 模擬耗時操作
                        await Task.Delay(2000);
                        return $"便捷方法測試 1 完成！時間：{DateTime.Now:HH:mm:ss}";
                    },
                    "便捷方法測試 1 執行中..."
                );

                txtResult.Text = result;
            }
            catch (Exception ex)
            {
                txtResult.Text = $"便捷方法測試 1 失敗：{ex.Message}";
            }
        }

        /// <summary>
        /// 使用便捷方法測試 2
        /// </summary>
        private async void BtnConvenientTest2_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadingService.ExecuteWithLoadingAsync(
                    this as Page,
                    async () =>
                    {
                        // 模擬多步驟操作
                        LoadingService.UpdateLoadingMessage("步驟 1：初始化...");
                        await Task.Delay(1000);

                        LoadingService.UpdateLoadingMessage("步驟 2：處理資料...");
                        await Task.Delay(1500);

                        LoadingService.UpdateLoadingMessage("步驟 3：完成處理...");
                        await Task.Delay(500);
                    },
                    "便捷方法測試 2 開始..."
                );

                txtResult.Text = $"便捷方法測試 2 完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"便捷方法測試 2 失敗：{ex.Message}";
            }
        }

        /// <summary>
        /// 使用全域便捷方法測試
        /// </summary>
        private async void BtnGlobalConvenientTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadingService.ExecuteWithGlobalLoadingAsync(
                    async () =>
                    {
                        // 模擬多步驟操作
                        LoadingService.UpdateGlobalLoadingMessage("全域步驟 1：初始化...");
                        await Task.Delay(1000);

                        LoadingService.UpdateGlobalLoadingMessage("全域步驟 2：處理資料...");
                        await Task.Delay(1500);

                        LoadingService.UpdateGlobalLoadingMessage("全域步驟 3：完成處理...");
                        await Task.Delay(500);
                    },
                    "全域便捷方法測試開始..."
                );

                txtResult.Text = $"全域便捷方法測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"全域便捷方法測試失敗：{ex.Message}";
            }
        }

        /// <summary>
        /// 訊息更新測試
        /// </summary>
        private async void BtnUpdateMessageTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示載入動畫
                LoadingService.ShowLoading(this as Page, "開始訊息更新測試...");

                // 模擬多步驟操作，每步更新訊息
                for (int i = 1; i <= 5; i++)
                {
                    await Task.Delay(1000);
                    LoadingService.UpdateLoadingMessage($"步驟 {i}/5：處理中...");
                }

                txtResult.Text = $"訊息更新測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"訊息更新測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏載入動畫
                LoadingService.HideLoading();
            }
        }

        /// <summary>
        /// 全域訊息更新測試
        /// </summary>
        private async void BtnGlobalUpdateMessageTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 顯示全域載入動畫
                LoadingService.ShowGlobalLoading("開始全域訊息更新測試...");

                // 模擬多步驟操作，每步更新訊息
                for (int i = 1; i <= 5; i++)
                {
                    await Task.Delay(1000);
                    LoadingService.UpdateGlobalLoadingMessage($"全域步驟 {i}/5：處理中...");
                }

                txtResult.Text = $"全域訊息更新測試完成！時間：{DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"全域訊息更新測試失敗：{ex.Message}";
            }
            finally
            {
                // 隱藏全域載入動畫
                LoadingService.HideGlobalLoading();
            }
        }

        /// <summary>
        /// 錯誤處理測試
        /// </summary>
        private async void BtnErrorTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadingService.ExecuteWithLoadingAsync(
                    this as Page,
                    async () =>
                    {
                        // 顯示載入動畫
                        LoadingService.UpdateLoadingMessage("準備觸發錯誤...");
                        await Task.Delay(1000);

                        // 故意觸發異常
                        throw new InvalidOperationException("這是一個測試異常，用於驗證錯誤處理機制");
                    },
                    "錯誤處理測試中..."
                );
            }
            catch (Exception ex)
            {
                txtResult.Text = $"錯誤處理測試完成！捕獲到異常：{ex.Message}\n載入動畫應該已經正確隱藏。";
            }
        }

        /// <summary>
        /// 全域錯誤處理測試
        /// </summary>
        private async void BtnGlobalErrorTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadingService.ExecuteWithGlobalLoadingAsync(
                    async () =>
                    {
                        // 顯示全域載入動畫
                        LoadingService.UpdateGlobalLoadingMessage("準備觸發全域錯誤...");
                        await Task.Delay(1000);

                        // 故意觸發異常
                        throw new InvalidOperationException("這是一個全域測試異常，用於驗證全域錯誤處理機制");
                    },
                    "全域錯誤處理測試中..."
                );
            }
            catch (Exception ex)
            {
                txtResult.Text = $"全域錯誤處理測試完成！捕獲到異常：{ex.Message}\n全域載入動畫應該已經正確隱藏。";
            }
        }
    }
}

