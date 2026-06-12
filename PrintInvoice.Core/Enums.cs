using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.Core
{
    public static class Enums
    {
        public enum Environments
        {
            Production,//正式區 
            Test //測試區
        }

        public enum AccountTypeEnum
        {
            Admin,//管理者帳號 
            User //一般帳號
        }

        public enum OperationMode
        {
            Add, //新增
            Edit, //修改
            Delete, //刪除
            View,   //瀏覽
            Query   //查詢
        }

        public enum TranspotChannel
        {
            萊爾富,        
            全家, 
            蝦皮店到店,
            店到家宅配,
            賣家宅配,
            Seven_Eleven // 實際的 CSV 資料是 7ELEVEN
        }

        public enum OrderStatus
        {
            Empty,// Nothing
            ScanningMasNo, // 掃描揀貨單號
            ScanningProductPart, // 商品掃描中 (部分商品)
            ScanningProductAll, // 商品掃描中 (全部商品掃描完成)
            FinishPart, // 部份出貨
            FinishAll, // 全部出貨
            Deleted, // 刪單
            AbnormalSend       // 異常處理送出
        }

        public enum UploadFileType
        {
            Pos_Invoice,           // 發票開立
            Pos_InvoiceDelete,     // 發票作廢
            Pos_Allowance,         // 折讓開立
            Pos_AllowanceDelete    // 折讓作廢
        }

        public enum PrintInvoiceType
        {
            Invoice,           // 發票開立
            InvoiceReprint,    // 發票重印
            Allowance         // 折讓開立
        }
    }
}
