using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.Core;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.Allowance;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.ImportFile;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.Invoice;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.PosInvoice;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.Report;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.Shipping;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement;
using PrintInvoiceNungHsueh.ShippingAudit.Utils;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Xml.Linq;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        //public const string BASE_TITLE = "蝦皮出貨通";
        public string BASE_TITLE = "蝦皮出貨通";
        private Page currentPage;
        private Dictionary<Type, Page> pageCache = new Dictionary<Type, Page>();
        private Dictionary<Type, MenuItem> windowMenuItems = new Dictionary<Type, MenuItem>();
        private bool isExiting = false;
        private System.Timers.Timer importTimer;
        private System.Timers.Timer ftpUploadTimer; // 新增 FTP 上傳定時器
        private bool _isAdminFunctions = false;
        private bool _isDataImportExpanded = true;
        private bool _isShippingAuditExpanded = true;
        private bool _isInvoiceManagementExpanded = true;
        private bool _isAllowanceManagementExpanded = true;
        private bool _isDailyReportExpanded = true;
        public MainWindow()
        {
            InitializeComponent();
            mainFrame.Navigated += MainFrame_Navigated;
            this.Closing += MainWindow_Closing;
            this.StateChanged += MainWindow_StateChanged;
            this.SizeChanged += MainWindow_SizeChanged;

            // 訂閱機台編號變更事件
            Setting.MachineNoChanged += OnMachineNoChanged;

            // 設定初始視窗大小為螢幕工作區域大小
            var workingArea = SystemParameters.WorkArea;
            this.Left = workingArea.Left;
            this.Top = workingArea.Top;
            this.Width = workingArea.Width;
            this.Height = workingArea.Height;
                        
            var version = GetVersionFromXml();
            BASE_TITLE = "蝦皮出貨通" + $" ({version})";


            // 初始化並啟動定時器
            //InitializeImportTimer();//jacktest : 改寫在一個排程 (exe)
            InitializeFtpUploadTimer(); // 新增 FTP 上傳定時器初始化
            LoadUserInfo(); // 使用 fire-and-forget 方式調用異步方法
            LoadCompanyInfo();
            LoadMachineInfo();
            ShowDefaultImage(); // 顯示預設圖片
            UpdateWindowTitle(); // 使用新方法更新標題
            
            // 初始化環境顯示
            InitializeEnvironmentDisplay();
            UpdateShippingAuditSectionVisibility();
            UpdateInvoiceManagementSectionVisibility();
            UpdateAllowanceSectionVisibility();
            UpdateDailyReportSectionVisibility();
        }

        private void InitializeImportTimer()
        {
            importTimer = new System.Timers.Timer(60000); // 60秒 = 60000毫秒
            importTimer.Elapsed += async (sender, e) => await ImportTimer_Elapsed();
            importTimer.AutoReset = false; // 設置為false，這樣每次觸發後需要手動重新啟動
            importTimer.Start();
        }

        private void InitializeFtpUploadTimer()
        {
            ftpUploadTimer = new System.Timers.Timer(30000); // 30秒 = 30000毫秒
            ftpUploadTimer.Elapsed += async (sender, e) => await FtpUploadTimer_Elapsed();
            ftpUploadTimer.AutoReset = false; // 設置為false，這樣每次觸發後需要手動重新啟動
            ftpUploadTimer.Start();
        }

        private void InitializeEnvironmentDisplay()
        {
            // 根據環境設置顯示浮水印
            if (Setting.Environment == Environments.Test)
            {
                // 顯示測試環境浮水印
                TestEnvironmentWatermark.Visibility = Visibility.Visible;
            }
            else
            {
                // 隱藏測試環境浮水印
                TestEnvironmentWatermark.Visibility = Visibility.Collapsed;
            }
        }

        private async Task ImportTimer_Elapsed()
        {
            //jacktest marked
            //try
            //{
            //    importTimer.Enabled = false;
            //    await PrintInvoice.Batch.ImportOrderData.TestImportOrderData();
            //}
            //catch (Exception ex)
            //{
            //    // 可以根據需要添加錯誤處理邏輯
            //    //MessageBox.Show($"匯入訂單資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            //}
            //finally
            //{
            //    importTimer.Enabled = true;
            //}
        }

        private async Task FtpUploadTimer_Elapsed()
        {
            try
            {
                // 1. 設定 timer.enable = false，暫停 timer
                ftpUploadTimer.Enabled = false;

                // 2. 查詢 Setting.FtpFile 的路徑底下是否有txt檔案
                if (string.IsNullOrEmpty(Setting.FtpFilePath))
                {
                    return; // 如果路徑為空，直接返回
                }

                // 取得所有 txt 檔案，依照檔案的 create time 排序
                var txtFiles = Directory.GetFiles(Setting.FtpFilePath, "*.txt")
                    .Select(file => new FileInfo(file))
                    .OrderBy(file => file.CreationTime)
                    .ToList();

                if (txtFiles.Count == 0)
                {
                    return; // 沒有 txt 檔案，直接返回
                }

                LogService.Instance.LogInfo("MainWindow", $"開始上傳檔案({Setting.FtpType.ToString()})，上傳檔案數量 {txtFiles.Count}");

                // 3. 依據 Setting.FtpType 來判斷上傳方式
                var ftpService = new FtpService();
                string remoteFilePath = Setting.FtpRemotePath; // 使用設定中的遠端路徑

                // 使用 Task.Run 來確保上傳過程在背景執行緒執行，不影響 UI 效能
                await Task.Run(async () =>
                {
                    foreach (var fileInfo in txtFiles)
                    {
                        try
                        {
                            bool uploadSuccess = false;

                            if (Setting.FtpType.Equals("SFtp", StringComparison.OrdinalIgnoreCase))
                            {
                                // 3.1 Setting.FtpType = SFtp 時，則上傳 SFtp Server
                                uploadSuccess = ftpService.UploadFileToSftp(
                                    fileInfo.DirectoryName,
                                    fileInfo.Name,
                                    remoteFilePath
                                );
                            }
                            else if (Setting.FtpType.Equals("Ftps", StringComparison.OrdinalIgnoreCase))
                            {
                                // 3.2 Setting.FtpType = Ftps 時，則上傳 Ftps Server
                                uploadSuccess = ftpService.UploadFileToFtps(
                                    fileInfo.DirectoryName,
                                    fileInfo.Name,
                                    remoteFilePath
                                );
                            }

                            LogService.Instance.LogInfo("MainWindow", $"開始上傳檔案({Setting.FtpType.ToString()}) {fileInfo.Name}");

                            // 如果上傳成功，備份本地檔案
                            if (uploadSuccess)
                            {
                                LogService.Instance.LogInfo("MainWindow", $"上傳檔案成功({Setting.FtpType.ToString()}) {fileInfo.Name}");
                                
                                // 解析檔案名稱並更新 PosInvoice
                                await UpdatePosInvoiceFromFileName(fileInfo.Name);
                                
                                // 判斷此檔案所在的目錄是否有Backup目錄，如果沒有則新增Backup目錄
                                string backupDirectory = Path.Combine(fileInfo.DirectoryName, "Backup");
                                if (!Directory.Exists(backupDirectory))
                                {
                                    Directory.CreateDirectory(backupDirectory);
                                }
                                
                                // 把檔案移動到 Backup目錄
                                string backupFilePath = Path.Combine(backupDirectory, fileInfo.Name);
                                File.Move(fileInfo.FullName, backupFilePath);
                                LogService.Instance.LogInfo("MainWindow", $"備份上傳檔案成功 {fileInfo.Name}");
                            }

                            // 在每個檔案上傳後稍微暫停，避免過度佔用系統資源
                            await Task.Delay(1000);
                        }
                        catch (Exception ex)
                        {
                            // 記錄錯誤但不中斷其他檔案的上傳
                            // 可以根據需要添加錯誤記錄邏輯
                            LogService.Instance.LogInfo("MainWindow", $"上傳檔案失敗({Setting.FtpType.ToString()}): {ex.Message}");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                // 記錄錯誤但不影響系統運行
                LogService.Instance.LogInfo("MainWindow", $"上傳檔案失敗({Setting.FtpType.ToString()}): {ex.Message}");
            }
            finally
            {
                // 4. 以上上傳程序執行完後，再設定 timer.enable = true，重新啟動 timer
                ftpUploadTimer.Enabled = true;
            }
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // 取消訂閱機台編號變更事件
            Setting.MachineNoChanged -= OnMachineNoChanged;

            // 停止定時器
            if (importTimer != null)
            {
                importTimer.Stop();
                importTimer.Dispose();
            }

            // 停止 FTP 上傳定時器
            if (ftpUploadTimer != null)
            {
                ftpUploadTimer.Stop();
                ftpUploadTimer.Dispose();
            }

            // 如果是從選單點選離開，且已經確認過，則直接關閉
            if (isExiting)
            {
                return;
            }

            if (currentPage != null)
            {
                MessageBox.Show("尚有功能未關閉，請先關閉所有功能後再離開系統。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                e.Cancel = true;
                return;
            }

            var result = MessageBox.Show("確定要離開系統嗎？", "確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            if (e.Content is Page page)
            {
                // 檢查是否為預設圖片頁面（沒有標題的頁面）
                if (string.IsNullOrEmpty(page.Title))
                {
                    currentPage = null;
                    return;
                }
                
                currentPage = page;
                AddToWindowMenu(page);
                UpdateWindowMenuChecks();
            }
        }

        private void AddToWindowMenu(Page page)
        {
            if (!windowMenuItems.ContainsKey(page.GetType()))
            {
                var menuItem = new MenuItem
                {
                    Header = page.Title,
                    IsCheckable = true
                };
                menuItem.Click += (s, e) => NavigateToPage(page);
                windowMenuItems[page.GetType()] = menuItem;
            }
        }

        private void UpdateWindowMenuChecks()
        {
            // 清除所有勾選
            foreach (var item in windowMenuItems.Values)
            {
                item.IsChecked = false;
            }

            // 只勾選當前頁面
            if (currentPage != null && windowMenuItems.TryGetValue(currentPage.GetType(), out MenuItem currentMenuItem))
            {
                currentMenuItem.IsChecked = true;
            }
        }

        public void RemoveFromWindowMenu(Page page)
        {
            if (page != null && windowMenuItems.TryGetValue(page.GetType(), out MenuItem menuItem))
            {
                windowMenuItems.Remove(page.GetType());
                
                if (currentPage != null && currentPage.GetType() == page.GetType())
                {
                    currentPage = null;
                    ShowDefaultImage();
                }
            }
        }

        public void ShowDefaultImage()
        {
            // 當沒有頁面時，顯示預設圖片
            if (windowMenuItems.Count == 0)
            {
                mainFrame.Content = null;
                var defaultPage = new Page();
                var grid = new Grid();
                
                // 設定 Grid 填滿整個 Page，這樣才能正確響應窗口大小變化
                grid.HorizontalAlignment = HorizontalAlignment.Stretch;
                grid.VerticalAlignment = VerticalAlignment.Stretch;
                
                // 使用 Viewbox 確保圖片能自動適應容器大小
                var viewbox = new Viewbox
                {
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    StretchDirection = StretchDirection.Both
                };
                
                var image = new Image
                {
                    Source = new BitmapImage(new Uri("/Utils/Images/image.png", UriKind.Relative)),
                    Stretch = Stretch.Fill,
                    Opacity = 0.7,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new ScaleTransform(0.95, 0.95)
                };
                
                // 監聽圖片載入完成事件，然後設定圓角裁剪
                image.Loaded += (sender, e) =>
                {
                    var img = sender as Image;
                    if (img != null && img.ActualWidth > 0 && img.ActualHeight > 0)
                    {
                        var clipGeometry = new RectangleGeometry(
                            new Rect(0, 0, img.ActualWidth, img.ActualHeight), 
                            20, 20);
                        img.Clip = clipGeometry;
                    }
                };
                
                // 監聽 viewbox 的大小變化，更新圖片的裁剪區域
                viewbox.SizeChanged += (s, args) =>
                {
                    if (image != null && image.ActualWidth > 0 && image.ActualHeight > 0)
                    {
                        var clipGeometry = new RectangleGeometry(
                            new Rect(0, 0, image.ActualWidth, image.ActualHeight), 
                            20, 20);
                        image.Clip = clipGeometry;
                    }
                };
                
                viewbox.Child = image;
                grid.Children.Add(viewbox);
                defaultPage.Content = grid;
                
                // 直接設置 Content 而不是使用 Navigate，避免觸發導航事件
                mainFrame.Content = defaultPage;
                
                // 強制立即更新布局
                mainFrame.UpdateLayout();
                grid.UpdateLayout();
                viewbox.UpdateLayout();
                image.UpdateLayout();
            }
        }

        public void RemovePageCache(Page page)
        {
            if (page != null)
            {
                pageCache.Remove(page.GetType());
            }
        }

        public bool HasOpenPages()
        {
            return windowMenuItems.Count > 0;
        }

        /// <summary>
        /// 清空導航資料，重置導航狀態
        /// </summary>
        public void ClearNavigationData()
        {
            // 清空導航歷史記錄
            if (mainFrame.CanGoBack)
            {
                // 移除所有後退記錄
                while (mainFrame.CanGoBack)
                {
                    mainFrame.RemoveBackEntry();
                }
            }

            // 重置導航狀態
            mainFrame.NavigationService?.StopLoading();
        }

        /// <summary>
        /// 獲取最後一個開啟的頁面（從已開啟視窗中獲取）
        /// </summary>
        /// <returns>最後開啟的頁面，如果沒有則返回 null</returns>
        public Page GetLastOpenPage()
        {
            if (windowMenuItems.Count == 0) return null;

            // 獲取最後一個添加到選單的頁面
            var lastMenuItem = windowMenuItems.Values.LastOrDefault();
            if (lastMenuItem != null)
            {
                // 根據選單項目找到對應的頁面類型
                var pageType = windowMenuItems.FirstOrDefault(x => x.Value == lastMenuItem).Key;
                if (pageType != null && pageCache.TryGetValue(pageType, out Page cachedPage))
                {
                    return cachedPage;
                }
            }

            return null;
        }

        /// <summary>
        /// 導航到最後開啟的頁面
        /// </summary>
        /// <param name="page">要導航的頁面</param>
        public void NavigateToLastOpenPage(Page page)
        {
            if (page == null) return;

            // 創建淡入動畫
            var fadeIn = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(500)
            };

            // 創建位移動畫
            var slideIn = new System.Windows.Media.Animation.ThicknessAnimation
            {
                From = new Thickness(0, 50, 0, 0),
                To = new Thickness(0),
                Duration = TimeSpan.FromMilliseconds(500)
            };

            // 設置頁面的初始狀態
            page.Opacity = 0;
            page.Margin = new Thickness(0, 50, 0, 0);

            // 導航到頁面
            mainFrame.Navigate(page);

            // 開始動畫
            page.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            page.BeginAnimation(FrameworkElement.MarginProperty, slideIn);

            // 更新當前頁面引用
            currentPage = page;
            UpdateWindowMenuChecks();
        }

        private bool IsPageAlreadyOpen(Page newPage)
        {
            if (currentPage == null) return false;
            return currentPage.GetType() == newPage.GetType();            
        }

        /// <summary>
        /// 檢查指定類型的頁面是否已經開啟
        /// </summary>
        /// <typeparam name="T">頁面類型</typeparam>
        /// <returns>如果頁面已開啟則返回 true，否則返回 false</returns>
        public bool IsPageTypeOpen<T>() where T : Page
        {
            return windowMenuItems.ContainsKey(typeof(T));
        }

        public void NavigateToPage(Page page)
        {
            // 檢查頁面是否已經開啟
            if (IsPageAlreadyOpen(page))
            {
                this.Activate();
                return;
            }

            // 檢查是否有快取的頁面
            if (pageCache.TryGetValue(page.GetType(), out Page cachedPage))
            {
                // 創建淡入動畫
                var fadeIn = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(700)
                };

                // 創建位移動畫
                var slideDown = new System.Windows.Media.Animation.ThicknessAnimation
                {
                    From = new Thickness(0, -100, 0, 0),
                    To = new Thickness(0),
                    Duration = TimeSpan.FromMilliseconds(700)
                };

                // 設置頁面的初始狀態
                cachedPage.Opacity = 0;
                cachedPage.Margin = new Thickness(0, -100, 0, 0);
                mainFrame.Navigate(cachedPage);

                // 開始動畫
                cachedPage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                cachedPage.BeginAnimation(FrameworkElement.MarginProperty, slideDown);
            }
            else
            {
                // 創建淡入動畫
                var fadeIn = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(700)
                };

                // 創建位移動畫
                var slideDown = new System.Windows.Media.Animation.ThicknessAnimation
                {
                    From = new Thickness(0, -50, 0, 0),
                    To = new Thickness(0),
                    Duration = TimeSpan.FromMilliseconds(700)
                };

                // 設置頁面的初始狀態
                page.Opacity = 0;
                page.Margin = new Thickness(0, -50, 0, 0);
                mainFrame.Navigate(page);

                // 開始動畫
                page.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                page.BeginAnimation(FrameworkElement.MarginProperty, slideDown);
                pageCache[page.GetType()] = page;
            }
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Pages.SystemManagement.ChangePasswordPage());
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage != null)
            {
                MessageBox.Show("尚有功能未關閉，請先關閉所有功能後再離開系統。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show("確定要離開系統嗎？", "確認", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                isExiting = true;
                this.Close();
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {            
            var btnName = ((Button)sender).Name;

            if (Utility.IsInitSystem() == false)
            {
                MessageBox.Show("請先完成 [工作站設定]，再執行功能。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            switch (btnName)
            {
                case "funcImportFileButton"://揀貨資料匯入
                    NavigateToPage(new ImportFilePage());
                    break;
                case "funcPdfSplitReNameButton"://託運單拆解
                    NavigateToPage(new PdfSplitReNamePage());
                    break;
                case "funcShippingCompareWithPdfButton"://託運單比對
                    NavigateToPage(new ShippingCompareWithPdfPage());
                    break;
                case "funcShippingAuditAuthorization"://出貨稽核異常
                    NavigateToPage(new ShippingAuditAbnormalSendPage());
                    break;
                case "funcShippingAuditQuery"://出貨稽核查詢
                    NavigateToPage(new ShippingAuditQueryPage());
                    break;
                case "funcErpFeedBackQuery"://ERP 回饋檔查詢
                    NavigateToPage(new ErpFeedBackQueryPage());
                    break;
                case "InvoiceRangeSettingsButton"://發票流水號設定
                    NavigateToPage(new InvoiceRangeSettingsPage());
                    break;
                case "PosInvoiceQueryButton"://發票開立查詢
                    NavigateToPage(new PosInvoiceQueryPage());
                    break;
                case "funcAllowanceCreation"://折讓開立作業
                    NavigateToPage(new AllowanceAddPage());
                    break;
                case "funcAllowanceQuery"://折讓開立查詢
                    NavigateToPage(new AllowanceQueryPage());
                    break;
                case "funcAccountingDailyReport1"://會計日報表一
                    NavigateToPage(new AccountingDailyReport1Page());
                    break;
                case "funcAccountingDailyReport2"://會計日報表二
                    NavigateToPage(new AccountingDailyReport2Page());
                    break;
            }

        }

        private void ShippingAudit_Click(object sender, RoutedEventArgs e)
        {
            //// 檢查 ShippingAudit 頁面是否已經開啟
            //if (IsPageTypeOpen<ShippingAuditPage>())
            //{
            //    MessageBox.Show("出貨稽核功能已開啟，請關閉現有視窗後再開啟。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            //    return;
            //}
            
            NavigateToPage(new ShippingAuditPage());
        }

        private void UserAccountManagement_Click(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new UserAccountManagementPage());
        }

        private void WorkStationSettings_Click(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new WorkStationSettingsPage());
        }

        //private void ImportFile_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new ImportFilePage());
        //}

        //private void PdfSplitReName_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new PdfSplitReNamePage());
        //}

        //private void ShippingCompareWithPdf_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new ShippingCompareWithPdfPage());
        //}

        //private void ShippingAuditAuthorization_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new ShippingAuditAbnormalSendPage());
        //}

        //private void ShippingAuditQuery_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new ShippingAuditQueryPage());
        //}

        //private void ErpFeedBackQuery_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new ErpFeedBackQueryPage());
        //}

        //private void InvoiceRangeSettings_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new InvoiceRangeSettingsPage());
        //}

        //private void PosInvoiceQuery_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new PosInvoiceQueryPage());
        //}

        //private void AllowanceCreation_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new AllowanceAddPage());
        //}

        //private void AllowanceQuery_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new AllowanceQueryPage());
        //}

        //private void AccountingDailyReport1_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new AccountingDailyReport1Page());
        //}

        //private void AccountingDailyReport2_Click(object sender, RoutedEventArgs e)
        //{
        //    NavigateToPage(new AccountingDailyReport2Page());
        //}
        
        private MenuItem CreateMenuItem(string header, RoutedEventHandler clickHandler = null)
        {
            var menuItem = new MenuItem
            {
                Header = header,
                Padding = new Thickness(10, 8, 10, 8),  // 增加上下內邊距
                FontSize = 14,  // 增加字體大小
                Cursor = Cursors.Hand,  // 使用 Cursors.Hand 而不是字串 "Hand"
                Foreground = Brushes.White  // 設定文字顏色為白色
            };
            if (clickHandler != null)
            {
                menuItem.Click += clickHandler;
            }
            return menuItem;
        }

        private ContextMenu CreateContextMenu()
        {
            var contextMenu = new ContextMenu
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6A9B7F"))  // 更淡的綠色
            };

            // 設置 ContextMenu 的樣式
            var style = new Style(typeof(ContextMenu));
            var template = new ControlTemplate(typeof(ContextMenu));
            
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetValue(Border.BackgroundProperty, new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6A9B7F")));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(200, 200, 200)));
            
            var itemsPresenter = new FrameworkElementFactory(typeof(ItemsPresenter));
            border.AppendChild(itemsPresenter);
            
            template.VisualTree = border;
            style.Setters.Add(new Setter(ContextMenu.TemplateProperty, template));
            
            contextMenu.Style = style;
            return contextMenu;
        }

        //private void System_Click(object sender, RoutedEventArgs e)
        //{
        //    var contextMenu = CreateContextMenu();
            
        //    var changePasswordItem = CreateMenuItem("變更密碼", ChangePassword_Click);
        //    contextMenu.Items.Add(changePasswordItem);
            
        //    var separator = new Separator();
        //    contextMenu.Items.Add(separator);
            
        //    var exitItem = CreateMenuItem("離開", Exit_Click);
        //    contextMenu.Items.Add(exitItem);

        //    contextMenu.PlacementTarget = (Button)sender;
        //    contextMenu.Placement = PlacementMode.Bottom;
        //    contextMenu.IsOpen = true;
        //}

        //private void FieldOperation_Click(object sender, RoutedEventArgs e)
        //{
        //    var contextMenu = CreateContextMenu();
            
        //    var shippingAuditItem = CreateMenuItem("出貨稽核", ShippingAudit_Click);
        //    contextMenu.Items.Add(shippingAuditItem);

        //    contextMenu.PlacementTarget = (Button)sender;
        //    contextMenu.Placement = PlacementMode.Bottom;
        //    contextMenu.IsOpen = true;
        //}

        private void SystemManagement_Click(object sender, RoutedEventArgs e)
        {
            var contextMenu = CreateContextMenu();

            var workStationSettingsItem = CreateMenuItem("工作站設定", WorkStationSettings_Click);
            contextMenu.Items.Add(workStationSettingsItem);

            //功能權限控制
            if (_isAdminFunctions)
            {
                var userAccountItem = CreateMenuItem("使用者帳號管理", UserAccountManagement_Click);
                contextMenu.Items.Add(userAccountItem);
            }

            var changePasswordItem = CreateMenuItem("變更密碼", ChangePassword_Click);
            contextMenu.Items.Add(changePasswordItem);

            contextMenu.PlacementTarget = (Button)sender;
            contextMenu.Placement = PlacementMode.Bottom;
            contextMenu.IsOpen = true;
        }

        private void Window_Click(object sender, RoutedEventArgs e)
        {
            var contextMenu = CreateContextMenu();
            
            // 添加所有開啟的視窗
            foreach (var kvp in windowMenuItems)
            {
                var pageType = kvp.Key;
                var originalMenuItem = kvp.Value;
                
                // 創建新的 MenuItem 實例
                var menuItem = new MenuItem
                {
                    Header = originalMenuItem.Header,
                    IsCheckable = true,
                    Cursor = Cursors.Hand,
                    IsChecked = pageType == currentPage?.GetType(), // 只勾選當前頁面
                    Padding = new Thickness(10, 8, 10, 8),  // 增加上下內邊距
                    FontSize = 14,  // 增加字體大小
                    Foreground = Brushes.White  // 設定文字顏色為白色
                };
                
                // 添加點擊事件
                menuItem.Click += (s, args) => 
                {
                    if (pageCache.TryGetValue(pageType, out Page page))
                    {
                        NavigateToPage(page);
                    }
                };
                
                contextMenu.Items.Add(menuItem);
            }

            // 如果沒有開啟的視窗，添加一個提示項目
            if (contextMenu.Items.Count == 0)
            {
                var noWindowsItem = CreateMenuItem("沒有開啟的視窗");
                noWindowsItem.IsEnabled = true;
                contextMenu.Items.Add(noWindowsItem);
            }

            contextMenu.PlacementTarget = (Button)sender;
            contextMenu.Placement = PlacementMode.Bottom;
            contextMenu.IsOpen = true;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ToggleMenu_Click(object sender, RoutedEventArgs e)
        {
            // 獲取 MenuColumn 的父容器
            var menuContainer = MenuColumn.Parent as Grid;
            if (menuContainer == null) return;

            // 創建或獲取 TransformGroup
            TransformGroup transformGroup = menuContainer.RenderTransform as TransformGroup;
            if (transformGroup == null)
            {
                transformGroup = new TransformGroup();
                menuContainer.RenderTransform = transformGroup;
            }

            // 創建或獲取 TranslateTransform
            TranslateTransform translateTransform = transformGroup.Children.OfType<TranslateTransform>().FirstOrDefault();
            if (translateTransform == null)
            {
                translateTransform = new TranslateTransform();
                transformGroup.Children.Add(translateTransform);
            }

            // 創建動畫
            var animation = new System.Windows.Media.Animation.DoubleAnimation
            {
                Duration = TimeSpan.FromMilliseconds(1000),
                EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut }
            };

            // 創建 mainFrame 的動畫
            var mainFrameAnimation = new System.Windows.Media.Animation.ThicknessAnimation
            {
                Duration = TimeSpan.FromMilliseconds(1000),
                EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut }
            };

            if (MenuColumn.Width.Value == 150)
            {
                MenuColumn.Width = new GridLength(140);
                animation.To = -140; // 向左移動的距離
                mainFrameAnimation.To = new Thickness(-140, 0, 0, 0); // mainFrame 向左移動
            }
            else
            {
                MenuColumn.Width = new GridLength(150);
                animation.To = 0; // 回到原位
                mainFrameAnimation.To = new Thickness(0, 0, 0, 0); // mainFrame 回到原位
            }

            // 應用動畫
            translateTransform.BeginAnimation(TranslateTransform.XProperty, animation);
            mainFrame.BeginAnimation(FrameworkElement.MarginProperty, mainFrameAnimation);
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
            
            // 立即觸發布局更新，確保背景圖片能正確適應新的窗口大小
            // 使用延遲執行，確保窗口狀態改變完成後再更新
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                UpdateDefaultImageLayout();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (MaximizeRestoreButton != null)
            {
                if (this.WindowState == WindowState.Maximized)
                {
                    MaximizeRestoreButton.Content = "❐";
                    if (MaximizeRestoreButton.ToolTip is ToolTip toolTip)
                    {
                        toolTip.Content = "還原";
                    }
                }
                else
                {
                    MaximizeRestoreButton.Content = "□";
                    if (MaximizeRestoreButton.ToolTip is ToolTip toolTip)
                    {
                        toolTip.Content = "畫面最大化";
                    }
                }
            }
            
            // 當窗口狀態改變時，更新背景圖片布局
            UpdateDefaultImageLayout();
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // 當窗口大小改變時，更新背景圖片布局
            UpdateDefaultImageLayout();
        }

        /// <summary>
        /// 更新預設背景圖片的布局，確保圖片能正確適應窗口大小
        /// </summary>
        private void UpdateDefaultImageLayout()
        {
            // 當窗口狀態或大小改變時，如果顯示的是預設圖片，強制更新布局
            if (windowMenuItems.Count == 0 && mainFrame.Content is Page defaultPage)
            {
                // 使用 Dispatcher 確保在 UI 線程上執行，使用 Loaded 優先級確保在布局完成後執行
                this.Dispatcher.BeginInvoke(new Action(() =>
                {
                    // 強制更新布局
                    mainFrame.InvalidateMeasure();
                    mainFrame.InvalidateArrange();
                    mainFrame.UpdateLayout();
                    
                    if (defaultPage.Content is Grid grid && grid.Children.Count > 0)
                    {
                        grid.InvalidateMeasure();
                        grid.InvalidateArrange();
                        grid.UpdateLayout();
                        
                        // 現在結構是 Grid -> Viewbox -> Image
                        if (grid.Children[0] is Viewbox viewbox)
                        {
                            viewbox.InvalidateMeasure();
                            viewbox.InvalidateArrange();
                            viewbox.UpdateLayout();
                            
                            if (viewbox.Child is Image image)
                            {
                                // 強制圖片重新計算大小
                                image.InvalidateMeasure();
                                image.InvalidateArrange();
                                image.InvalidateVisual();
                                image.UpdateLayout();
                                
                                // 更新裁剪區域
                                if (image.ActualWidth > 0 && image.ActualHeight > 0)
                                {
                                    var clipGeometry = new RectangleGeometry(
                                        new Rect(0, 0, image.ActualWidth, image.ActualHeight), 
                                        20, 20);
                                    image.Clip = clipGeometry;
                                }
                            }
                        }
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
        }

        private async Task LoadUserInfo()
        {
            try
            {
                var userAccountService = new UserAccountService();
                var user = await userAccountService.GetUserAccountByAccountAsync(CurrentUser.Account);
                
                if (user != null)
                {
                    //// 設定 Setting 的 Account 和 AccountName
                    //Setting.Account = user.Account;
                    //Setting.AccountName = user.AccountName;
                    
                    // 檢查密碼是否與帳號相同，如果是則顯示提示訊息
                    if (PrintInvoice.BusinessComponent.PasswordUtility.VerifyPassword(user.Account, user.Paswd))
                    {
                        MessageBox.Show("請盡速進行密碼變更！", "密碼安全提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else
                {
                    // 如果找不到使用者資料，使用 CurrentUser 的資料作為備用
                    Setting.Account = CurrentUser.Account;
                    Setting.AccountName = CurrentUser.AccountName;                   
                    
                }

                // 將字串轉換為 AccountTypeEnum
                if (Enum.TryParse<AccountTypeEnum>(CurrentUser.AccountType, out AccountTypeEnum accountType))
                {
                    Setting.AccountType = accountType;
                }
                else
                {
                    // 如果轉換失敗，設定預設值
                    Setting.AccountType = AccountTypeEnum.User;
                }
                // 顯示登入帳號資訊
                string strAccountTypeName = Setting.AccountTypeName;
                LoginAccountText.Text = string.Format("{0} ( {1} )", CurrentUser.Account, strAccountTypeName);

                // 檢查是否為管理者帳號
                _isAdminFunctions = Setting.AccountType == AccountTypeEnum.Admin;

                // 根據帳號類型控制功能按鈕的顯示
                ControlFeatureButtonsByAccountType();
            }
            catch (Exception ex)
            {
                // 發生錯誤時，使用 CurrentUser 的資料作為備用
                Setting.Account = CurrentUser.Account;
                Setting.AccountName = CurrentUser.AccountName;
                
                string strAccountType = "管理者帳號";
                LoginAccountText.Text = string.Format("{0} ( {1} )", CurrentUser.Account, strAccountType);
                
                // 根據帳號類型控制功能按鈕的顯示
                ControlFeatureButtonsByAccountType();
                
                // 可以根據需要添加錯誤處理邏輯
                //MessageBox.Show($"載入使用者資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadCompanyInfo()
        {
            try
            {
                var companyService = new CompanyService();
                var companies = companyService.GetCompanyBySellerBan();
                
                if (companies != null && companies.Count > 0)
                {
                    var company = companies.First();
                    Setting.SellerBan = company.SellerBan;
                    Setting.SellerName = company.SellerName;
                }
            }
            catch (Exception ex)
            {
                // 可以根據需要添加錯誤處理邏輯
                //MessageBox.Show($"載入公司資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMachineInfo()
        {
            try
            {
                var machineService = new MachineService();
                var machines = machineService.GetEnabledMachineByComputerName(Utility.GetComputerName());
                
                if (machines != null && machines.Count > 0)
                {
                    var machine = machines.First();
                    Setting.MachineNo = machine.MachineNo;
                    Setting.InvoicePrinter = machine.InvoicePrinter;
                    Setting.ShopeeToStoreLabelPrinter = machine.ShopeeToStoreLabelPrinter;
                    Setting.ShopeeToHomeLabelPrinter = machine.ShopeeToHomeLabelPrinter;
                    Setting.SevenLabelPrinter = machine.SevenLabelPrinter;
                    Setting.FamilyMartLabelPrinter = machine.FamilyMartLabelPrinter;
                    Setting.HiLifeLabelPrinter = machine.HiLifeLabelPrinter;
                }
            }
            catch (Exception ex)
            {
                // 可以根據需要添加錯誤處理邏輯
                //MessageBox.Show($"載入機器資料時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 根據帳號類型控制功能按鈕的顯示
        /// 管理者帳號才會顯示這些功能，一般帳號不會顯示這些功能
        /// </summary>
        private void ControlFeatureButtonsByAccountType()
        {
            try
            {
                // 控制 [資料匯入區塊] 的顯示
                if (panelDataImport != null)
                {
                    panelDataImport.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                UpdateDataImportSectionVisibility();
                // 控制 [報表區塊] 的顯示
                if (panelDailyReport != null)
                {
                    panelDailyReport.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                UpdateDailyReportSectionVisibility();

                // 控制 [發票區塊] 的顯示
                if (panelInvoiceManagement != null)
                {
                    panelInvoiceManagement.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }

                // 控制 [發票流水號設定] / [發票開立查詢] 的顯示
                if (panelInvoiceManagementButtons != null)
                {
                    panelInvoiceManagementButtons.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }

                // 控制 [折讓區塊] 的顯示
                if (panelAllowance != null)
                {
                    panelAllowance.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }

                // 控制 [揀貨資料匯入] 的顯示
                if (funcImportFileButton != null)
                {
                    funcImportFileButton.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }

                // 控制 [揀貨資料匯入] 的顯示
                if (funcImportFileButton != null)
                {
                    funcImportFileButton.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [託運單拆解] 的顯示
                if (funcPdfSplitReNameButton != null)
                {
                    funcPdfSplitReNameButton.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [託運單比對] 的顯示
                if (funcShippingCompareWithPdfButton != null)
                {
                    funcShippingCompareWithPdfButton.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [出貨稽核異常] 的顯示
                if (funcShippingAuditAuthorization != null)
                {
                    funcShippingAuditAuthorization.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [會計日報表一] 的顯示
                if (funcAccountingDailyReport1 != null)
                {
                    funcAccountingDailyReport1.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [會計日報表二] 的顯示
                if (funcAccountingDailyReport2 != null)
                {
                    funcAccountingDailyReport2.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [折讓開立作業] 的顯示
                if (funcAllowanceCreation != null)
                {
                    funcAllowanceCreation.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                // 控制 [折讓查詢作業] 的顯示
                if (funcAllowanceQuery != null)
                {
                    funcAllowanceQuery.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }

                UpdateAllowanceSectionVisibility();
                UpdateDailyReportSectionVisibility();


                //funcAllowanceCreation / funcAllowanceQuery

                // 控制發票流水號設定按鈕的顯示
                if (InvoiceRangeSettingsButton != null)
                {
                    InvoiceRangeSettingsButton.Visibility = _isAdminFunctions ? Visibility.Visible : Visibility.Collapsed;
                }
                
                // 如果還有其他需要控制的按鈕，可以在這裡繼續添加
                // 例如：
                // if (OtherAdminButton != null)
                // {
                //     OtherAdminButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                // }
            }
            catch (Exception ex)
            {
                //// 發生錯誤時，預設隱藏所有管理功能按鈕
                //if (DataImportSection != null)
                //{
                //    DataImportSection.Visibility = Visibility.Collapsed;
                //}
                
                //if (ImportFileButton != null)
                //{
                //    ImportFileButton.Visibility = Visibility.Collapsed;
                //}
                
                //if (InvoiceRangeSettingsButton != null)
                //{
                //    InvoiceRangeSettingsButton.Visibility = Visibility.Collapsed;
                //}
                
                // 可以根據需要添加錯誤記錄邏輯
                //MessageBox.Show($"控制功能按鈕顯示時發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateDataImportSectionVisibility()
        {
            if (panelDataImportButtons == null)
            {
                return;
            }

            if (!_isAdminFunctions)
            {
                panelDataImportButtons.Visibility = Visibility.Collapsed;
                return;
            }

            panelDataImportButtons.Visibility = _isDataImportExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PanelDataImport_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isAdminFunctions)
            {
                return;
            }

            _isDataImportExpanded = !_isDataImportExpanded;
            UpdateDataImportSectionVisibility();
        }

        private void UpdateShippingAuditSectionVisibility()
        {
            if (panelShippingAuditButtons == null)
            {
                return;
            }

            panelShippingAuditButtons.Visibility = _isShippingAuditExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PanelShippingAudit_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isShippingAuditExpanded = !_isShippingAuditExpanded;
            UpdateShippingAuditSectionVisibility();
        }

        private void UpdateInvoiceManagementSectionVisibility()
        {
            if (panelInvoiceManagementButtons == null)
            {
                return;
            }

            panelInvoiceManagementButtons.Visibility = _isInvoiceManagementExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PanelInvoiceManagement_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isInvoiceManagementExpanded = !_isInvoiceManagementExpanded;
            UpdateInvoiceManagementSectionVisibility();
        }

        private void UpdateAllowanceSectionVisibility()
        {
            if (panelAllowanceButtons == null)
            {
                return;
            }

            if (!_isAdminFunctions)
            {
                panelAllowanceButtons.Visibility = Visibility.Collapsed;
                return;
            }

            panelAllowanceButtons.Visibility = _isAllowanceManagementExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PanelAllowance_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isAdminFunctions)
            {
                return;
            }

            _isAllowanceManagementExpanded = !_isAllowanceManagementExpanded;
            UpdateAllowanceSectionVisibility();
        }

        private void UpdateDailyReportSectionVisibility()
        {
            if (panelDailyReportButtons == null)
            {
                return;
            }

            if (!_isAdminFunctions)
            {
                panelDailyReportButtons.Visibility = Visibility.Collapsed;
                return;
            }

            panelDailyReportButtons.Visibility = _isDailyReportExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PanelDailyReport_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isAdminFunctions)
            {
                return;
            }

            _isDailyReportExpanded = !_isDailyReportExpanded;
            UpdateDailyReportSectionVisibility();
        }

        /// <summary>
        /// 機台編號變更事件處理方法
        /// </summary>
        /// <param name="newMachineNo">新的機台編號</param>
        private void OnMachineNoChanged(string newMachineNo)
        {
            // 使用 Dispatcher 確保在 UI 線程上執行
            this.Dispatcher.Invoke(() =>
            {
                UpdateWindowTitle();
            });
        }

        /// <summary>
        /// 從檔案名稱解析狀態和發票號碼，並更新 PosInvoice 對應欄位
        /// </summary>
        /// <param name="fileName">檔案名稱，例如: 24228174-Pos-Delete-20251113-095059-578-UA10000012-5.txt</param>
        private async Task UpdatePosInvoiceFromFileName(string fileName)
        {
            try
            {
                // 移除副檔名
                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
                
                // 使用 - 來拆解檔案名稱
                string[] parts = fileNameWithoutExtension.Split('-');
                
                if (parts.Length < 2)
                {
                    LogService.Instance.LogInfo("MainWindow", $"檔案名稱格式錯誤，無法解析: {fileName}");
                    return;
                }
                
                // 倒數第一個值 = 狀態
                string statusStr = parts[parts.Length - 1];
                
                // 倒數第二個值 = 發票號碼
                string invoiceNo = parts[parts.Length - 2];
                
                // 解析狀態
                if (!int.TryParse(statusStr, out int status))
                {
                    LogService.Instance.LogInfo("MainWindow", $"無法解析狀態值: {statusStr}");
                    return;
                }
                
                // 呼叫服務層方法更新資料庫
                var posInvoiceService = new PosInvoiceService();
                var (success, errorMessage) = await posInvoiceService.UpdateUploadFileToBankProAsync(invoiceNo, status);
                
                if (!success)
                {
                    LogService.Instance.LogInfo("MainWindow", $"更新 PosInvoice 失敗: {errorMessage}");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.LogInfo("MainWindow", $"更新 PosInvoice 時發生錯誤: {ex.Message}");
            }
        }

        private void UpdateWindowTitle()
        {
            if (string.IsNullOrEmpty(Setting.MachineNo))
            {
                this.Title = $"{BASE_TITLE} - 機台 未設定";
            }
            else
            {
                this.Title = $"{BASE_TITLE} - 機台 {Setting.MachineNo}";
            }
        }

        /// <summary>
        /// 從 ClientUpdateList.xml 讀取版本號
        /// </summary>
        /// <returns>版本號字串，如果讀取失敗則返回預設值</returns>
        private string GetVersionFromXml()
        {
            // 預設版本號
            string defaultVersion = "v20260301.001";

            try
            {
                // 取得 ClientUpdateList.xml 的完整路徑
                var basePath = AppDomain.CurrentDomain.BaseDirectory;
                var xmlFilePath = Path.Combine(basePath, "ClientUpdateList.xml");

                // 1.1 如果檔案不存在，則使用預設值
                if (!File.Exists(xmlFilePath))
                {
                    LogService.Instance.LogInfo("MainWindow", $"ClientUpdateList.xml 不存在，使用預設版本號: {defaultVersion}");
                    return defaultVersion;
                }

                // 1.2 如果存在，則讀取 <Version> 值
                XDocument doc = XDocument.Load(xmlFilePath);
                var versionElement = doc.Root?.Element("Version");

                if (versionElement != null && !string.IsNullOrWhiteSpace(versionElement.Value))
                {
                    string version = versionElement.Value.Trim();
                    LogService.Instance.LogInfo("MainWindow", $"從 ClientUpdateList.xml 讀取版本號: {version}");
                    return "v" + version;
                }
                else
                {
                    LogService.Instance.LogInfo("MainWindow", $"ClientUpdateList.xml 中沒有 <Version> 元素或值為空，使用預設版本號: {defaultVersion}");
                    return defaultVersion;
                }
            }
            catch (Exception ex)
            {
                // 1.3 如果過程發生任何問題，則使用預設值，系統還是要順利啟動
                LogService.Instance.LogInfo("MainWindow", $"讀取 ClientUpdateList.xml 時發生錯誤: {ex.Message}，使用預設版本號: {defaultVersion}");
                return defaultVersion;
            }
        }
    }
}
