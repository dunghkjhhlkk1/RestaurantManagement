using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Quản lý quầy thu ngân: xem bàn chờ thanh toán, lập hóa đơn, thu tiền và xem lịch sử hóa đơn.
/// </summary>
[Authorize(Roles = "Staff,Admin")]
public class CashierController : Controller
{
    private readonly IOrderRepository _orderRepo;
    private readonly IInvoiceRepository _invoiceRepo;

    public CashierController(IOrderRepository orderRepo, IInvoiceRepository invoiceRepo)
    {
        _orderRepo = orderRepo;
        _invoiceRepo = invoiceRepo;
    }

    private int CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    /// <summary>Hiển thị danh sách các bàn đang mở đơn chờ thanh toán.</summary>
    public async Task<IActionResult> Index() =>
        View(await _orderRepo.GetOpenOrdersWithDetailsAsync());

    /// <summary>Hiển thị chi tiết hóa đơn tạm tính để thu ngân nhập giảm giá, VAT và thu tiền.</summary>
    public async Task<IActionResult> Bill(int id)
    {
        var order = await _orderRepo.GetOrderWithDetailsAsync(id);
        return order == null ? NotFound() : View(order);
    }

    /// <summary>Xác nhận thanh toán đơn hàng, tạo hóa đơn chính thức và giải phóng bàn.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id, int discountPercent, int vatPercent, PaymentMethod method, decimal amountReceived)
    {
        var (success, error, invoiceId) = await _invoiceRepo.PayOrderAsync(
            id, CurrentUserId(), discountPercent, vatPercent, method, amountReceived);

        if (!success)
        {
            TempData["Error"] = error ?? "Lỗi xử lý thanh toán.";
            return RedirectToAction(nameof(Bill), new { id });
        }

        return RedirectToAction(nameof(Receipt), new { id = invoiceId!.Value });
    }

    /// <summary>Hiển thị phiếu hóa đơn đã thanh toán để in cho khách.</summary>
    public async Task<IActionResult> Receipt(int id)
    {
        var inv = await _invoiceRepo.GetByIdWithDetailsAsync(id);
        return inv == null ? NotFound() : View(inv);
    }

    /// <summary>Hiển thị lịch sử các hóa đơn đã thanh toán gần nhất.</summary>
    public async Task<IActionResult> History() =>
        View(await _invoiceRepo.GetRecentInvoicesAsync(100));
}
