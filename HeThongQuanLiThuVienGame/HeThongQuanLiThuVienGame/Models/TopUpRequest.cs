using System.ComponentModel.DataAnnotations;

namespace HeThongQuanLiThuVienGame.Models
{
    public class TopUpRequest
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; } // Ai nạp?
        public User User { get; set; } // Liên kết với bảng User

        [Required]
        public decimal Amount { get; set; } // Số tiền muốn nạp

        public string Status { get; set; } = "Pending"; // "Pending" (Chờ), "Approved" (Đã duyệt), "Rejected" (Từ chối)

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}