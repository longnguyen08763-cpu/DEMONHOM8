using HeThongQuanLiThuVienGame.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using System.Collections.Generic;

namespace HeThongQuanLiThuVienGame.Controllers
{
    [Authorize]
    public class LibraryController : Controller
    {
        private readonly LibraryContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LibraryController(LibraryContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // ==========================================
        // XỬ LÝ KHI USER BẤM NÚT MUA GAME (DẠNG AJAX)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BuyGame(int gameId)
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập để mua game!" });
            }

            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == gameId);

            if (game == null)
            {
                return Json(new { success = false, message = "Trò chơi không tồn tại!" });
            }

            // Kiểm tra sở hữu
            var isOwned = await _context.BoughtGames.AnyAsync(b => b.UserId == currentUser.Id && b.GameId == gameId);
            if (isOwned)
            {
                return Json(new { success = false, message = "Bạn đã sở hữu tựa game này rồi!" });
            }

            // 🔥 KIỂM TRA SỐ DƯ
            if (currentUser.WalletBalance < game.Price)
            {
                return Json(new { success = false, message = "Số dư không đủ!" });
            }

            // 🔥 TRỪ TIỀN & THÊM THƯ VIỆN
            currentUser.WalletBalance -= game.Price;

            var boughtGame = new BoughtGame
            {
                UserId = currentUser.Id,
                GameId = gameId,
                PurchaseDate = DateTime.Now
            };
            _context.BoughtGames.Add(boughtGame);

