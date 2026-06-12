using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PrintInvoiceNungHsueh.ShippingAudit.Controls;

namespace PrintInvoiceNungHsueh.ShippingAudit.Services
{
    /// <summary>
    /// 全域載入服務，提供轉圈圈載入功能
    /// </summary>
    public static class LoadingService
    {
        private static LoadingSpinner? _currentSpinner;
        private static Grid? _currentContainer;
        private static LoadingSpinner? _globalSpinner;
        private static Window? _mainWindow;

        /// <summary>
        /// 顯示全域載入動畫（鎖住整個 MainWindow）
        /// </summary>
        /// <param name="message">載入訊息，預設為"處理中..."</param>
        public static void ShowGlobalLoading(string message = "處理中...")
        {
            try
            {
                // 確保在 UI 執行緒上執行
                if (Application.Current?.MainWindow?.Dispatcher != null && 
                    !Application.Current.MainWindow.Dispatcher.CheckAccess())
                {
                    Application.Current.MainWindow.Dispatcher.Invoke(() => ShowGlobalLoading(message));
                    return;
                }

                // 如果已經有全域載入動畫在顯示，先隱藏
                HideGlobalLoading();

                // 獲取主視窗
                _mainWindow = Application.Current?.MainWindow;
                if (_mainWindow == null)
                {
                    return;
                }

                // 建立新的全域載入控制項
                _globalSpinner = new LoadingSpinner();

                // 找到主視窗的根容器
                var rootElement = _mainWindow.Content as FrameworkElement;
                Grid? targetGrid = null;

                // 1. 檢查是否直接是 Grid
                if (rootElement is Grid grid)
                {
                    targetGrid = grid;
                }
                // 2. 如果是 Border，尋找其子元素中的 Grid
                else if (rootElement is Border border && border.Child is Grid borderGrid)
                {
                    targetGrid = borderGrid;
                }
                // 3. 如果都不是，嘗試尋找任何 Grid
                else
                {
                    targetGrid = FindGridInVisualTree(rootElement);
                }

                // 如果還是找不到，嘗試直接從主視窗的 Content 開始尋找
                if (targetGrid == null && _mainWindow.Content is FrameworkElement mainContent)
                {
                    targetGrid = FindGridInVisualTree(mainContent);
                }

                if (targetGrid != null)
                {
                    // 將載入動畫添加到目標 Grid
                    targetGrid.Children.Add(_globalSpinner);
                    
                    // 設置 Grid 位置，讓載入動畫覆蓋整個視窗
                    if (targetGrid.RowDefinitions.Count > 0)
                    {
                        Grid.SetRowSpan(_globalSpinner, targetGrid.RowDefinitions.Count);
                        // 如果 Grid 有多個 Row，設置為從第一個 Row 開始
                        Grid.SetRow(_globalSpinner, 0);
                    }
                    if (targetGrid.ColumnDefinitions.Count > 0)
                        Grid.SetColumnSpan(_globalSpinner, targetGrid.ColumnDefinitions.Count);
                    
                    // 設置 Z-Index 確保在最上層
                    Panel.SetZIndex(_globalSpinner, 10000);
                    
                    // 鎖住主視窗，防止用戶操作
                    _mainWindow.IsEnabled = false;
                }

                // 顯示載入動畫
                if (_globalSpinner != null)
                {
                    _globalSpinner.Show(message);
                }
            }
            catch (Exception ex)
            {
                // 顯示全域載入動畫時發生錯誤的處理
            }
        }

        /// <summary>
        /// 隱藏全域載入動畫
        /// </summary>
        public static void HideGlobalLoading()
        {
            try
            {
                if (_globalSpinner != null && _mainWindow != null)
                {
                    // 確保在 UI 執行緒上執行
                    if (!_mainWindow.Dispatcher.CheckAccess())
                    {
                        _mainWindow.Dispatcher.Invoke(HideGlobalLoading);
                        return;
                    }

                    _globalSpinner.Hide();
                    
                    // 從主視窗的根容器移除載入動畫
                    var rootElement = _mainWindow.Content as FrameworkElement;
                    Grid? targetGrid = null;

                    // 1. 檢查是否直接是 Grid
                    if (rootElement is Grid grid)
                    {
                        targetGrid = grid;
                    }
                    // 2. 如果是 Border，尋找其子元素中的 Grid
                    else if (rootElement is Border border && border.Child is Grid borderGrid)
                    {
                        targetGrid = borderGrid;
                    }
                    // 3. 如果都不是，嘗試尋找任何 Grid
                    else
                    {
                        targetGrid = FindGridInVisualTree(rootElement);
                    }

                    // 如果還是找不到，嘗試直接從主視窗的 Content 開始尋找
                    if (targetGrid == null && _mainWindow.Content is FrameworkElement mainContent)
                    {
                        targetGrid = FindGridInVisualTree(mainContent);
                    }

                    if (targetGrid != null)
                    {
                        targetGrid.Children.Remove(_globalSpinner);
                    }
                    
                    // 解除主視窗的鎖定
                    _mainWindow.IsEnabled = true;
                    
                    _globalSpinner = null;
                    _mainWindow = null;
                }
            }
            catch (Exception ex)
            {
                // 隱藏全域載入動畫時發生錯誤的處理
            }
        }

