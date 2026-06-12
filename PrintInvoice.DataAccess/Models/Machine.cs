using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{
    [Table("Machine")]
    public class Machine
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(10)]
        public string MachineNo { get; set; }

        [Required]
        [StringLength(100)]
        public string InvoicePrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string ShopeeToStoreLabelPrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string ShopeeToHomeLabelPrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string SevenLabelPrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string FamilyMartLabelPrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string HiLifeLabelPrinter { get; set; }

        [Required]
        [StringLength(100)]
        public string ComputerName { get; set; }

        [Required]
        public bool IsEnabled { get; set; }

        [Required]
        [StringLength(20)]
        public string CreatedBy { get; set; }

        [Required]
        public DateTime CreatedTime { get; set; }

        [Required]
        [StringLength(20)]
        public string UpdatedBy { get; set; }

        public DateTime? UpdatedTime { get; set; }

    }
}
