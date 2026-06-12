using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{
    [Table("SplitPdf")]
    public class SplitPdf
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public DateTime SplitDate { get; set; }

        [Required]
        [StringLength(100)]
        public string OriginalFileName { get; set; }

        [Required]
        [StringLength(100)]
        public string SplitFileName { get; set; }

        [Required]
        [StringLength(20)]
        public string TranspotChannel { get; set; }

        [Required]
        [StringLength(30)]
        public string Cs_Ref { get; set; }

        [Required]
        [StringLength(1)]
        public string Result { get; set; }

        [Required]
        [StringLength(200)]
        public string FilePath { get; set; }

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
