using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;
using RestaurantManagement.ViewModels;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Phân hệ quản trị viên: báo cáo doanh thu và quản lý thực đơn, bàn, nhân viên, lịch đặt bàn.
/// </summary>
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly IMenuRepository _menuRepo;
    private readonly ITableRepository _tableRepo;
    private readonly IUserRepository _userRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        IInvoiceRepository invoiceRepo,
        IMenuRepository menuRepo,
        ITableRepository tableRepo,
        IUserRepository userRepo,
        IReservationRepository reservationRepo,
        IPasswordHasher<AppUser> hasher,
        IWebHostEnvironment env)
    {
        _invoiceRepo = invoiceRepo;
        _menuRepo = menuRepo;
        _tableRepo = tableRepo;
        _userRepo = userRepo;
        _reservationRepo = reservationRepo;
        _hasher = hasher;
        _env = env;
    }

    // ---------- Báo cáo doanh thu ----------
    /// <summary>Hiển thị trang báo cáo doanh thu và top món bán chạy theo khoảng ngày.</summary>
    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var f = (from ?? DateTime.Today.AddDays(-6)).Date;
        var t = (to ?? DateTime.Today).Date;
        var vm = await _invoiceRepo.GetDashboardReportAsync(f, t);
        return View(vm);
    }

    // ---------- Thực đơn ----------
    /// <summary>Hiển thị trang quản lý danh sách món ăn và danh mục.</summary>
    public async Task<IActionResult> Menu()
    {
        ViewBag.Categories = await _menuRepo.GetAllCategoriesAsync();
        return View(await _menuRepo.GetAllMenuItemsWithCategoryAsync());
    }

    /// <summary>Hiển thị form thêm/sửa món ăn kèm upload ảnh.</summary>
    public async Task<IActionResult> MenuEdit(int? id)
    {
        ViewBag.Categories = await _menuRepo.GetAllCategoriesAsync();
        return View(id == null ? new MenuItem() : await _menuRepo.GetMenuItemByIdAsync(id.Value));
    }

    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    /// <summary>Kiểm tra định dạng/dung lượng (&lt; 5MB) và lưu ảnh món ăn vào wwwroot/images/menu.</summary>
    private async Task<(bool Success, string? Url, string? Error)> TrySaveMenuImageAsync(IFormFile? image)
    {
        if (image == null || image.Length == 0) return (true, null, null);
        var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext) || image.Length > 5_000_000)
            return (false, null, "Ảnh phải là định dạng jpg/png/webp/gif và nhỏ hơn 5MB.");

        var dir = Path.Combine(_env.WebRootPath, "images", "menu");
        Directory.CreateDirectory(dir);
        var fileName = Guid.NewGuid().ToString("N") + ext;
        using (var fs = System.IO.File.Create(Path.Combine(dir, fileName)))
            await image.CopyToAsync(fs);

        return (true, "/images/menu/" + fileName, null);
    }

    /// <summary>Đóng gói dữ liệu món ăn trả về JSON cho modal quản trị.</summary>
    private async Task<object> BuildMenuItemDtoAsync(MenuItem item)
    {
        var cats = await _menuRepo.GetAllCategoriesAsync();
        var catName = cats.FirstOrDefault(c => c.Id == item.CategoryId)?.Name ?? "";
        return new { id = item.Id, name = item.Name, categoryId = item.CategoryId, categoryName = catName, price = item.Price, description = item.Description, isAvailable = item.IsAvailable, imageUrl = item.ImageUrl };
    }

    /// <summary>Lưu thông tin món ăn và file ảnh tải lên.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MenuEdit(MenuItem m, IFormFile? image)
    {
        ModelState.Remove(nameof(MenuItem.Category));
        var (imgOk, imgUrl, imgError) = await TrySaveMenuImageAsync(image);
        if (!imgOk) ModelState.AddModelError("", imgError!);
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _menuRepo.GetAllCategoriesAsync();
            return View(m);
        }
        if (imgUrl != null) m.ImageUrl = imgUrl;

        await _menuRepo.SaveMenuItemAsync(m);
        return RedirectToAction(nameof(Menu));
    }

    /// <summary>Thêm nhanh món ăn mới qua modal AJAX (hỗ trợ đính kèm ảnh).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMenuItem(string name, int categoryId, decimal price, string? description, bool isAvailable, IFormFile? image)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, message = "Vui lòng nhập tên món." });
        if (price < 0)
            return Json(new { success = false, message = "Giá không hợp lệ." });

        var (imgOk, imgUrl, imgError) = await TrySaveMenuImageAsync(image);
        if (!imgOk) return Json(new { success = false, message = imgError });

        var item = new MenuItem
        {
            Name = name.Trim(),
            CategoryId = categoryId,
            Price = price,
            Description = description?.Trim(),
            IsAvailable = isAvailable,
            ImageUrl = imgUrl
        };
        await _menuRepo.SaveMenuItemAsync(item);
        return Json(new { success = true, item = await BuildMenuItemDtoAsync(item) });
    }

    /// <summary>Cập nhật thông tin món ăn qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMenuItem(int id, string name, int categoryId, decimal price, string? description, bool isAvailable, IFormFile? image)
    {
        var item = await _menuRepo.GetMenuItemByIdAsync(id);
        if (item == null)
            return Json(new { success = false, message = "Không tìm thấy món ăn." });
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, message = "Vui lòng nhập tên món." });
        if (price < 0)
            return Json(new { success = false, message = "Giá không hợp lệ." });

        var (imgOk, imgUrl, imgError) = await TrySaveMenuImageAsync(image);
        if (!imgOk) return Json(new { success = false, message = imgError });
        if (imgUrl != null) item.ImageUrl = imgUrl;

        item.Name = name.Trim();
        item.CategoryId = categoryId;
        item.Price = price;
        item.Description = description?.Trim();
        item.IsAvailable = isAvailable;
        await _menuRepo.SaveMenuItemAsync(item);

        return Json(new { success = true, item = await BuildMenuItemDtoAsync(item) });
    }

    /// <summary>Đảo trạng thái đang bán / ngừng bán của món ăn.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleMenu(int id)
    {
        var success = await _menuRepo.ToggleAvailabilityAsync(id);
        var item = await _menuRepo.GetMenuItemByIdAsync(id);
        return Json(new { success, isAvailable = item?.IsAvailable ?? false });
    }

    /// <summary>Xóa món ăn nếu chưa có lịch sử đơn hàng và dọn file ảnh liên quan.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMenuItem(int id)
    {
        var item = await _menuRepo.GetMenuItemByIdAsync(id);
        var imageUrl = item?.ImageUrl;

        var (success, error) = await _menuRepo.DeleteMenuItemAsync(id);
        if (!success)
            return Json(new { success = false, message = error });

        if (!string.IsNullOrEmpty(imageUrl) && imageUrl.StartsWith("/images/menu/"))
        {
            try
            {
                var fullPath = Path.Combine(_env.WebRootPath, imageUrl.TrimStart('/'));
                if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            }
            catch { }
        }

        return Json(new { success = true });
    }

    /// <summary>Thêm danh mục món ăn mới qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, message = "Tên nhóm không được để trống." });

        var trimmedName = name.Trim();
        var cats = await _menuRepo.GetAllCategoriesAsync();
        var existing = cats.FirstOrDefault(c => c.Name.Equals(trimmedName, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            return Json(new { success = false, message = "Nhóm món này đã tồn tại." });
        }

        await _menuRepo.AddCategoryAsync(trimmedName);
        cats = await _menuRepo.GetAllCategoriesAsync();
        var cat = cats.FirstOrDefault(c => c.Name.Equals(trimmedName, StringComparison.OrdinalIgnoreCase));
        return Json(new { success = true, category = new { id = cat?.Id ?? 0, name = trimmedName } });
    }

    // ---------- Bàn ----------
    /// <summary>Hiển thị trang quản lý danh sách bàn ăn.</summary>
    public async Task<IActionResult> Tables() => View(await _tableRepo.GetAllAsync());

    /// <summary>Thêm bàn ăn mới qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTable(string name, int capacity)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, message = "Vui lòng nhập tên bàn." });

        var table = new DiningTable { Name = name.Trim(), Capacity = Math.Max(1, capacity), Status = TableStatus.Empty };
        await _tableRepo.AddAsync(table);
        return Json(new { success = true, table = new { id = table.Id, name = table.Name, capacity = table.Capacity, status = (int)table.Status } });
    }

    /// <summary>Cập nhật tên và sức chứa bàn ăn qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTable(int id, string name, int capacity)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { success = false, message = "Vui lòng nhập tên bàn." });

        var success = await _tableRepo.UpdateAsync(id, name, capacity);
        if (!success)
            return Json(new { success = false, message = "Không tìm thấy bàn." });

        return Json(new { success = true, table = new { id, name = name.Trim(), capacity = Math.Max(1, capacity) } });
    }

    /// <summary>Xóa bàn ăn nếu chưa có lịch sử đơn hàng.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTable(int id)
    {
        var (success, error) = await _tableRepo.DeleteAsync(id);
        if (!success)
            return Json(new { success = false, message = error });

        return Json(new { success = true, id });
    }

    // ---------- Nhân viên ----------
    /// <summary>Hiển thị trang quản lý tài khoản nhân viên và khách hàng.</summary>
    public async Task<IActionResult> Users() => View(await _userRepo.GetAllAsync());

    /// <summary>Thêm mới tài khoản người dùng qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUser(string username, string fullName, string role, string password, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(fullName))
            return Json(new { success = false, message = "Vui lòng nhập đủ thông tin bắt buộc." });

        if (await _userRepo.ExistsByUsernameAsync(username))
            return Json(new { success = false, message = "Tên đăng nhập đã tồn tại." });

        var u = new AppUser
        {
            Username = username.Trim(),
            FullName = fullName.Trim(),
            Role = role,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            IsActive = true
        };
        u.PasswordHash = _hasher.HashPassword(u, password);
        await _userRepo.AddAsync(u);

        return Json(new { success = true, user = new { id = u.Id, username = u.Username, fullName = u.FullName, role = u.Role, email = u.Email, phone = u.Phone, isActive = u.IsActive } });
    }

    /// <summary>Cập nhật thông tin tài khoản người dùng qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, string fullName, string role, string? email, string? phone, bool isActive, string? password)
    {
        var u = await _userRepo.GetByIdAsync(id);
        if (u == null)
            return Json(new { success = false, message = "Không tìm thấy nhân viên." });
        if (string.IsNullOrWhiteSpace(fullName))
            return Json(new { success = false, message = "Họ tên không được để trống." });

        u.FullName = fullName.Trim();
        if (u.Username != "admin")
        {
            u.Role = role;
            u.IsActive = isActive;
        }
        u.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        u.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (!string.IsNullOrWhiteSpace(password))
        {
            u.PasswordHash = _hasher.HashPassword(u, password.Trim());
        }
        await _userRepo.UpdateAsync(u);

        return Json(new { success = true, user = new { id = u.Id, username = u.Username, fullName = u.FullName, role = u.Role, email = u.Email, phone = u.Phone, isActive = u.IsActive } });
    }

    /// <summary>Đặt lại mật khẩu mới cho tài khoản.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string password)
    {
        var u = await _userRepo.GetByIdAsync(id);
        if (u == null)
            return Json(new { success = false, message = "Không tìm thấy người dùng." });
        if (string.IsNullOrWhiteSpace(password))
            return Json(new { success = false, message = "Mật khẩu không được để trống." });

        var hash = _hasher.HashPassword(u, password.Trim());
        await _userRepo.ResetPasswordAsync(id, hash);

        return Json(new { success = true });
    }

    /// <summary>Khóa hoặc mở khóa tài khoản.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(int id)
    {
        var success = await _userRepo.ToggleActiveAsync(id);
        return Json(new { success });
    }

    /// <summary>Xóa tài khoản nếu chưa phát sinh dữ liệu giao dịch.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var currentUsername = User.Identity?.Name ?? "";
        var (success, error) = await _userRepo.DeleteUserAsync(id, currentUsername);
        if (!success)
            return Json(new { success = false, message = error });

        return Json(new { success = true });
    }

    // ---------- Đặt bàn ----------
    /// <summary>Hiển thị danh sách lịch đặt bàn theo ngày được chọn.</summary>
    public async Task<IActionResult> Reservations(DateTime? date)
    {
        var d = (date ?? DateTime.Today).Date;
        ViewBag.Date = d;
        var list = await _reservationRepo.GetByDateAsync(d);
        return View(list);
    }

    /// <summary>Duyệt xác nhận lịch đặt bàn (Pending -> Confirmed).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmReservation(int id)
    {
        var success = await _reservationRepo.ConfirmReservationAsync(id);
        return Json(new { success });
    }

    /// <summary>Hủy lịch đặt bàn từ trang quản trị.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var success = await _reservationRepo.CancelReservationAsync(id);
        return Json(new { success });
    }
}
