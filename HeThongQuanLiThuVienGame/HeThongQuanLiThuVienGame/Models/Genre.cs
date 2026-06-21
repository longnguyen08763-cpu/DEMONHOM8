using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; // 👈 BẮT BUỘC PHẢI CÓ DÒNG NÀY ĐỂ DÙNG THUỘC TÍNH [Table]

namespace HeThongQuanLiThuVienGame.Models
{
    [Table("TheLoaiGame")] // 👈 Định danh chính xác cho EF biết bảng dưới DB tên là TheLoaiGame
    public class Genre
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = null!;
    }
}