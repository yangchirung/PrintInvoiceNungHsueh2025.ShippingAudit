using System.Windows;
using PrintInvoice.Core;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile
{
    /// <summary>
    /// PdfSplitFileEditWindow.xaml 的互動邏輯
    /// </summary>
    public partial class PdfSplitFileViewWindow : Window
    {
        private readonly string _splitFileName;
        private readonly string _filePath;
        private readonly string _cs_Ref;

        public PdfSplitFileViewWindow()
        {
            InitializeComponent();
        }

        public PdfSplitFileViewWindow( string splitFileName, string filePath, string cs_Ref) : this()
        {
            _splitFileName = splitFileName;
            _filePath = filePath;
            _cs_Ref = cs_Ref;

            // 設置視窗標題
            //this.Title = $"託運單檔名編輯 - {_splitFileName}";

            // 初始化顯示
            InitializeDisplay();            
        }

        private void InitializeDisplay()
        {
            lblCs_Ref.Text = _cs_Ref;
            lblSplitFileName.Text = _splitFileName;

            // 載入 PDF 內容
            LoadPdfContent();
        }

        private async void LoadPdfContent()
        {
            try
            {
                // 驗證路徑是否有效
                if (string.IsNullOrEmpty(_filePath))
                {
                    await ShowErrorMessage("檔案路徑為空");
                    return;
                }

                // 檢查路徑格式
                bool isUncPath = _filePath.StartsWith(@"\\");
                bool isLocalPath = System.IO.Path.IsPathRooted(_filePath) && !isUncPath;

                if (!isUncPath && !isLocalPath)
                {
                    await ShowErrorMessage($"無效的檔案路徑格式: {_filePath}");
                    return;
                }

                // 檢查檔案是否存在
                if (!System.IO.File.Exists(_filePath))
                {
                    string pathType = isUncPath ? "UNC" : "本地";
                    await ShowErrorMessage($"{pathType} 檔案不存在: {_filePath}");
                    return;
                }

                // 檢查檔案副檔名是否為 PDF
                string extension = System.IO.Path.GetExtension(_filePath).ToLower();
                if (extension != ".pdf")
                {
                    await ShowErrorMessage($"檔案不是 PDF 格式: {_filePath}");
                    return;
                }

                // 確保 WebView2 已初始化
                if (PdfViewer.CoreWebView2 == null)
                {
                    await PdfViewer.EnsureCoreWebView2Async();
                }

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

                // 顯示除錯資訊
                System.Diagnostics.Debug.WriteLine($"路徑類型: {(isUncPath ? "UNC" : "本地")}");
                System.Diagnostics.Debug.WriteLine($"嘗試載入 PDF: {fileUri}");
                System.Diagnostics.Debug.WriteLine($"原始路徑: {_filePath}");

                // 使用 WebView2 導航到 PDF
                PdfViewer.CoreWebView2.Navigate(fileUri);
            }
            catch (Exception ex)
            {
                await ShowErrorMessage($"載入 PDF 時發生錯誤: {ex.Message}", ex);
            }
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

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            // 返回按鈕 - 關閉視窗
            this.DialogResult = false;
            this.Close();
        }
    }
}
