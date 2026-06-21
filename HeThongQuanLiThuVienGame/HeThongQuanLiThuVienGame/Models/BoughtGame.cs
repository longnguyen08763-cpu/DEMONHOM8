using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HeThongQuanLiThuVienGame.Models
{
    public class BoughtGame
    {
        [Key]
        public int Id { get; set; }

        // Liên kết tới người dùng
        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public User User { get; set; }

        // Liên kết tới Game
        public int GameId { get; set; }
        [ForeignKey("GameId")]
        public Game Game { get; set; }

        // Ngày mua game
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
    }
}