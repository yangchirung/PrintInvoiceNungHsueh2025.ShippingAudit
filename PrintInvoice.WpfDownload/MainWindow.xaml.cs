using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using PrintInvoice.WpfDownload.Models;
using PrintInvoice.WpfDownload.Services;

namespace PrintInvoice.WpfDownload;

public partial class MainWindow : Window
{
    private readonly UpdateDownloadService _downloadService = new();
    private List<UpdateFileItem> _filesToUpdate = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // 執行完整更新流程
        await FullUpdateModeAsync();
    }

    /// <summary>
    /// 完整更新模式：顯示 UI 並執行更新流程
    /// </summary>
    private async Task FullUpdateModeAsync()
    {
        // 先顯示「正在檢查更新…」
        TxtMessage.Text = "正在檢查更新…";        

        // 同時開始「檢查更新」與「等待 1 秒」這兩件事
        var checkTask = _downloadService.GetFilesToUpdateAsync();
        await Task.Delay(TimeSpan.FromSeconds(1));

        try
        {
            // 等待檢查更新完成
            _filesToUpdate = await checkTask;

            if (_filesToUpdate == null || _filesToUpdate.Count == 0)
            {
                // 沒有檔案要更新：改成顯示「目前為最新版本，無需更新。」再停留 1 秒
                TxtMessage.Text = "目前為最新版本，無需更新。";
                await Task.Delay(TimeSpan.FromSeconds(1));
                
                // 寫入標記檔：無需更新
                WriteFlagFile("0");
                
                await RunClientExecuteAndCloseAsync();
                return;
            }

            // ✅ 情境 1：有檔案要更新 - 顯示兩個按鈕
            TxtMessage.Text = $"共有 {_filesToUpdate.Count} 個檔案需要更新。";
            BtnStartUpdate.Visibility = Visibility.Visible;      // 顯示 [開始更新]
            BtnSkipUpdate.Visibility = Visibility.Visible;       // 顯示 [直接進入系統]
            ProgressBar.Visibility = Visibility.Visible;
            ProgressBar.Value = 0;
        }
        catch (Exception ex)
        {
            // ✅ 情境 2：檢查更新發生錯誤 - 顯示錯誤訊息和 [直接進入系統] 按鈕
            TxtMessage.Text = $"檢查更新時發生錯誤：{ex.Message}";
            
            // 寫入標記檔：無需更新
            WriteFlagFile("0");
            
            // 顯示 [直接進入系統] 按鈕，讓使用者可以選擇進入系統
            BtnSkipUpdate.Visibility = Visibility.Visible;
        }
    }

    private async void BtnStartUpdate_OnClick(object sender, RoutedEventArgs e)
    {
        // 顯示「正在更新…」
        TxtMessage.Text = "正在更新…";

        BtnStartUpdate.Visibility = Visibility.Collapsed;
        BtnSkipUpdate.Visibility = Visibility.Collapsed;         // 隱藏 [直接進入系統]
        TxtCurrentFile.Visibility = Visibility.Visible;
        ProgressBar.Visibility = Visibility.Visible;
        ProgressBar.Value = 0;

        var progress = new Progress<DownloadProgress>(p =>
        {
            _dispatcher.Invoke(() =>
            {
                TxtCurrentFile.Text = $"正在更新：{p.CurrentFileName}";
                ProgressBar.Value = p.Percent;
            });
        });

        try
        {
            await _downloadService.DownloadAndApplyUpdatesAsync(_filesToUpdate, progress);
            TxtMessage.Text = "更新完成。";

            // 更新完成後寫入標記檔：無需更新
            WriteFlagFile("0");

            await RunClientExecuteAndCloseAsync();
        }
        catch (Exception ex)
        {
            // 記錄詳細錯誤到日誌
            System.Diagnostics.Debug.WriteLine($"更新失敗：{ex}");
            
            TxtMessage.Text = $"更新失敗：{ex.Message}";
            WriteFlagFile("0");
            
            // 重新顯示按鈕
            BtnStartUpdate.Visibility = Visibility.Visible;
            BtnSkipUpdate.Visibility = Visibility.Visible;
            
            // 可選：隱藏進度相關 UI
            TxtCurrentFile.Visibility = Visibility.Collapsed;
            ProgressBar.Value = 0;
        }
    }

    private async void BtnSkipUpdate_Click(object sender, RoutedEventArgs e)
    {
        // 寫入標記檔：無需更新
        WriteFlagFile("0");

        // 直接啟動主程式
        await RunClientExecuteAndCloseAsync();
    }

    /// <summary>
    /// 寫入標記檔
    /// </summary>
    /// <param name="value">"1" 表示需要再次檢查更新，"0" 表示無需更新</param>
    private void WriteFlagFile(string value)
    {
        try
        {
            var basePath = AppDomain.CurrentDomain.BaseDirectory;
            var flagFilePath = Path.Combine(basePath, "update_check.flag");
            File.WriteAllText(flagFilePath, value);
        }
        catch
        {
            // 寫入失敗時靜默處理
        }
    }

    private async Task RunClientExecuteAndCloseAsync()
    {
        var exe = UpdateDownloadService.GetClientExecute();
        if (string.IsNullOrWhiteSpace(exe)) exe = "PrintInvoiceNungHsueh.ShippingAudit.exe";
        var basePath = AppDomain.CurrentDomain.BaseDirectory;
        var fullPath = Path.Combine(basePath, exe);
        if (!Path.IsPathRooted(exe))
            fullPath = Path.GetFullPath(Path.Combine(basePath, exe));

        //await Task.Delay(300);

        try
        {
            // 啟動主程式
            Process.Start(new ProcessStartInfo
            {
                FileName = fullPath,
                UseShellExecute = true,
                WorkingDirectory = basePath
            });
        }
        catch
        {
            // 若啟動失敗仍關閉視窗
        }

        Application.Current.Shutdown();
    }
}
