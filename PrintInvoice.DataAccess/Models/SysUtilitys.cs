using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrintInvoice.DataAccess.Models
{
    [Table("SysUtilitys")]
    public class SysUtilitys
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ItemType { get; set; }

        [Required]
        [StringLength(50)]
        public string ItemNo { get; set; }

        [StringLength(100)]
        public string? ItemName { get; set; }

        [StringLength(500)]
        public string? Value1 { get; set; }

        [StringLength(500)]
        public string? Value2 { get; set; }

        [StringLength(500)]
        public string? Value3 { get; set; }

        [StringLength(500)]
        public string? Value4 { get; set; }

        [StringLength(500)]
        public string? Value5 { get; set; }
    }
} 