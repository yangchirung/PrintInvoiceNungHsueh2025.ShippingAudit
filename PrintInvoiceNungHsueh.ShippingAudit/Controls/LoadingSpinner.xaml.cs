using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System;

namespace PrintInvoiceNungHsueh.ShippingAudit.Controls
{
    /// <summary>
    /// LoadingSpinner.xaml 的互動邏輯
    /// </summary>
    public partial class LoadingSpinner : UserControl
    {
        private Storyboard? _spinnerAnimation;

        public LoadingSpinner()
        {
            InitializeComponent();
            _spinnerAnimation = (Storyboard)FindResource("SpinnerAnimation");
        }

        /// <summary>
        /// 顯示載入動畫
        /// </summary>
        /// <param name="message">載入訊息，預設為"處理中..."</param>
        public void Show(string message = "處理中...")
        {
            try
            {
                LoadingText.Text = message;
                this.Visibility = Visibility.Visible;
                
                // 確保動畫開始播放
                if (_spinnerAnimation != null)
                {
                    // 先停止動畫，確保重新開始
                    _spinnerAnimation.Stop();
                    
                    // 開始播放動畫
                    _spinnerAnimation.Begin();
                    
                    // 強制更新 UI
                    this.InvalidateVisual();
                }
            }
            catch (Exception ex)
            {
                // LoadingSpinner Show 方法發生錯誤的處理
            }
        }

        /// <summary>
        /// 隱藏載入動畫
        /// </summary>
        public void Hide()
        {
            _spinnerAnimation?.Stop();
            this.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// 更新載入訊息
        /// </summary>
        /// <param name="message">新的載入訊息</param>
        public void UpdateMessage(string message)
        {
            LoadingText.Text = message;
        }
    }
}