            // Ghi lịch sử
            var lichSuMuaGame = new LichSuGiaoDich
            {
                UserId = currentUser.Id,
                TransactionDate = DateTime.Now,
                ItemName = game.Title,
                TransactionType = "Mua",
                Amount = game.Price,
                AmountChange = -game.Price,
                BalanceAfter = currentUser.WalletBalance
            };
            _context.LichSuGiaoDich.Add(lichSuMuaGame);

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Chúc mừng bạn đã mua game thành công!" });
        }

        // ==========================================
        // CÁC HÀM KHÁC GIỮ NGUYÊN
        // ==========================================
        public async Task<IActionResult> MyLibrary()
        {
            var username = User.Identity?.Name;
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (currentUser == null) return RedirectToAction("Login", "Users");

            var myGames = await _context.BoughtGames
                .Where(b => b.UserId == currentUser.Id)
                .Include(b => b.Game)
                .Select(b => b.Game)
                .ToListAsync();

            var gameStates = new Dictionary<int, GameStateInfo>();
            foreach (var game in myGames)
            {
                var state = GetGameState(game);
                gameStates[game.Id] = new GameStateInfo
                {
                    IsZip = state.isZip,
                    Status = state.status,
                    InstallPath = state.installPath,
                    ExePath = state.exePath
                };
            }

            ViewBag.GameStates = gameStates;
            return View(myGames);
        }

        [HttpPost]
        public async Task<IActionResult> InstallGame(int gameId, string installPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(installPath))
                {
                    return Json(new { success = false, message = "Đường dẫn cài đặt không được để trống!" });
                }

                var game = await _context.Games.FindAsync(gameId);
                if (game == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy game!" });
                }

                if (string.IsNullOrEmpty(game.WebGamePath) || !game.WebGamePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = "Game này không có tệp nguồn ZIP để cài đặt!" });
                }

                // Resolve ZIP absolute path
                string zipPath = game.WebGamePath;
                if (!Path.IsPathFullyQualified(zipPath))
                {
                    zipPath = Path.Combine(_webHostEnvironment.WebRootPath, zipPath.Replace("~/", "").TrimStart('/'));
                }

                if (!System.IO.File.Exists(zipPath))
                {
                    return Json(new { success = false, message = $"Không tìm thấy file ZIP nguồn tại: {zipPath}" });
                }

                // Check if directory and executable already exist (User wants to link existing game)
                bool alreadyExisted = false;
                string exePath = "";
                if (Directory.Exists(installPath))
                {
                    exePath = FindExecutable(installPath, game.Title);
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        alreadyExisted = true;
                        // Update installPath to the folder containing the exe if it is a subfolder
                        var exeDir = Path.GetDirectoryName(exePath);
                        if (exeDir != null && exeDir != installPath)
                        {
                            installPath = exeDir;
                        }
                    }
                }

                if (!alreadyExisted)
                {
                    // Create destination directory if it doesn't exist
                    if (!Directory.Exists(installPath))
                    {
                        Directory.CreateDirectory(installPath);
                    }

                    // Extract Zip
                    ZipFile.ExtractToDirectory(zipPath, installPath, overwriteFiles: true);
                    exePath = FindExecutable(installPath, game.Title);

                    // If we found the exe inside a subfolder (e.g. zip had a root folder), update installPath
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        var exeDir = Path.GetDirectoryName(exePath);
                        if (exeDir != null && exeDir != installPath)
                        {
                            installPath = exeDir;
                        }
                    }
                }

                // Save installation path
                var installedGames = GetInstalledGames();
                installedGames[gameId.ToString()] = installPath;
                SaveInstalledGames(installedGames);

                if (string.IsNullOrEmpty(exePath))
                {
                    return Json(new { success = true, message = "Giải nén thành công, nhưng không tìm thấy file chạy (.exe) trong thư mục game." });
                }

                if (alreadyExisted)
                {
                    return Json(new { success = true, message = "Đã phát hiện game có sẵn! Liên kết thư mục thành công.", exePath = exePath, linked = true });
                }

                return Json(new { success = true, message = "Cài đặt game thành công!", exePath = exePath });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi trong quá trình cài đặt: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> LaunchGame(int gameId)
        {
            try
            {
                var game = await _context.Games.FindAsync(gameId);
                if (game == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy game!" });
                }

                var state = GetGameState(game);
                if (state.status != "Installed" || string.IsNullOrEmpty(state.exePath))
                {
                    return Json(new { success = false, message = "Game chưa được cài đặt hoặc thiếu file chạy (.exe)!" });
                }

                if (!System.IO.File.Exists(state.exePath))
                {
                    return Json(new { success = false, message = $"Không tìm thấy file chạy tại: {state.exePath}" });
                }

                // Launch process
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = state.exePath,
                    WorkingDirectory = Path.GetDirectoryName(state.exePath),
                    UseShellExecute = true
                };

                Process.Start(processStartInfo);

                return Json(new { success = true, message = "Đang khởi chạy game..." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi khi khởi chạy game: {ex.Message}" });
            }
        }

        public async Task<IActionResult> History()
        {
            var allBoughtGames = await _context.BoughtGames
                .Include(b => b.User)
                .Include(b => b.Game)
                .OrderByDescending(b => b.PurchaseDate)
                .ToListAsync();

            return View(allBoughtGames);
        }

        // ==========================================
        // CÁC HÀM TRỢ GIÚP CHO GAME ZIP
        // ==========================================
        private string GetInstalledGamesConfigPath()
        {
            var appDataPath = Path.Combine(_webHostEnvironment.ContentRootPath, "App_Data");
            if (!Directory.Exists(appDataPath))
            {
                Directory.CreateDirectory(appDataPath);
            }
            return Path.Combine(appDataPath, "installed_games.json");
        }

        private Dictionary<string, string> GetInstalledGames()
        {
            var path = GetInstalledGamesConfigPath();
            if (!System.IO.File.Exists(path))
            {
                return new Dictionary<string, string>();
            }
            try
            {
                var json = System.IO.File.ReadAllText(path);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        private void SaveInstalledGames(Dictionary<string, string> installedGames)
        {
            var path = GetInstalledGamesConfigPath();
            try
            {
                var json = JsonSerializer.Serialize(installedGames, new JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(path, json);
            }
            catch { }
        }

        private (bool isZip, string status, string installPath, string exePath) GetGameState(Game game)
        {
            if (string.IsNullOrEmpty(game.WebGamePath))
            {
                return (false, "NoSource", "", "");
            }

            bool isZip = game.WebGamePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            if (!isZip)
            {
                return (false, "WebGame", game.WebGamePath, "");
            }

            var installedGames = GetInstalledGames();
            string installPath = "";
            string gameKey = game.Id.ToString();

            if (installedGames.ContainsKey(gameKey))
            {
                installPath = installedGames[gameKey];
            }
            else
            {
                // Default install path
                string safeTitle = new string(game.Title.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
                if (string.IsNullOrEmpty(safeTitle))
                {
                    safeTitle = "Game_" + game.Id;
                }
                installPath = Path.Combine("C:\\Games", safeTitle);
                return (true, "NotInstalled", installPath, "");
            }

            if (!Directory.Exists(installPath))
            {
                return (true, "NotInstalled", installPath, "");
            }

            // Directory exists, check for exe
            string exePath = FindExecutable(installPath, game.Title);
            if (string.IsNullOrEmpty(exePath))
            {
                return (true, "MissingExecutable", installPath, "");
            }

            // If the exe is in a subfolder, update the registered path automatically!
            var exeDir = Path.GetDirectoryName(exePath);
            if (exeDir != null && exeDir != installPath)
            {
                installPath = exeDir;
                installedGames[gameKey] = installPath;
                SaveInstalledGames(installedGames);
            }

            return (true, "Installed", installPath, exePath);
        }

        private string FindExecutable(string directoryPath, string? gameTitle = null, int maxDepth = 3)
        {
            if (!Directory.Exists(directoryPath)) return "";

            // Prioritize: check specific exe matching folder name first (FolderName.exe)
            try
            {
                var folderName = Path.GetFileName(directoryPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (!string.IsNullOrEmpty(folderName))
                {
                    var specificExe = Path.Combine(directoryPath, folderName + ".exe");
                    if (System.IO.File.Exists(specificExe))
                    {
                        return specificExe;
                    }
                }

                // Next priority: check exe matching game title
                if (!string.IsNullOrEmpty(gameTitle))
                {
                    var cleanTitle = new string(gameTitle.Where(c => char.IsLetterOrDigit(c)).ToArray()).ToLower();
                    var rootExes = Directory.GetFiles(directoryPath, "*.exe");
                    foreach (var exe in rootExes)
                    {
                        var exeName = Path.GetFileNameWithoutExtension(exe).ToLower();
                        var cleanExeName = new string(exeName.Where(c => char.IsLetterOrDigit(c)).ToArray());
                        if (cleanExeName.Contains(cleanTitle) || cleanTitle.Contains(cleanExeName))
                        {
                            return exe;
                        }
                    }
                }

                // Fallback to any exe in the root
                var anyExes = Directory.GetFiles(directoryPath, "*.exe");
                if (anyExes.Length > 0)
                {
                    return anyExes[0];
                }
            }
            catch { }

            // If not found, search subdirectories recursively up to maxDepth
            if (maxDepth > 0)
            {
                try
                {
                    var subDirs = Directory.GetDirectories(directoryPath);
                    
                    // Sort subdirectories to prioritize checking the one that matches gameTitle
                    if (!string.IsNullOrEmpty(gameTitle))
                    {
                        var cleanTitle = new string(gameTitle.Where(c => char.IsLetterOrDigit(c)).ToArray()).ToLower();
                        subDirs = subDirs.OrderByDescending(d => {
                            var dName = Path.GetFileName(d).ToLower();
                            var cleanDName = new string(dName.Where(c => char.IsLetterOrDigit(c)).ToArray());
                            return cleanDName.Contains(cleanTitle) || cleanTitle.Contains(cleanDName);
                        }).ToArray();
                    }

                    foreach (var dir in subDirs)
                    {
                        var dirName = Path.GetFileName(dir);
                        // Skip system, hidden and Windows directories
                        if (dirName.StartsWith("$") || 
                            dirName.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) || 
                            dirName.Equals("RECYCLER", StringComparison.OrdinalIgnoreCase) ||
                            dirName.Equals("Windows", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var exe = FindExecutable(dir, gameTitle, maxDepth - 1);
                        if (!string.IsNullOrEmpty(exe))
                        {
                            return exe;
                        }
                    }
                }
                catch { }
            }

            return "";
        }
    }

    public class GameStateInfo
    {
        public bool IsZip { get; set; }
        public string Status { get; set; } // "NotInstalled", "Installed", "MissingExecutable", "WebGame", "NoSource"
        public string InstallPath { get; set; }
        public string ExePath { get; set; }
    }
}