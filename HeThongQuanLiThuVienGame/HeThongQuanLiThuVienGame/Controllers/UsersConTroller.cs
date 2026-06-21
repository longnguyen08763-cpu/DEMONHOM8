using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using HeThongQuanLiThuVienGame.Models;
using System.Text.Json;
using System.Diagnostics;

namespace HeThongQuanLiThuVienGame.Controllers
{
    public class UsersController : Controller
    {
        private readonly LibraryContext _context;

        public UsersController(LibraryContext context)
        {
            _context = context;
        }

        #region ================= HỒ SƠ & ĐĂNG NHẬP/ĐĂNG KÝ =================

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var currentUsername = User.Identity?.Name;

            if (string.IsNullOrWhiteSpace(currentUsername))
                return RedirectToAction("Index", "Games");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == currentUsername);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(string nickname, string password, System.DateTime dateOfBirth)
        {
            var currentUsername = User.Identity?.Name;

            if (string.IsNullOrWhiteSpace(currentUsername))
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn!" });

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == currentUsername);

            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy thông tin người dùng!" });

            // Cập nhật thông tin cơ bản
            user.Nickname = nickname;
            user.DateOfBirth = dateOfBirth;

            // Chỉ băm và cập nhật mật khẩu nếu người dùng có nhập mật khẩu mới
            if (!string.IsNullOrWhiteSpace(password))
            {
                user.Password = BCrypt.Net.BCrypt.HashPassword(password);
            }

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Cập nhật hồ sơ thành công!" });
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            // Tìm user theo Username trước (Không so sánh password trực tiếp trong query DB)
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            // Kiểm tra tồn tại và xác thực mật khẩu bằng BCrypt
            if (user != null && BCrypt.Net.BCrypt.Verify(password, user.Password))
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Role, user.Role)
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(new ClaimsPrincipal(claimsIdentity));

                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Sai tài khoản hoặc mật khẩu!" });
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Games");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string username, string nickname, System.DateTime dateOfBirth, string password, string confirmPassword)
        {
            if (password != confirmPassword)
                return Json(new { success = false, message = "Mật khẩu xác nhận không khớp!" });

            if (await _context.Users.AnyAsync(u => u.Username == username))
                return Json(new { success = false, message = "Tên tài khoản này đã tồn tại!" });

            // Băm mật khẩu trước khi lưu vào cơ sở dữ liệu
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);

            var newUser = new User
            {
                Username = username,
                Nickname = nickname,
                DateOfBirth = dateOfBirth,
                Password = hashedPassword,
                Role = "User",
                WalletBalance = 0
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        #endregion

        #region ================= 💰 VÍ TIỀN & NẠP TIỀN =================

        [HttpGet]
        public async Task<IActionResult> Wallet()
        {
            var currentUsername = User.Identity?.Name;

            if (string.IsNullOrWhiteSpace(currentUsername))
                return RedirectToAction("Index", "Games");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == currentUsername);

            if (user == null)
                return NotFound();

            // Lấy lịch sử giao dịch và truyền qua ViewBag
            ViewBag.LichSuGiaoDich = await _context.LichSuGiaoDich
                .Where(l => l.UserId == user.Id)
                .OrderByDescending(l => l.TransactionDate)
                .ToListAsync();

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> ProcessDirectTopUp(decimal amount, string paymentMethod, string visaCardNumber)
        {
            var currentUsername = User.Identity?.Name;

            if (string.IsNullOrWhiteSpace(currentUsername))
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn!" });

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == currentUsername);

            if (user == null || amount <= 0)
                return Json(new { success = false, message = "Dữ liệu giao dịch không hợp lệ!" });

            // Cộng tiền vào ví
            user.WalletBalance += amount;

            // Lưu lịch sử giao dịch
            var transactionLog = new LichSuGiaoDich
            {
                UserId = user.Id,
                TransactionDate = DateTime.Now,
                ItemName = "Nạp qua thẻ Visa", // Tên vật phẩm mô tả chính xác hơn
                Amount = amount,
                AmountChange = amount, // Số tiền thay đổi (Cộng vào)
                BalanceAfter = user.WalletBalance,
                TransactionType = "Nạp"
            };

            _context.LichSuGiaoDich.Add(transactionLog);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Nạp tiền thành công!" });
        }

        [HttpGet]
        public async Task<IActionResult> GetBalance()
        {
            var currentUsername = User.Identity?.Name;

            // Dùng AsNoTracking để tối ưu hiệu suất đọc
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == currentUsername);

            return Json(new { balance = user?.WalletBalance ?? 0 });
        }

        #endregion

        #region ================= 🚀 SEPAY WEBHOOK (ĐỊA CHỈ: /Users/SePayWebhook) =================

        [HttpPost]
        [IgnoreAntiforgeryToken] // Bỏ qua kiểm tra CSRF token cho Webhook
        public async Task<IActionResult> SePayWebhook([FromBody] JsonElement data)
        {
            try
            {
                // Ưu tiên đọc nội dung chuyển khoản từ transferContent, nếu null thì lấy từ description
                string content = data.TryGetProperty("transferContent", out var c) ? c.GetString() ?? "" :
                                 (data.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "");

                decimal amount = data.TryGetProperty("transferAmount", out var a) ? a.GetDecimal() : 0;

                // Tìm vị trí chữ "NAP" trong nội dung chuyển khoản
                int napIndex = content.IndexOf("NAP", StringComparison.OrdinalIgnoreCase);
                if (napIndex == -1)
                    return Ok(new { success = false, message = "Không tìm thấy cú pháp NAP hợp lệ" });

                // Cắt chuỗi để lấy phần Username phía sau chữ "NAP"
                string afterNap = content.Substring(napIndex + 3).Trim();
                string username = afterNap.Split(new char[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";

                // Tìm User trong DB (Không phân biệt hoa thường)
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());

                if (user == null || amount <= 0)
                    return Ok(new { success = false, message = "Dữ liệu webhook không hợp lệ hoặc user không tồn tại" });

                // Xử lý cộng tiền và lưu lịch sử
                user.WalletBalance += amount;

                var transactionLog = new LichSuGiaoDich
                {
                    UserId = user.Id,
                    TransactionDate = DateTime.Now,
                    ItemName = "Nạp tự động qua mã QR (SePay)",
                    Amount = amount,
                    AmountChange = amount,
                    BalanceAfter = user.WalletBalance,
                    TransactionType = "Nạp"
                };

                _context.LichSuGiaoDich.Add(transactionLog);
                await _context.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Webhook SePay] LỖI: {ex.Message}");
                return BadRequest(); // Trả về lỗi 400 nếu hệ thống phân tích JSON bị crash
            }
        }

        #endregion
    }
}