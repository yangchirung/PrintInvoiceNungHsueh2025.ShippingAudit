using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Linq;
using PrintInvoice.BusinessComponent.Services;
using PrintInvoice.DataAccess.Models;
using PrintInvoiceNungHsueh.ShippingAudit.Pages.PosInvoice;
using PrintInvoice.Core;
using static PrintInvoice.Core.Enums;

namespace PrintInvoiceNungHsueh.ShippingAudit.Pages.SystemManagement
{
    /// <summary>
    /// 發票刪除按鈕可見性轉換器
    /// 根據以下條件決定是否顯示刪除按鈕：
    /// 0. 登入者必須是管理者帳號 (AccountType = Admin)
    /// 1. PosInvoice.State = 1 (發票開立狀態)
    /// 2. 此發票號碼都沒有開立過折讓單號 (PosInvoice.State = 4)
    /// 3. 發票未作廢 (InvoiceVoid != "是")
    /// 4. Cross_Border 非「跨境」「零元」(此類不顯示刪除／作廢)
    /// 
    /// 顯示邏輯：
    /// - 如果登入者是一般帳號則不會顯示刪除按鈕
    /// - 如果登入者是管理者帳號，才會走以下判斷：
    /// - 只有當發票狀態為開立(State=1)時才可能顯示刪除按鈕
    /// - 如果發票有開立過折讓單(State=4)，則不顯示刪除按鈕
    /// - 如果發票已作廢，則不顯示刪除按鈕
    /// - 如果 Cross_Border 為「跨境」或「零元」，則不顯示刪除按鈕
    /// - 只有同時滿足以上四個條件時，才顯示刪除按鈕
    /// </summary>
    public class InvoiceDeleteButtonVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                // 條件0: 檢查登入者是否為管理者帳號
                // 如果是一般帳號，則不顯示刪除按鈕
                if (Setting.AccountType != AccountTypeEnum.Admin)
                {
                    return Visibility.Collapsed;
                }

                // 檢查是否為 PosInvoiceData 類型
                if (value is PosInvoiceQueryPage.PosInvoiceData invoiceData)
                {
                    // 條件1: State 必須等於 1 (發票開立狀態)
                    // 只有開立狀態的發票才能被刪除
                    if (invoiceData.State != 1)
                    {
                        return Visibility.Collapsed;
                    }

                    // 條件2: 檢查此發票號碼是否有開立過折讓單號 (State = 4)
                    // 如果有折讓單，則不顯示刪除按鈕
                    // 因為有折讓單的發票不能直接刪除
                    if (invoiceData.HasAllowance)
                    {
                        return Visibility.Collapsed;
                    }
                    
                    // 條件3: 如果 InvoiceVoid = "是"（已作廢），則不顯示刪除按鈕
                    // 已作廢的發票不需要再刪除
                    if (invoiceData.InvoiceVoid == "是")
                    {
                        return Visibility.Collapsed;
                    }

                    // 條件4: 跨境、零元內部序號發票不允許由此作廢
                    if (invoiceData.Cross_Border == "跨境" || invoiceData.Cross_Border == "零元")
                    {
                        return Visibility.Collapsed;
                    }

                    // 顯示刪除按鈕（當 State = 1 且沒有折讓單且未作廢且為正式發票時）
                    // 只有同時滿足以上四個條件時，才顯示刪除按鈕
                    return Visibility.Visible;
                }

                // 如果不是預期的資料類型，則不顯示按鈕
                return Visibility.Collapsed;
            }
            catch (Exception)
            {
                // 發生錯誤時不顯示按鈕，確保系統穩定性
                return Visibility.Collapsed;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 不需要反向轉換
            throw new NotImplementedException();
        }
    }
}
