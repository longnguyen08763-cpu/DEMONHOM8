using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; // Thêm namespace này để dùng thuộc tính Column

namespace HeThongQuanLiThuVienGame.Models
{
    public class Game
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        [Required]
        public string Genre { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")] // Fix lỗi cảnh báo truncation dữ liệu decimal
        public decimal Price { get; set; }

        public string? Publisher { get; set; }

        public string? ImageUrl { get; set; }

        public string? Description { get; set; }

        public bool IsFeatured { get; set; } = false;

        // ĐÃ BỔ SUNG: 2 trường lưu thông tin cấu hình máy máy
        public string? MinSystemRequirements { get; set; } // Cấu hình tối thiểu
        public string? RecSystemRequirements { get; set; } // Cấu hình khuyến nghị

        // 🔥 ĐÃ BỔ SUNG: Đường dẫn khởi động file index.html để chơi trực tiếp trên Web
        public string? WebGamePath { get; set; }
    }
}