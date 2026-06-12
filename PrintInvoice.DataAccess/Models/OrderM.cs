using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrintInvoice.DataAccess.Models
{
    [Table("OrderM")]
    public class OrderM
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FileName { get; set; }

        public DateTime? Mas_Date { get; set; }

        [Required]
        [StringLength(50)]
        public string Mas_No { get; set; }

        [Required]
        [StringLength(20)]
        public string Acc_Code { get; set; }

        [StringLength(100)]
        public string Acc_Name { get; set; }

        [StringLength(100)]
        public string Cs_Ref { get; set; }

        [StringLength(100)]
        public string Our_Ref { get; set; }

        [StringLength(500)]
        public string? Remark { get; set; }

        [StringLength(32)]
        public string? Transpot { get; set; }

        [StringLength(32)]
        public string? TranspotChannel { get; set; }

        [StringLength(8)]
        public string? Tax_Ref { get; set; }

        [StringLength(50)]
        public string? ShipmentNo { get; set; }

        [StringLength(50)]
        public string? InvoiceNos { get; set; }

        [StringLength(20)]
        public string? Status { get; set; }
        [StringLength(1)]
        public string? ErpFeedBack_Status { get; set; }

        [StringLength(50)]
        public string? Ship_Device { get; set; }

        [StringLength(50)]
        public string? Ship_Staff { get; set; }

        public DateTime? Ship_Complete_Time { get; set; }

        public DateTime? Excp_Apply_Time { get; set; }

        [StringLength(50)]
        public string? Excp_Device { get; set; }

        [StringLength(50)]
        public string? Excp_Staff { get; set; }

        [StringLength(50)]
        public string? Cancel_Device { get; set; }

        [StringLength(50)]
        public string? Cancel_Staff { get; set; }

        public DateTime? Cancel_Complete_Time { get; set; }

        [StringLength(500)]
        public string? Excp_Remark { get; set; }

        [Required]
        [StringLength(50)]
        public string? CreatedBy { get; set; }

        [Required]
        public DateTime? CreatedTime { get; set; }

        [StringLength(50)]
        public string? UpdatedBy { get; set; }

        public DateTime? UpdatedTime { get; set; }

        [StringLength(1)]
        public string? PrintMark { get; set; }

        [StringLength(1)]
        public string? IsDonated { get; set; }

        [StringLength(10)]
        public string? NpoBan { get; set; }

        [StringLength(60)]
        public string? CarrierId { get; set; }

        [StringLength(10)]
        public string? Cross_Border { get; set; }

    }
} 