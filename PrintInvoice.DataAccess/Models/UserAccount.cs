using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrintInvoice.DataAccess.Models
{
    [Table("UserAccount")]
    public class UserAccount
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string Account { get; set; }

        [Required]
        [StringLength(40)]
        public string AccountName { get; set; }

        [Required]
        [StringLength(10)]
        public string AccountType { get; set; }

        [Required]
        [StringLength(256)]
        public string Paswd { get; set; }

        [Required]
        public bool IsEnabled { get; set; }
                
        [StringLength(100)]
        public string Memo { get; set; }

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