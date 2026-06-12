using System;

namespace PrintInvoice.BusinessComponent.Entity
{
    /// <summary>
    /// 折讓資料 DTO，供查詢與顯示用
    /// </summary>
    public class AllowanceData
    {
        public string AllowanceNo { get; set; }
        public DateTime AllowanceDate { get; set; }
        public decimal AllowanceAmount { get; set; }
        public string InvoiceNo { get; set; }
        public string Mas_No { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string AllowanceVoid { get; set; }
        public int State { get; set; }
        public DateTime? UploadFileToBankPro_1 { get; set; }
        public DateTime? UploadFileToBankPro_2 { get; set; }
        public DateTime? UploadFileToBankPro_4 { get; set; }
        public DateTime? UploadFileToBankPro_5 { get; set; }
        
        /// <summary>
        /// 根據狀態和對應的上傳欄位判斷是否上傳
        /// </summary>
        public string IsUploaded
        {
            get
            {
                return State switch
                {
                    1 => UploadFileToBankPro_1.HasValue ? "是" : "否",
                    2 => UploadFileToBankPro_2.HasValue ? "是" : "否",
                    4 => UploadFileToBankPro_4.HasValue ? "是" : "否",
                    5 => UploadFileToBankPro_5.HasValue ? "是" : "否",
                    _ => "否"
                };
            }
        }
    }
} 