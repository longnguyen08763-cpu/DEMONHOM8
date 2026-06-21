namespace HeThongQuanLiThuVienGame.Models
{
    public class Library
    {
        public int Id { get; set; }

        public string? UserId { get; set; } // Thêm ? để trị cảnh báo vàng CS8618

        public int GameId { get; set; }

        // Việc nằm trong cùng namespace Models giúp sửa triệt để lỗi đỏ CS0246 không tìm thấy Game
        public Game? Game { get; set; }
    }
}