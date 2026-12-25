using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;
using RestaurantManagement.ViewModels;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Controller thực đơn và gọi món dành cho khách hàng tại bàn.
/// </summary>
public class MenuController : Controller
{
    private readonly ITableRepository _tableRepo;
    private readonly IMenuRepository _menuRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly IReservationRepository _reservationRepo;

    public MenuController(
        ITableRepository tableRepo,
        IMenuRepository menuRepo,
        IOrderRepository orderRepo,
        IReservationRepository reservationRepo)
    {
        _tableRepo = tableRepo;
        _menuRepo = menuRepo;
        _orderRepo = orderRepo;
        _reservationRepo = reservationRepo;
    }

    /// <summary>Kiểm tra bàn có thuộc quyền gọi món của khách hiện tại (qua cookie đơn mở hoặc lịch check-in) không.</summary>
    private async Task<bool> IsMyTableOrOrder(int tableId)
    {
        if (User.IsInRole(Roles.Staff) || User.IsInRole(Roles.Admin)) return true;

        if (int.TryParse(Request.Cookies["my_order"], out var oid))
        {
            if (await _orderRepo.IsOpenOrderForTableAsync(oid, tableId))
                return true;
        }

        if (User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            var hasCheckedIn = await _reservationRepo.HasCheckedInReservationAsync(uid, tableId);
            if (hasCheckedIn) return true;
        }

        return false;
    }

    /// <summary>Hiển thị thực đơn món ăn; chặn truy cập nếu bàn đã có khách khác ngồi.</summary>
    public async Task<IActionResult> Index(int? tableId)
    {
        if (tableId.HasValue && User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = $"/Menu?tableId={tableId.Value}" });
        }

        var tbl = tableId == null ? null : await _tableRepo.GetByIdAsync(tableId.Value);
        if (tbl != null && tbl.Status == TableStatus.Occupied && !await IsMyTableOrOrder(tbl.Id))
        {
            TempData["Error"] = $"{tbl.Name} đã được đặt. Vui lòng chọn bàn khác.";
            return RedirectToAction("Index", "Home");
        }
        ViewBag.Table = tbl;
        var cats = await _menuRepo.GetCategoriesWithAvailableItemsAsync();
        return View(cats);
    }

    /// <summary>Tiếp nhận yêu cầu gọi món từ giỏ hàng khách hàng (AJAX JSON).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestItems([FromBody] CartRequest? req)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new { message = "Vui lòng đăng nhập tài khoản khách hàng để gọi món." });
        }

        if (req?.Lines == null || req.Lines.Count == 0) return BadRequest(new { message = "Giỏ hàng trống." });
        var tb = await _tableRepo.GetByIdAsync(req.TableId);
        if (tb == null) return BadRequest(new { message = "Bàn không tồn tại." });
        if (tb.Status == TableStatus.Occupied && !await IsMyTableOrOrder(tb.Id)) return BadRequest(new { message = "Bàn đã được đặt." });

        var order = await _orderRepo.GetOrCreateOpenOrderAsync(req.TableId, null);
        var n = await _orderRepo.AddItemsToOrderAsync(order.Id, req.Lines, ItemStatus.Requested, byCustomer: true);

        Response.Cookies.Append("my_order", order.Id.ToString(), new CookieOptions { HttpOnly = true, Expires = DateTimeOffset.Now.AddHours(6) });
        return Json(new { message = $"Đã gửi yêu cầu {n} món. Nhân viên sẽ xác nhận ngay!" });
    }

    /// <summary>Hiển thị tiến độ chế biến các món đã gọi tại bàn.</summary>
    public async Task<IActionResult> Status(int tableId)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = $"/Menu/Status?tableId={tableId}" });
        }

        ViewBag.Table = await _tableRepo.GetByIdAsync(tableId);
        var order = await _orderRepo.GetOpenOrderByTableWithItemsAsync(tableId);
        return View(order);
    }
}
