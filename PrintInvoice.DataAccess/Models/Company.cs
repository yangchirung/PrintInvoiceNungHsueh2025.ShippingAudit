using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.DataAccess.Models
{

    [Table("Company")]
    public class Company
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string SellerBan { get; set; }

        [Required]
        [StringLength(40)]
        public string SellerName { get; set; }

        [Required]
        [StringLength(10)]
        public string SystemOid { get; set; }

        [Required]
        [StringLength(20)]
        public string Tel { get; set; }

        [StringLength(100)]
        public string Address { get; set; }

        [Required]
        [StringLength(20)]
        public string CreatedBy { get; set; }

        [Required]
        public DateTime CreatedTime { get; set; }

        [Required]
        [StringLength(20)]
        public string UpdatedBy { get; set; }

        [Required]
        public DateTime? UpdatedTime { get; set; }

    }
}
