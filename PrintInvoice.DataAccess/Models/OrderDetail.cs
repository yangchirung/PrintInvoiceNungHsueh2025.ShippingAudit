using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel;

namespace PrintInvoice.DataAccess.Models
{
    [Table("OrderDetail")]
    public class OrderDetail : INotifyPropertyChanged
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int OrderMId { get; set; }

        [Required]
        [StringLength(50)]
        public string Stk_C { get; set; }

        [StringLength(500)]
        public string Stk_Name { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? Net_Price { get; set; }

        [Required]
        public int Stk_Qty { get; set; }

        [Required]
        public int Tax_Type { get; set; }
       
        public int Item_Pk_No { get; set; }
        
        [StringLength(128)]
        public string Item_Remark { get; set; }

        [Required]
        public int Stk_Scanned_Qty { get; set; }

  
        [Required]
        [StringLength(50)]
        public string CreatedBy { get; set; }

        [Required]
        public DateTime CreatedTime { get; set; }

        [StringLength(50)]
        public string? UpdatedBy { get; set; }

        public DateTime? UpdatedTime { get; set; }

        [ForeignKey("OrderMId")]
        public virtual OrderM OrderM { get; set; }

        // 計算屬性：是否已完成掃描
        [NotMapped]
        public bool IsCompleted => Stk_Scanned_Qty >= Stk_Qty;

        // 計算屬性：是否正在處理中
        [NotMapped]
        public bool IsProcessing { get; set; } = false;

        // 計算屬性：是否已有掃描數量
        [NotMapped]
        public bool HasScannedQty => Stk_Scanned_Qty > 0;

        // 計算屬性：minus.png 是否可用
        [NotMapped]
        public bool IsMinusEnabled { get; set; } = true;

        // 計算屬性：是否顯示差值
        [NotMapped]
        public bool ShowDifference => Stk_Scanned_Qty > 0 && Stk_Scanned_Qty != Stk_Qty;

        // 計算屬性：差值文字
        [NotMapped]
        public string DifferenceText => Stk_Scanned_Qty > Stk_Qty ? $"+{Stk_Scanned_Qty - Stk_Qty}" : $"{Stk_Scanned_Qty - Stk_Qty}";

        // INotifyPropertyChanged 實作
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // 更新 Stk_Scanned_Qty 時觸發計算屬性更新
        public void UpdateScannedQty(int newQty)
        {
            Stk_Scanned_Qty = newQty;
            OnPropertyChanged(nameof(Stk_Scanned_Qty));
            OnPropertyChanged(nameof(IsCompleted));
            OnPropertyChanged(nameof(HasScannedQty));
            OnPropertyChanged(nameof(IsProcessing));
            OnPropertyChanged(nameof(IsMinusEnabled));
            OnPropertyChanged(nameof(ShowDifference));
            OnPropertyChanged(nameof(DifferenceText));
        }

        // 設定處理狀態
        public void SetProcessingStatus(bool isProcessing)
        {
            IsProcessing = isProcessing;
            OnPropertyChanged(nameof(IsProcessing));
            OnPropertyChanged(nameof(IsMinusEnabled));
        }

        // 設定 minus.png 是否可用
        public void SetMinusEnabled(bool isEnabled)
        {
            IsMinusEnabled = isEnabled;
            OnPropertyChanged(nameof(IsMinusEnabled));
        }
    }
} 