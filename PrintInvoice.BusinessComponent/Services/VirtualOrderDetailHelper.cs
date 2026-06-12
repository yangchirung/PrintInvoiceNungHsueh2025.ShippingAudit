using System;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// 運費與虛擬收入品項(99901 應稅／99902 免稅)：無實體條碼，出貨完成時自動帶入掃描量與發票／回饋檔。
    /// </summary>
    public static class VirtualOrderDetailHelper
    {
        public static string NormStkC(OrderDetail od) => od?.Stk_C?.Trim() ?? "";

        /// <summary>揀貨刷讀畫面排除、完成出貨時自動補掃描量。</summary>
        public static bool IsNoBarcodeScanLine(OrderDetail od)
        {
            if (od == null) return false;
            var c = NormStkC(od);
            if (c.Length < 3 || c.Length >= 7 || !c.StartsWith("999", StringComparison.Ordinal)) return false;
            if (Is99901(od) || Is99902(od)) return true;
            return (od.Stk_Name ?? "").Contains("運費");
        }

        /// <summary>發票金額／數量與運費相同規則：以出貨數 Stk_Qty 計。</summary>
        public static bool InvoiceQtyUseStkQty(OrderDetail od) => IsNoBarcodeScanLine(od);

        public static bool Is99901(OrderDetail od) =>
            string.Equals(NormStkC(od), "99901", StringComparison.OrdinalIgnoreCase);

        public static bool Is99902(OrderDetail od) =>
            string.Equals(NormStkC(od), "99902", StringComparison.OrdinalIgnoreCase);

        public static bool IsShippingFeeLine(OrderDetail od) =>
            IsNoBarcodeScanLine(od) && !Is99901(od) && !Is99902(od);
    }
}
