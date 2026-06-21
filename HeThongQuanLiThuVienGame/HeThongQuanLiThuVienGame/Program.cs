using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using HeThongQuanLiThuVienGame.Models;

var builder = WebApplication.CreateBuilder(args);

// =========================================================================
// 🛠️ 1. CẤU HÌNH CÁC DỊCH VỤ (SERVICES CONTAINER)
// =========================================================================

// [DATABASE] Đăng ký LibraryContext kết nối tới cơ sở dữ liệu SQL Server
builder.Services.AddDbContext<LibraryContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// [AUTHENTICATION] Cấu hình Cookie đăng nhập và phân quyền hệ thống
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Users/Login";             // Chưa đăng nhập sẽ bị đá về đây
        options.AccessDeniedPath = "/Users/AccessDenied"; // Sai quyền (User đòi vào Admin) sẽ bị đá về đây
    });

// [MVC] Đăng ký dịch vụ Controller và View cho giao diện Web
// [MVC] Đăng ký dịch vụ Controller và View 
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // Cho phép không phân biệt hoa thường trong JSON
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        // Cho phép nhận các trường dữ liệu mà Model không khai báo (tránh lỗi 400)
        options.JsonSerializerOptions.AllowTrailingCommas = true;
    });

var app = builder.Build();

// =========================================================================
// 🌐 2. CẤU HÌNH ĐƯỜNG ỐNG XỬ LÝ HTTP (MIDDLEWARE PIPELINE)
// =========================================================================

// Cấu hình môi trường chạy (Development vs Production)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Quản lý và nạp các file tĩnh (CSS, JS, Hình ảnh)
app.UseRouting();

// Bộ đôi bắt buộc phải nằm đúng thứ tự để kiểm tra đăng nhập & phân quyền
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// =========================================================================
// 🎯 3. CẤU HÌNH ĐIỀU HƯỚNG CHÍNH (ROUTES MAPPING)
// =========================================================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Games}/{action=Index}/{id?}") // 🔥 ĐÃ ĐỔI: Khởi động phát vào thẳng trang chủ Games luôn!
    .WithStaticAssets();

// =========================================================================
// ✅ 4. TỰ ĐỘNG TẠO TÀI KHOẢN MẪU NẾU DB TRỐNG
// =========================================================================
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<LibraryContext>();

    // ✅ Dùng EnsureCreated thay vì Migrate — không đụng DB cũ nếu đã có bảng
    context.Database.EnsureCreated();

    if (!context.Users.Any())
    {
        context.Users.AddRange(
            new User { Username = "admin", Password = BCrypt.Net.BCrypt.HashPassword("123"), Nickname = "Quản Trị Viên", Role = "Admin", WalletBalance = 0, DateOfBirth = new DateTime(2000, 1, 1) },
            new User { Username = "user1", Password = BCrypt.Net.BCrypt.HashPassword("123"), Nickname = "Tester", Role = "User", WalletBalance = 1000000, DateOfBirth = new DateTime(2005, 5, 15) }
        );
        context.SaveChanges();
    }
}

// Kích hoạt Server chạy Web
app.Run();