using HeThongQuanLiThuVienGame.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HeThongQuanLiThuVienGame.Controllers
{
    public class GamesController : Controller
    {
        private readonly LibraryContext _context;

        public GamesController(LibraryContext context)
        {
            _context = context;
        }

        // ==========================================
        // KHU VỰC TRANG CHỦ & CHI TIẾT GAME (CÔNG KHAI)
        // ==========================================

        public async Task<IActionResult> Index(string genre, string searchString, List<string> advGenres)
        {
            // 1. Tạo một câu truy vấn chuẩn bị lấy danh sách game trong Database
            var gamesQuery = from g in _context.Games
                             select g;

            // Kiểm tra xem người dùng có đang thực hiện lọc hay không
            bool isFiltering = !string.IsNullOrEmpty(searchString)
                               || !string.IsNullOrEmpty(genre)
                               || (advGenres != null && advGenres.Count > 0);

            // 2. Nếu người dùng có gõ chữ vào ô tìm kiếm tên game
            if (!string.IsNullOrEmpty(searchString))
            {
                gamesQuery = gamesQuery.Where(s => s.Title.Contains(searchString));
            }

            // 3. Chức năng 1: Nếu người dùng chọn lọc lẻ theo 1 Danh mục từ Hover Menu
            if (!string.IsNullOrEmpty(genre))
            {
                gamesQuery = gamesQuery.Where(x => x.Genre.Contains(genre));
            }

            // 4. Chức năng 2: Nếu người dùng chọn lọc đồng thời NHIỀU Danh mục từ ô tìm kiếm nâng cao
            if (advGenres != null && advGenres.Count > 0)
            {
                foreach (var selected in advGenres)
                {
                    gamesQuery = gamesQuery.Where(g => g.Genre.Contains(selected));
                }
            }

            var allGames = await gamesQuery.ToListAsync();

            // CHỈ NẠP BANNER NẾU KHÔNG CÓ BỘ LỌC NÀO ĐƯỢC ÁP DỤNG
            if (!isFiltering)
            {
                ViewBag.FeaturedGames = await _context.Games.Where(g => g.IsFeatured == true).Take(5).ToListAsync();
            }
            else
            {
                ViewBag.FeaturedGames = null;
            }

            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentGenre"] = genre;

            return View(allGames);
        }

        [HttpGet]
        public async Task<JsonResult> GetSearchSuggestions(string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return Json(new List<object>());
            }

            var suggestions = await _context.Games
                .Where(g => g.Title.ToLower().Contains(term.ToLower()))
                .Select(g => new {
                    title = g.Title,
                    genre = g.Genre
                })
                .Take(5)
                .ToListAsync();

            return Json(suggestions);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var game = await _context.Games
                .FirstOrDefaultAsync(m => m.Id == id);

            if (game == null)
            {
                return NotFound();
            }

            return View(game);
        }

        // 🔥 BỔ SUNG CHỨC NĂNG: KHỞI ĐỘNG CHƠI WEB GAME CÔNG KHAI
        public async Task<IActionResult> Play(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var game = await _context.Games.FindAsync(id);
            if (game == null || string.IsNullOrEmpty(game.WebGamePath))
            {
                return NotFound(); // Trả về 404 nếu không tìm thấy game hoặc game không hỗ trợ chơi trên Web
            }

            return View(game);
        }


        // ==========================================
        // CHỨC NĂNG THÊM GAME MỚI
        // ==========================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.AllGenres = await _context.Genres.Select(g => g.Name).OrderBy(n => n).ToListAsync();
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Game game, string[] selectedGenres)
        {
            if (selectedGenres != null && selectedGenres.Length > 0)
            {
                game.Genre = string.Join(", ", selectedGenres);
            }
            else
            {
                game.Genre = "Chưa phân loại";
            }

            ModelState.Remove("Genre");
            ModelState.Remove("selectedGenres");
            ModelState.Remove("MinSystemRequirements");
            ModelState.Remove("RecSystemRequirements");
            ModelState.Remove("Description");
            ModelState.Remove("Publisher");
            ModelState.Remove("ImageUrl");
            ModelState.Remove("IsFeatured");
            ModelState.Remove("WebGamePath"); // 🔥 BỔ SUNG: Bỏ qua kiểm tra trống đường dẫn game Web

            if (ModelState.IsValid)
            {
                _context.Games.Add(game);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AllGenres = await _context.Genres.Select(g => g.Name).OrderBy(n => n).ToListAsync();
            return View(game);
        }

        // ==========================================
        // CHỨC NĂNG CẬP NHẬT / SỬA GAME
        // ==========================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var game = await _context.Games.FindAsync(id);
            if (game == null) return NotFound();

            ViewBag.AllGenres = await _context.Genres.Select(g => g.Name).OrderBy(n => n).ToListAsync();
            return View(game);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Game game, string[] selectedGenres)
        {
            if (id != game.Id) return NotFound();

            if (selectedGenres != null && selectedGenres.Length > 0)
            {
                game.Genre = string.Join(", ", selectedGenres);
            }
            else
            {
                game.Genre = "Chưa phân loại";
            }

            ModelState.Remove("Genre");
            ModelState.Remove("selectedGenres");
            ModelState.Remove("MinSystemRequirements");
            ModelState.Remove("RecSystemRequirements");
            ModelState.Remove("Description");
            ModelState.Remove("Publisher");
            ModelState.Remove("ImageUrl");
            ModelState.Remove("IsFeatured");
            ModelState.Remove("WebGamePath"); // 🔥 BỔ SUNG: Bỏ qua kiểm tra trống đường dẫn game Web

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(game);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Games.Any(e => e.Id == game.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Details), new { id = game.Id });
            }

            ViewBag.AllGenres = await _context.Genres.Select(g => g.Name).OrderBy(n => n).ToListAsync();
            return View(game);
        }

        // ==========================================
        // CHỨC NĂNG XÓA GAME
        // ==========================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var game = await _context.Games.FirstOrDefaultAsync(m => m.Id == id);
            if (game == null) return NotFound();
            return await DeleteConfirmed(game.Id);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var game = await _context.Games.FindAsync(id);
            if (game != null)
            {
                _context.Games.Remove(game);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // XỬ LÝ AJAX BẬT TẮT BANNER NHANH
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> ToggleFeatured(int id, bool isFeatured)
        {
            var game = await _context.Games.FindAsync(id);
            if (game == null) return Json(new { success = false, message = "Không tìm thấy game." });

            game.IsFeatured = isFeatured;
            ModelState.Remove("IsFeatured");

            try
            {
                _context.Update(game);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // CÁC API AJAX QUẢN LÝ DANH MỤC
        // ==========================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddGenre(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return Json(new { success = false, message = "Không được để trống!" });
            var cleanName = name.Trim();
            if (await _context.Genres.AnyAsync(g => g.Name.ToLower() == cleanName.ToLower()))
                return Json(new { success = false, message = "Danh mục đã tồn tại!" });

            _context.Genres.Add(new Genre { Name = cleanName });
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateGenre(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName)) return Json(new { success = false, message = "Tên mới không được để trống!" });
            var genre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == oldName);
            if (genre == null) return Json(new { success = false, message = "Không tìm thấy!" });

            genre.Name = newName.Trim();
            _context.Update(genre);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteGenre(string name)
        {
            var genre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == name);
            if (genre == null) return Json(new { success = false, message = "Không tìm thấy!" });

            _context.Genres.Remove(genre);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }
}