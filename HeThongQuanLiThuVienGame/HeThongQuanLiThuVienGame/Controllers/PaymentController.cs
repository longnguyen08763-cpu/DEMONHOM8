using HeThongQuanLiThuVienGame.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore; // Cần thêm để dùng FirstOrDefaultAsync

[Route("api/[controller]")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly LibraryContext _context;

    public PaymentController(LibraryContext context)
    {
        _context = context;
    }

    [HttpPost("webhook")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook([FromBody] JsonElement data)
    {
        try
        {
            // 1. Lấy dữ liệu linh hoạt (hỗ trợ cả 2 bộ tên trường của SePay)
            decimal soTien = 0;
            if (data.TryGetProperty("amount", out var a1)) soTien = a1.GetDecimal();
            else if (data.TryGetProperty("transferAmount", out var a2)) soTien = a2.GetDecimal();

            string description = "";
            if (data.TryGetProperty("description", out var d1)) description = d1.GetString();
            else if (data.TryGetProperty("transferContent", out var d2)) description = d2.GetString();

            // 2. Logic cộng tiền
            string username = description.Replace("NAP", "", StringComparison.OrdinalIgnoreCase).Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            if (user != null && soTien > 0)
            {
                user.WalletBalance += soTien;

                // Thêm lịch sử để người dùng kiểm tra trong trang Wallet
                _context.LichSuGiaoDich.Add(new LichSuGiaoDich
                {
                    UserId = user.Id,
                    TransactionDate = DateTime.Now,
                    ItemName = "Nạp tự động SePay",
                    TransactionType = "Nạp",
                    Amount = soTien,
                    AmountChange = soTien,
                    BalanceAfter = user.WalletBalance
                });

                await _context.SaveChangesAsync();
                return Ok(new { status = "success" });
            }

            return Ok(new { status = "ignored", message = "User not found or invalid amount" });
        }
        catch (Exception ex)
        {
            // Trả về BadRequest để SePay biết có lỗi và có thể thử lại (Retry)
            return BadRequest(ex.Message);
        }
    }
}