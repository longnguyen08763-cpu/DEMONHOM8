using Microsoft.EntityFrameworkCore;

namespace HeThongQuanLiThuVienGame.Models
{
    public class LibraryContext : DbContext
    {
        public LibraryContext(DbContextOptions<LibraryContext> options) : base(options) { }

        public DbSet<Game> Games { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<TopUpRequest> TopUpRequests { get; set; }
        public DbSet<BoughtGame> BoughtGames { get; set; } // Dùng chính bảng này làm Thư viện Game!
        public DbSet<LichSuGiaoDich> LichSuGiaoDich { get; set; }

        // 🔥 THÊM DÒNG NÀY: Để Controller có thể gọi _context.Genres truy vấn bảng TheLoaiGame
        public DbSet<Genre> Genres { get; set; }

        
    }
}