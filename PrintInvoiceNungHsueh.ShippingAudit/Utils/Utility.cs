using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows;
using System.Windows.Media.Animation;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement;
using System.Net;
using System.Drawing.Printing;
using System.Security.Cryptography;
using PrintInvoice.Core;

namespace PrintInvoiceNungHsueh.ShippingAudit.Utils
{
    /// <summary>
    /// 提供共用函式的工具類別
    /// </summary>
    public static class Utility
    {
        /// <summary>
        /// 取得電腦名稱
        /// </summary>
        /// <returns>電腦名稱字串</returns>
        public static string GetComputerName()
        {
            try
            {
                return Environment.MachineName;
            }
            catch (Exception)
            {
                // 如果 Environment.MachineName 失敗，嘗試使用 Dns.GetHostName()
                try
                {
                    return Dns.GetHostName();
                }
                catch (Exception)
                {
                    // 如果都失敗，返回預設值
                    return "Unknown";
                }
            }
        }

        /// <summary>
        /// 關閉頁面，如果有上一頁則返回上一頁，否則回到主視窗初始畫面
        /// </summary>
        /// <param name="currentPage">當前頁面</param>
        public static void ClosePage(Page currentPage)
        {
            var mainWindow = Window.GetWindow(currentPage) as MainWindow;
            if (mainWindow != null)
            {
                // 移除視窗選單中的功能名稱
                mainWindow.RemoveFromWindowMenu(currentPage);

                // 移除頁面快取
                mainWindow.RemovePageCache(currentPage);

                // 清空導航資料
                mainWindow.ClearNavigationData();

                // 檢查是否有其他已開啟的視窗
                if (mainWindow.HasOpenPages())
                {
                    // 獲取最後一個開啟的頁面並導航到該頁面
                    var lastOpenPage = mainWindow.GetLastOpenPage();
                    if (lastOpenPage != null)
                    {
                        // 創建淡出動畫
                        var fadeOut = new DoubleAnimation
                        {
                            From = 1,
                            To = 0,
                            Duration = TimeSpan.FromMilliseconds(300)
                        };

                        // 設置動畫完成後的回調
                        fadeOut.Completed += (s, e) =>
                        {
                            // 導航到最後開啟的頁面
                            mainWindow.NavigateToLastOpenPage(lastOpenPage);
                        };

                        // 開始淡出動畫
                        currentPage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                    }
                    else
                    {
                        // 如果沒有其他開啟的頁面，則回到主視窗初始畫面
                        var fadeOut = new DoubleAnimation
                        {
                            From = 1,
                            To = 0,
                            Duration = TimeSpan.FromMilliseconds(300)
                        };

                        fadeOut.Completed += (s, e) =>
                        {
                            mainWindow.ShowDefaultImage();
                        };

                        currentPage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                    }
                }
                else
                {
                    // 如果沒有其他開啟的頁面，則回到主視窗初始畫面
                    var fadeOut = new DoubleAnimation
                    {
                        From = 1,
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(300)
                    };

                    fadeOut.Completed += (s, e) =>
                    {
                        mainWindow.ShowDefaultImage();
                    };

                    currentPage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                }
            }
            else
            {
                // 如果無法獲取主視窗，使用傳統的導航返回
                var navigationService = currentPage?.NavigationService;
                if (navigationService != null && navigationService.CanGoBack)
                {
                    var fadeOut = new DoubleAnimation
                    {
                        From = 1,
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(300)
                    };

                    fadeOut.Completed += (s, e) =>
                    {
                        navigationService.GoBack();
                    };

                    currentPage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                }
            }
        }

        /// <summary>
        /// 取得目前電腦所安裝的印表機名稱
        /// </summary>
        /// <returns>印表機名稱列表</returns>
        public static List<string> GetInstalledPrinters()
        {
            try
            {
                var printers = new List<string>();
                // 在第一筆加入請選擇選項
                printers.Add("請選擇");
                foreach (string printer in PrinterSettings.InstalledPrinters)
                {
                    printers.Add(printer);
                }
                return printers;
            }
            catch (Exception)
            {
                // 如果取得印表機列表失敗，返回空列表
                return new List<string>();
            }
        }

        /// <summary>
        /// 取得目前電腦所安裝的預設印表機名稱
        /// </summary>
        /// <returns>預設印表機名稱，如果沒有預設印表機則返回空字串</returns>
        public static string GetDefaultPrinter()
        {
            try
            {
                var settings = new PrinterSettings();
                return settings.PrinterName;
            }
            catch (Exception)
            {
                // 如果取得預設印表機失敗，返回空字串
                return string.Empty;
            }
        }

        public static bool IsInitSystem()
        {
            bool isOK = true;

            if (string.IsNullOrEmpty(Setting.MachineNo)
                || string.IsNullOrEmpty(Setting.InvoicePrinter)
                || string.IsNullOrEmpty(Setting.FamilyMartLabelPrinter)
                || string.IsNullOrEmpty(Setting.HiLifeLabelPrinter)
                || string.IsNullOrEmpty(Setting.SevenLabelPrinter)
                || string.IsNullOrEmpty(Setting.ShopeeToStoreLabelPrinter)
                || string.IsNullOrEmpty(Setting.ShopeeToHomeLabelPrinter))
            {
                isOK = false;
            }
            
            return isOK;
        }

        /// <summary>
        /// 根據運輸通路選擇印表機
        /// </summary>
        /// <param name="transpotChannel">運輸通路</param>
        /// <returns>印表機名稱</returns>
        public static string GetPrinterByTranspotChannel(string transpotChannel)
        {
            switch (transpotChannel)
            {
                case "全家":
                    return Setting.FamilyMartLabelPrinter;
                case "Seven_Eleven":
                    return Setting.SevenLabelPrinter;
                case "蝦皮店到店":                    
                    return Setting.ShopeeToStoreLabelPrinter;
                case "店到家宅配":                    
                    return Setting.ShopeeToHomeLabelPrinter;
                case "萊爾富":
                    return Setting.HiLifeLabelPrinter;
                default:
                    return null; // 不支援的通路
            }
        }

        /// <summary>
        /// 列印PDF檔案
        /// </summary>
        /// <param name="pdfPath">PDF檔案路徑</param>
        /// <param name="printerName">印表機名稱</param>
        /// <returns>列印是否成功</returns>
        public static async Task<bool> PrintPdfFileAsync(string pdfPath, string printerName)
        {
            try
            {
                using (var document = PdfiumViewer.PdfDocument.Load(pdfPath))
                {
                    using (var printDoc = document.CreatePrintDocument())
                    {
                        printDoc.PrinterSettings.PrinterName = printerName;
                        printDoc.Print();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return false;
            }
        }
    }
}
