using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{
    [Table("PosInvoice")]
    public class PosInvoice
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int OID { get; set; }

        [Required]
        [StringLength(10)]
        public string InvoiceNo { get; set; }

        [Required]
        public DateTime InvoiceDate { get; set; }

        [Required]
        public DateTime BusinessDate { get; set; }

        [Required]
        [StringLength(40)]
        public string? OrderNo { get; set; }

        [StringLength(50)]
        public string? Mas_No { get; set; }

        [StringLength(50)]
        public string? ShipmentNo { get; set; }

        [StringLength(50)]
        public string? AllowanceNo { get; set; }

        public DateTime? AllowanceDate { get; set; }

        [StringLength(10)]
        public string? SellerBAN { get; set; }

        [StringLength(6)]
        public string? StoreCode { get; set; }

        [StringLength(20)]
        public string? StoreName { get; set; }

        [StringLength(6)]
        public string? RegisterCode { get; set; }

        [StringLength(10)]
        public string? BuyerBAN { get; set; }

        [StringLength(1)]
        public string TaxType { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? TaxRate { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? SalesAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? FreeTaxSalesAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? ZeroTaxSalesAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? TaxAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? TotalAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? DiscountAmt { get; set; }

        [Column(TypeName = "NUMERIC(10,2)")]
        public decimal? HealthyAmt { get; set; }

        [StringLength(20)]
        public string? RandomNumber { get; set; }

        [StringLength(1)]
        public string? PrintMark { get; set; }

        [StringLength(1)]
        public string? DonateMark { get; set; }

        [StringLength(6)]
        public string? CarrierType { get; set; }

        [StringLength(60)]
        public string? CarrierId1 { get; set; }

        [StringLength(60)]
        public string? CarrierId2 { get; set; }

        [StringLength(50)]
        public string? NPOBAN { get; set; }

        [StringLength(10)]
        public string? OldInvoiceNo { get; set; }

        public int? UploadMark { get; set; }

        public int? ActionState { get; set; }

        public int? State { get; set; }

        [StringLength(100)]
        public string? MainRemark { get; set; }

        [StringLength(10)]
        public string? Identifier { get; set; }

        [StringLength(60)]
        public string? MemberId { get; set; }

        [StringLength(10)]
        public string? CheckNo { get; set; }

        [StringLength(20)]
        public string? RelateNumber { get; set; }

        [StringLength(2)]
        public string? InvoiceType { get; set; }

        [StringLength(1)]
        public string? GroupMark { get; set; }

        public DateTime? CancelDate { get; set; }

        [StringLength(20)]
        public string? CancelReason { get; set; }

        [StringLength(200)]
        public string? CancelRemark { get; set; }

        [StringLength(60)]
        public string? ReturnTaxDocumentNo { get; set; }

        [StringLength(200)]
        public string? Remark { get; set; }

        public DateTime? UploadFileToBankPro_1 { get; set; }

        public DateTime? UploadFileToBankPro_2 { get; set; }

        public DateTime? UploadFileToBankPro_4 { get; set; }

        public DateTime? UploadFileToBankPro_5 { get; set; }

        [StringLength(200)]
        public string? BuyerName { get; set; }

        [StringLength(10)]
        public string? Cross_Border { get; set; }

        [Required]
        [StringLength(20)]
        public string CreatedBy { get; set; }

        [Required]
        public DateTime CreatedTime { get; set; }

        [StringLength(20)]
        public string UpdatedBy { get; set; }

        public DateTime? UpdatedTime { get; set; }
    }
}
