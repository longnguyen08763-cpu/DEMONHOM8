using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HeThongQuanLiThuVienGame.Models
{
    [Table("LichSuGiaoDich")] // Chỉ định chính xác tên bảng trong SQL Server
    public class LichSuGiaoDich
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public DateTime TransactionDate { get; set; }

        [Required]
        [StringLength(255)]
        public string ItemName { get; set; } = null!;

        [Required]
        [StringLength(50)]
        public string TransactionType { get; set; } = null!;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountChange { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceAfter { get; set; }

        // Khai báo mối quan hệ liên kết ngược về User nếu cần thiết
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }
}