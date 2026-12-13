using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;
using RestaurantManagement.ViewModels;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Phân hệ nhân viên phục vụ: xem sơ đồ bàn, ghi nhận món gửi bếp, xác nhận món khách gọi và bưng món.
/// </summary>
[Authorize(Roles = "Staff,Admin")]
public class WaiterController : Controller
{
    private readonly ITableRepository _tableRepo;
    private readonly IMenuRepository _menuRepo;
    private readonly IOrderRepository _orderRepo;

    public WaiterController(
        ITableRepository tableRepo,
        IMenuRepository menuRepo,
        IOrderRepository orderRepo)
    {
        _tableRepo = tableRepo;
        _menuRepo = menuRepo;
        _orderRepo = orderRepo;
    }

    private int? CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Trả về JSON nếu là AJAX request, ngược lại điều hướng về trang chi tiết bàn.</summary>
    private IActionResult ItemActionResult(int? tableId, int itemId, ItemStatus status, string statusText)
    {
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
            Request.Headers.Accept.ToString().Contains("application/json"))
        {
            return Json(new { success = true, itemId, tableId, status = (int)status, statusText });
        }
        return RedirectToAction(nameof(Table), new { id = tableId });
    }

    /// <summary>Hiển thị sơ đồ bàn đang phục vụ kèm số món chờ xác nhận / chờ bưng.</summary>
    public async Task<IActionResult> Index()
    {
        ViewBag.Open = await _orderRepo.GetOpenOrdersByTableAsync();
        return View(await _tableRepo.GetAllAsync());
    }

    /// <summary>Hiển thị chi tiết đơn gọi món và thực đơn gọi thêm của một bàn.</summary>
    public async Task<IActionResult> Table(int id)
    {
        var table = await _tableRepo.GetByIdAsync(id);
        if (table == null) return NotFound();

        ViewBag.Table = table;
        ViewBag.Categories = await _menuRepo.GetCategoriesWithAvailableItemsAsync();
        var order = await _orderRepo.GetOpenOrderByTableWithItemsAsync(id);
        return View(order);
    }

    /// <summary>Ghi nhận món khách gọi và gửi thẳng đến bếp.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendToKitchen([FromBody] CartRequest? req)
    {
        if (req?.Lines == null || req.Lines.Count == 0) return BadRequest(new { message = "Chưa chọn món." });
        if (await _tableRepo.GetByIdAsync(req.TableId) == null) return BadRequest(new { message = "Bàn không tồn tại." });

        var order = await _orderRepo.GetOrCreateOpenOrderAsync(req.TableId, CurrentUserId());
        var n = await _orderRepo.AddItemsToOrderAsync(order.Id, req.Lines, ItemStatus.Sent, byCustomer: false);
        return Json(new { message = $"Đã gửi {n} món đến bếp." });
    }

    /// <summary>Phục vụ xác nhận món khách yêu cầu và chuyển xuống bếp.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int itemId)
    {
        var tableId = await _orderRepo.ConfirmItemAsync(itemId);
        return ItemActionResult(tableId, itemId, ItemStatus.Sent, "Chờ chế biến");
    }

    /// <summary>Phục vụ xác nhận đã bưng món ra bàn cho khách.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Serve(int itemId)
    {
        var tableId = await _orderRepo.ServeItemAsync(itemId);
        return ItemActionResult(tableId, itemId, ItemStatus.Served, "Đã phục vụ");
    }

    /// <summary>Hủy món (chỉ khi bếp chưa nhận làm).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int itemId)
    {
        var tableId = await _orderRepo.CancelItemAsync(itemId);
        return ItemActionResult(tableId, itemId, ItemStatus.Cancelled, "Đã hủy");
    }
}
