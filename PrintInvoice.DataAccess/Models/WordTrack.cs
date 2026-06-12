using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{
    [Table("WordTrack")]
    public class WordTrack
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        [StringLength(10)]
        public string Month { get; set; }

        [Required]
        [StringLength(2)]
        public string Track { get; set; }

        [Required]
        [StringLength(2)]
        public string InvoiceClass { get; set; }

        [Required]
        [StringLength(2)]
        public string InvoiceTypeID { get; set; }

        [Required]
        [StringLength(2)]
        public string TrackKind { get; set; }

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
