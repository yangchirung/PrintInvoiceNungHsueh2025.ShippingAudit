using System.Windows;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// PdfSplitFileEditWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PdfSplitFileEditWindow : Window
    {
        private readonly int _id;
        private readonly string _transpotChannel;
        private readonly DateTime _splitDate;
        private readonly string _originalFileName;
        private readonly string _splitFileName;
        private readonly string _filePath;
        private readonly string _cs_Ref;

        public PdfSplitFileEditWindow()
        {
            InitializeComponent();
        }

        public PdfSplitFileEditWindow(int id, string transpotChannel, DateTime splitDate, string originalFileName, string splitFileName, string filePath, string cs_Ref) : this()
        {
            _id = id;
            _transpotChannel = transpotChannel;
            _splitDate = splitDate;
            _originalFileName = originalFileName;
            _splitFileName = splitFileName;
            _filePath = filePath;
            _cs_Ref = cs_Ref;

            // 設置視窗標題
            this.Title = $"託運單檔名編輯 - {_splitFileName}";
            
            // 初始化顯示
            InitializeDisplay();
            txtCs_Ref.Focus();
        }

        private void InitializeDisplay()
        {
            // 顯示傳入的 SplitFileName 參數
            SplitFileName.Text = _splitFileName;
            // 顯示傳入的 TranspotChannel 參數
            lblTranspotChannel.Content = _transpotChannel + "_";
            // 顯示傳入的 Cs_Ref 參數
            txtCs_Ref.Text = _cs_Ref;
            
            // 載入 PDF 內容
            LoadPdfContent();
        }

        private async void LoadPdfContent()
        {
            try
            {
                // 驗證路徑是否有效
                //if (string.IsNullOrEmpty(_filePath))
                //{
                //    await ShowErrorMessage("檔案路徑為空");
                //    return;
                //}

                // 檢查路徑格式和有效性
                //bool isUncPath = _filePath.StartsWith(@"\\");
                //bool isLocalPath = System.IO.Path.IsPathRooted(_filePath) && !isUncPath;
                
                //if (!isUncPath && !isLocalPath)
                //{
                //    await ShowErrorMessage($"無效的檔案路徑格式: {_filePath}");
                //    return;
                //}
                
                // 檢查路徑是否包含無效字符
                //char[] invalidChars = System.IO.Path.GetInvalidPathChars();
                //if (_filePath.IndexOfAny(invalidChars) >= 0)
                //{
                //    await ShowErrorMessage($"檔案路徑包含無效字符: {_filePath}");
                //    return;
                //}

                // 檢查檔案是否存在
                //if (!System.IO.File.Exists(_filePath))
                //{
                //    string pathType = isUncPath ? "UNC" : "本地";
                //    await ShowErrorMessage($"{pathType} 檔案不存在: {_filePath}");
                //    return;
                //}

                // 檢查檔案副檔名是否為 PDF
                //string extension = System.IO.Path.GetExtension(_filePath).ToLower();
                //if (extension != ".pdf")
                //{
                //    await ShowErrorMessage($"檔案不是 PDF 格式: {_filePath}");
                //    return;
                //}

                // 確保 WebView2 已初始化
                if (PdfViewer.CoreWebView2 == null)
                {
                    await PdfViewer.EnsureCoreWebView2Async();
                }

                //// 修復路徑替換問題
                //string newFilePath;
                //if (!string.IsNullOrEmpty(Setting.SplitPdfFilePath) && !string.IsNullOrEmpty(Setting.SplitPdfSharedFolder))
                //{
                //    // 標準化路徑分隔符，避免反斜線問題
                //    string normalizedOriginalPath = Setting.SplitPdfFilePath.Replace('/', '\\').TrimEnd('\\');
                //    string normalizedSharedPath = Setting.SplitPdfSharedFolder.Replace('/', '\\').TrimEnd('\\');
                //    string normalizedFilePath = _filePath.Replace('/', '\\');
                    
                //    newFilePath = normalizedFilePath.Replace(normalizedOriginalPath, normalizedSharedPath);
                    
                //    // 清理路徑中的雙反斜線問題
                //    newFilePath = CleanPath(@newFilePath);
                //}
                //else
                //{
                //    newFilePath = _filePath;
                //}

                //// 建立正確的 file:// URI
                ////string fileUri = @"file://172.19.1.93/SplitPdfSharedFolder/20251015/Seven_Eleven_250905NU3PW43V.pdf";
                //string fileUri = @"file:/" + newFilePath.Replace("\\", "/");

                string fileUri = ReplacePathToUri(_filePath);

                // 顯示除錯資訊
                //System.Diagnostics.Debug.WriteLine($"路徑類型: {(isUncPath ? "UNC" : "本地")}");
                //System.Diagnostics.Debug.WriteLine($"原始路徑: {_filePath}");
                //System.Diagnostics.Debug.WriteLine($"SplitPdfFilePath: {Setting.SplitPdfFilePath}");
                //System.Diagnostics.Debug.WriteLine($"SplitPdfSharedFolder: {Setting.SplitPdfSharedFolder}");
                //System.Diagnostics.Debug.WriteLine($"轉換後路徑: {newFilePath}");
                //System.Diagnostics.Debug.WriteLine($"最終 URI: {fileUri}");

                // 使用 WebView2 導航到 PDF
                PdfViewer.CoreWebView2.Navigate(fileUri);
            }
            catch (Exception ex)
            {
                await ShowErrorMessage($"載入 PDF 時發生錯誤: {ex.Message}", ex);
            }
        }

        private string ReplacePathToUri(string _filePath)
        {
            // 修復路徑替換問題
            string newFilePath;
            if (!string.IsNullOrEmpty(Setting.SplitPdfFilePath) && !string.IsNullOrEmpty(Setting.SplitPdfSharedFolder))
            {
                // 標準化路徑分隔符，避免反斜線問題
                string normalizedOriginalPath = Setting.SplitPdfFilePath.Replace('/', '\\').TrimEnd('\\');
                string normalizedSharedPath = Setting.SplitPdfSharedFolder.Replace('/', '\\').TrimEnd('\\');
                string normalizedFilePath = _filePath.Replace('/', '\\');

                newFilePath = normalizedFilePath.Replace(normalizedOriginalPath, normalizedSharedPath);

                // 清理路徑中的雙反斜線問題
                newFilePath = CleanPath(@newFilePath);
            }
            else
            {
                newFilePath = _filePath;
            }

            // 建立正確的 file:// URI
            //string fileUri = @"file://172.19.1.93/SplitPdfSharedFolder/20251015/Seven_Eleven_250905NU3PW43V.pdf";
            string fileUri = @"file:/" + newFilePath.Replace("\\", "/");

            var uri = new Uri(fileUri);
            string localWindowsPath = uri.LocalPath;

            return localWindowsPath;
        }

        private string ReplacePathToWindowsPath(string _filePath)
        {
            // 修復路徑替換問題
            string newFilePath;
            if (!string.IsNullOrEmpty(Setting.SplitPdfFilePath) && !string.IsNullOrEmpty(Setting.SplitPdfSharedFolder))
            {
                // 標準化路徑分隔符，避免反斜線問題
                string normalizedOriginalPath = Setting.SplitPdfFilePath.Replace('/', '\\').TrimEnd('\\');
                string normalizedSharedPath = Setting.SplitPdfSharedFolder.Replace('/', '\\').TrimEnd('\\');
                string normalizedFilePath = _filePath.Replace('/', '\\');

                newFilePath = normalizedFilePath.Replace(normalizedOriginalPath, normalizedSharedPath);

                // 清理路徑中的雙反斜線問題
                newFilePath = CleanPath(@newFilePath);
            }
            else
            {
                newFilePath = _filePath;
            }

            // 建立正確的 file:// URI
            //string fileUri = @"file://172.19.1.93/SplitPdfSharedFolder/20251015/Seven_Eleven_250905NU3PW43V.pdf";
            string fileUri = @"file:/" + newFilePath.Replace("\\", "/");

            var uri = new Uri(fileUri);
            string localWindowsPath = uri.LocalPath;

            return localWindowsPath;
        }

        private string CleanPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
                
            // 移除路徑前綴的 @ 符號
            string cleanPath = path.TrimStart('@');
            
            // 對於 UNC 路徑，確保只有開頭的雙反斜線
            if (cleanPath.StartsWith(@"\\"))
            {
                // 移除開頭的 \\，然後清理中間的雙反斜線，最後重新加上 \\
                string withoutPrefix = cleanPath.Substring(2);
                // 將多個連續的反斜線替換為單個反斜線
                string normalized = System.Text.RegularExpressions.Regex.Replace(withoutPrefix, @"\\+", @"\");
                return @"\\" + normalized;
            }
            else
            {
                // 對於本地路徑，清理多個連續的反斜線
                return System.Text.RegularExpressions.Regex.Replace(cleanPath, @"\\+", @"\");
            }
        }

        private async Task ShowErrorMessage(string message, Exception ex = null)
        {
            try
            {
                // 確保 WebView2 已初始化
                if (PdfViewer.CoreWebView2 == null)
                {
                    await PdfViewer.EnsureCoreWebView2Async();
                }

                string errorMessage = $"<html><body style='font-family: Arial; padding: 20px;'>" +
                                     $"<h3 style='color: red;'>PDF 載入錯誤</h3>" +
                                     $"<p><strong>錯誤訊息:</strong> {message}</p>" +
                                     $"<p><strong>檔案路徑:</strong> {_filePath}</p>";
                
                if (ex != null)
                {
                    errorMessage += $"<p><strong>詳細錯誤:</strong> {ex.Message}</p>";
                }
                
                errorMessage += "</body></html>";
                
                // 使用 WebView2 導航到錯誤訊息
                PdfViewer.CoreWebView2.NavigateToString(errorMessage);
            }
            catch (Exception showEx)
            {
                // 如果 WebView2 也無法使用，則顯示簡單的錯誤訊息
                System.Diagnostics.Debug.WriteLine($"無法顯示錯誤訊息: {showEx.Message}");
            }
        }

        #region 按鈕事件處理

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            // 返回按鈕 - 關閉視窗
            this.DialogResult = false;
            this.Close();
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            // 刪除按鈕 - 確認刪除操作
            var result = MessageBox.Show(
                $"確定要刪除檔案嗎？\n檔案：{_splitFileName}",
                "確認刪除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // 刪除資料庫記錄
                    var splitPdfService = new SplitPdfService();
                    bool deleteResult = await splitPdfService.DeleteSplitPdfByIdAsync(_id);

                    if (!deleteResult)
                    {
                        MessageBox.Show("刪除資料庫記錄失敗", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string fileUri = ReplacePathToWindowsPath(_filePath);

                    if (System.IO.File.Exists(fileUri))
                    {
                        System.IO.File.Delete(fileUri);
                        MessageBox.Show("檔案已成功刪除", "刪除成功", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("檔案不存在，無法刪除", "刪除失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"刪除檔案時發生錯誤：{ex.Message}", "刪除失敗", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 儲存按鈕 - 儲存修改後的檔名
            try
            {
                string newFileName = $"{_transpotChannel}_{txtCs_Ref.Text}.pdf";
                
                if (string.IsNullOrWhiteSpace(txtCs_Ref.Text))
                {
                    MessageBox.Show("請輸入修改後的檔名", "儲存失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtCs_Ref.Focus();
                    return;
                }

                // 顯示確認對話框
                var confirmResult = MessageBox.Show(
                    $"確定要修改檔案嗎？\n原檔名：{_splitFileName}\n新檔名：{newFileName}",
                    "確認修改檔案",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirmResult != MessageBoxResult.Yes)
                {
                    return; // 用戶取消修改
                }

                // 這裡可以添加儲存邏輯
                // 新增參數：filePath = 原本 FilePath完整路徑，把檔名改成修改後的檔名
                string filePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_filePath), newFileName);
                
                // 呼叫 SplitPdfService.UpdateSplitPdfByIdAsync 更新資料庫
                var splitPdfService = new SplitPdfService();
                bool updateResult = await splitPdfService.UpdateSplitPdfByIdAsync(_id, newFileName, _cs_Ref, txtCs_Ref.Text, filePath);
                
                if (updateResult)
                {
                    // 資料庫更新成功，重新命名實體檔案
                    try
                    {
                        string fileUri = ReplacePathToWindowsPath(_filePath);
                        if (System.IO.File.Exists(fileUri))
                        {
                            System.IO.File.Move(fileUri, filePath);
                        }

                        MessageBox.Show($"檔名已修改為：{newFileName}", "儲存成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception fileEx)
                    {
                        MessageBox.Show($"資料庫更新成功，但檔案重新命名失敗：{fileEx.Message}", "部分成功", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("資料庫更新失敗，請檢查資料是否正確", "更新失敗", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"儲存時發生錯誤：{ex.Message}", "儲存失敗", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}
