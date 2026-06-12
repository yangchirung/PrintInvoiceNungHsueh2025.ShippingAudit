using System;
using System.Windows;
using System.Windows.Controls;

namespace PrintInvoiceNungHsueh.ShippingAudit.Controls
{
    /// <summary>
    /// PageHeaderControl.xaml 的互動邏輯
    /// </summary>
    public partial class PageHeaderControl : UserControl
    {
        public static readonly DependencyProperty FunctionNameProperty =
            DependencyProperty.Register("FunctionName", typeof(string), typeof(PageHeaderControl), 
                new PropertyMetadata("功能名稱", OnFunctionNameChanged));

        public static readonly RoutedEvent CloseButtonClickEvent =
            EventManager.RegisterRoutedEvent("CloseButtonClick", RoutingStrategy.Bubble, 
                typeof(RoutedEventHandler), typeof(PageHeaderControl));

        public PageHeaderControl()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 功能名稱
        /// </summary>
        public string FunctionName
        {
            get { return (string)GetValue(FunctionNameProperty); }
            set { SetValue(FunctionNameProperty, value); }
        }

        /// <summary>
        /// 關閉按鈕點擊事件
        /// </summary>
        public event RoutedEventHandler CloseButtonClick
        {
            add { AddHandler(CloseButtonClickEvent, value); }
            remove { RemoveHandler(CloseButtonClickEvent, value); }
        }

        private static void OnFunctionNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PageHeaderControl control)
            {
                control.txtFunctionName.Text = e.NewValue?.ToString() ?? "功能名稱";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // 觸發自定義的關閉事件
            RoutedEventArgs args = new RoutedEventArgs(CloseButtonClickEvent, this);
            RaiseEvent(args);
        }
    }
} 