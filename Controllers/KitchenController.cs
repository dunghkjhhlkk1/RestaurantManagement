using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Màn hình bếp (KDS): hiển thị món cần chế biến và cập nhật tiến độ nấu ăn.
/// </summary>
[Authorize(Roles = "Kitchen,Admin")]
public class KitchenController : Controller
{
    private readonly IOrderRepository _orderRepo;

    public KitchenController(IOrderRepository orderRepo)
    {
        _orderRepo = orderRepo;
    }

    /// <summary>Hiển thị 3 cột trạng thái món: Chờ làm, Đang làm, Đã xong.</summary>
    public async Task<IActionResult> Index()
    {
        var items = await _orderRepo.GetKitchenOrderItemsAsync();
        return View(items);
    }

    /// <summary>Cập nhật trạng thái món tại bếp (hỗ trợ cả AJAX JSON và form truyền thống).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int itemId, ItemStatus status)
    {
        await _orderRepo.UpdateKitchenItemStatusAsync(itemId, status);
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
            Request.Headers.Accept.ToString().Contains("application/json"))
        {
            return Json(new { success = true, itemId, status = (int)status, statusName = status.ToString() });
        }
        return RedirectToAction(nameof(Index));
    }
}
