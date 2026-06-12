using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{
    [Table("PosInvoiceDetail")]
    public class PosInvoiceDetail
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int OID { get; set; }

        [Required]
        [StringLength(10)]
        public string InvoiceNo { get; set; }

        [Required]
        public int InvoiceOid { get; set; }

        public int? SequenceNo { get; set; }

        [StringLength(256)]
        public string ItemName { get; set; }

        [Column(TypeName = "decimal(13,5)")]
        public decimal? Qty { get; set; }

        [StringLength(8)]
        public string Unit { get; set; }

        [Column(TypeName = "decimal(13,2)")]
        public decimal? UnitPrice { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? SalesAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? FreeTaxSalesAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? ZeroTaxSalesAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? TaxAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? TotalAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? DiscountAmt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? HealthyAmt { get; set; }

        [StringLength(20)]
        public string RelateNumber { get; set; }

        [StringLength(200)]
        public string? Remark { get; set; }

        [StringLength(20)]
        public string ItemID { get; set; }

        [StringLength(1)]
        public string TaxType { get; set; }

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