        /// <summary>
        /// 更新全域載入訊息
        /// </summary>
        /// <param name="message">新的載入訊息</param>
        public static void UpdateGlobalLoadingMessage(string message)
        {
            try
            {
                if (_globalSpinner != null)
                {
                    if (!_globalSpinner.Dispatcher.CheckAccess())
                    {
                        _globalSpinner.Dispatcher.Invoke(() => UpdateGlobalLoadingMessage(message));
                        return;
                    }

                    _globalSpinner.UpdateMessage(message);
                }
            }
            catch (Exception ex)
            {
                // 更新全域載入訊息時發生錯誤的處理
            }
        }

        /// <summary>
        /// 執行非同步操作並顯示全域載入動畫
        /// </summary>
        /// <param name="asyncOperation">要執行的非同步操作</param>
        /// <param name="loadingMessage">載入訊息，預設為"處理中..."</param>
        /// <returns>非同步操作的結果</returns>
        public static async Task<T> ExecuteWithGlobalLoadingAsync<T>(Func<Task<T>> asyncOperation, string loadingMessage = "處理中...")
        {
            try
            {
                ShowGlobalLoading(loadingMessage);
                var result = await asyncOperation();
                return result;
            }
            finally
            {
                HideGlobalLoading();
            }
        }

        /// <summary>
        /// 執行非同步操作並顯示全域載入動畫（無回傳值）
        /// </summary>
        /// <param name="asyncOperation">要執行的非同步操作</param>
        /// <param name="loadingMessage">載入訊息，預設為"處理中..."</param>
        public static async Task ExecuteWithGlobalLoadingAsync(Func<Task> asyncOperation, string loadingMessage = "處理中...")
        {
            try
            {
                ShowGlobalLoading(loadingMessage);
                await asyncOperation();
            }
            finally
            {
                HideGlobalLoading();
            }
        }

        /// <summary>
        /// 顯示載入動畫
        /// </summary>
        /// <param name="container">要顯示載入動畫的容器（通常是 Grid 或 Window）</param>
        /// <param name="message">載入訊息，預設為"處理中..."</param>
        public static void ShowLoading(FrameworkElement container, string message = "處理中...")
        {
            try
            {
                // 確保在 UI 執行緒上執行
                if (!container.Dispatcher.CheckAccess())
                {
                    container.Dispatcher.Invoke(() => ShowLoading(container, message));
                    return;
                }

                // 如果已經有載入動畫在顯示，先隱藏
                HideLoading();

                // 建立新的載入控制項
                _currentSpinner = new LoadingSpinner();

                // 嘗試找到合適的 Grid 容器
                Grid? targetGrid = null;

                // 1. 檢查容器本身是否為 Grid
                if (container is Grid gridContainer)
                {
                    targetGrid = gridContainer;
                }

                // 2. 如果容器不是 Grid，嘗試尋找父級 Grid
                if (targetGrid == null)
                {
                    targetGrid = FindParentGrid(container);
                }

                // 3. 如果還是找不到，嘗試尋找 Window 的 Grid
                if (targetGrid == null)
                {
                    var window = FindParentWindow(container);
                    if (window != null)
                    {
                        targetGrid = window.Content as Grid;
                    }
                }

                // 4. 如果還是找不到，嘗試尋找 Page 的 Grid
                if (targetGrid == null && container is Page pageContainer1)
                {
                    targetGrid = FindParentGrid(pageContainer1);
                }

                // 5. 如果還是找不到，嘗試直接使用 Page 的根 Grid
                if (targetGrid == null && container is Page pageContainer2)
                {
                    targetGrid = pageContainer2.Content as Grid;
                }

                if (targetGrid != null)
                {
                    _currentContainer = targetGrid;
                    _currentContainer.Children.Add(_currentSpinner);
                    
                    // 設置 Grid 位置，讓載入動畫覆蓋整個容器
                    if (_currentContainer.RowDefinitions.Count > 0)
                        Grid.SetRowSpan(_currentSpinner, _currentContainer.RowDefinitions.Count);
                    if (_currentContainer.ColumnDefinitions.Count > 0)
                        Grid.SetColumnSpan(_currentSpinner, _currentContainer.ColumnDefinitions.Count);
                    
                    // 設置 Z-Index 確保在最上層
                    Panel.SetZIndex(_currentSpinner, 9999);
                }
                else
                {
                    return;
                }

                // 顯示載入動畫
                if (_currentSpinner != null)
                {
                    _currentSpinner.Show(message);
                }
            }
            catch (Exception ex)
            {
                // 顯示載入動畫時發生錯誤的處理
            }
        }

