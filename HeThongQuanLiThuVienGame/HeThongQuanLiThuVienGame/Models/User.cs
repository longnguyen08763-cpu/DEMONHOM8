using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HeThongQuanLiThuVienGame.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Username { get; set; }

        [Required]
        public string Password { get; set; }

        [Required]
        public string Nickname { get; set; } // THÊM NICKNAME (TÊN HIỂN THỊ)

        [Required]
        public string Role { get; set; } // "Admin" hoặc "User"

        public decimal WalletBalance { get; set; } = 0; // Ví tiền

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        // Danh sách các game mà người dùng này đã mua
        public ICollection<BoughtGame> BoughtGames { get; set; } = new List<BoughtGame>();
    }
}