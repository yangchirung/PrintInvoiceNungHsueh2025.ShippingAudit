using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrintInvoice.DataAccess.Models
{
    [Table("InvoiceRange")]
    public class InvoiceRange
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public int StartMonth { get; set; }

        [Required]
        public int EndMonth { get; set; }

        [Required]
        [StringLength(10)]
        public string InvoiceStart { get; set; }

        [Required]
        [StringLength(10)]
        public string InvoiceEnd { get; set; }

        [Required]
        [StringLength(10)]
        public string InvoiceLast { get; set; }

        [Required]
        [StringLength(1)]
        public string InvoiceType { get; set; }

        [Required]
        public int SafetyQty { get; set; }

        [Required]
        public int UseQty { get; set; }

        [Required]
        public bool IsActive { get; set; } = true;

        [StringLength(100)]
        public string Memo { get; set; }

        [Required]
        [StringLength(20)]
        public string CreatedBy { get; set; }

        [Required]
        public DateTime CreatedTime { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string UpdatedBy { get; set; }

        public DateTime? UpdatedTime { get; set; }
    }
} 