        /// <summary>
        /// 隱藏載入動畫
        /// </summary>
        public static void HideLoading()
        {
            try
            {
                if (_currentSpinner != null && _currentContainer != null)
                {
                    // 確保在 UI 執行緒上執行
                    if (!_currentContainer.Dispatcher.CheckAccess())
                    {
                        _currentContainer.Dispatcher.Invoke(HideLoading);
                        return;
                    }

                    _currentSpinner.Hide();
                    _currentContainer.Children.Remove(_currentSpinner);
                    _currentSpinner = null;
                    _currentContainer = null;
                }
            }
            catch (Exception ex)
            {
                // 隱藏載入動畫時發生錯誤的處理
            }
        }

        /// <summary>
        /// 更新載入訊息
        /// </summary>
        /// <param name="message">新的載入訊息</param>
        public static void UpdateLoadingMessage(string message)
        {
            try
            {
                if (_currentSpinner != null)
                {
                    if (!_currentSpinner.Dispatcher.CheckAccess())
                    {
                        _currentSpinner.Dispatcher.Invoke(() => UpdateLoadingMessage(message));
                        return;
                    }

                    _currentSpinner.UpdateMessage(message);
                }
            }
            catch (Exception ex)
            {
                // 更新載入訊息時發生錯誤的處理
            }
        }

        /// <summary>
        /// 執行非同步操作並顯示載入動畫
        /// </summary>
        /// <param name="container">要顯示載入動畫的容器</param>
        /// <param name="asyncOperation">要執行的非同步操作</param>
        /// <param name="loadingMessage">載入訊息，預設為"處理中..."</param>
        /// <returns>非同步操作的結果</returns>
        public static async Task<T> ExecuteWithLoadingAsync<T>(FrameworkElement container, Func<Task<T>> asyncOperation, string loadingMessage = "處理中...")
        {
            try
            {
                ShowLoading(container, loadingMessage);
                var result = await asyncOperation();
                return result;
            }
            finally
            {
                HideLoading();
            }
        }

        /// <summary>
        /// 執行非同步操作並顯示載入動畫（無回傳值）
        /// </summary>
        /// <param name="container">要顯示載入動畫的容器</param>
        /// <param name="asyncOperation">要執行的非同步操作</param>
        /// <param name="loadingMessage">載入訊息，預設為"處理中..."</param>
        public static async Task ExecuteWithLoadingAsync(FrameworkElement container, Func<Task> asyncOperation, string loadingMessage = "處理中...")
        {
            try
            {
                ShowLoading(container, loadingMessage);
                await asyncOperation();
            }
            finally
            {
                HideLoading();
            }
        }

        /// <summary>
        /// 尋找父級 Grid
        /// </summary>
        private static Grid? FindParentGrid(FrameworkElement element)
        {
            var parent = element.Parent as FrameworkElement;
            while (parent != null)
            {
                if (parent is Grid grid)
                    return grid;
                parent = parent.Parent as FrameworkElement;
            }
            return null;
        }

        /// <summary>
        /// 尋找父級 Window
        /// </summary>
        private static Window? FindParentWindow(FrameworkElement element)
        {
            var parent = element.Parent as FrameworkElement;
            while (parent != null)
            {
                if (parent is Window window)
                    return window;
                parent = parent.Parent as FrameworkElement;
            }
            return null;
        }

        /// <summary>
        /// 在視覺樹中尋找 Grid
        /// </summary>
        private static Grid? FindGridInVisualTree(FrameworkElement? element)
        {
            if (element == null) return null;

            // 檢查當前元素是否為 Grid
            if (element is Grid grid)
                return grid;

            // 檢查子元素
            if (element is Panel panel)
            {
                foreach (var child in panel.Children)
                {
                    if (child is FrameworkElement childElement)
                    {
                        var foundGrid = FindGridInVisualTree(childElement);
                        if (foundGrid != null)
                            return foundGrid;
                    }
                }
            }
            else if (element is ContentControl contentControl && contentControl.Content is FrameworkElement contentElement)
            {
                return FindGridInVisualTree(contentElement);
            }
            else if (element is Border border && border.Child is FrameworkElement borderChild)
            {
                return FindGridInVisualTree(borderChild);
            }

            return null;
        }
    }
}

