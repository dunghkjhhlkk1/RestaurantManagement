using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Quản lý đặt bàn trước, check-in nhận bàn và hủy đặt bàn dành cho khách hàng.
/// </summary>
[Authorize(Roles = Roles.Customer)]
public class ReservationController : Controller
{
    private readonly IReservationRepository _reservationRepo;
    private readonly ITableRepository _tableRepo;

    public ReservationController(IReservationRepository reservationRepo, ITableRepository tableRepo)
    {
        _reservationRepo = reservationRepo;
        _tableRepo = tableRepo;
    }

    private int MyId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Hiển thị danh sách bàn đã đặt của khách hàng hiện tại.</summary>
    public async Task<IActionResult> Index()
    {
        await _reservationRepo.AutoExpireReservationsAsync();

        var myReservations = await _reservationRepo.GetByCustomerIdAsync(MyId());
        ViewBag.Tables = await _tableRepo.GetAllAsync();
        return View(myReservations);
    }

    /// <summary>Tạo lịch đặt bàn mới qua modal AJAX.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int tableId, DateTime reservedAt, int guestCount, string? note)
    {
        await _reservationRepo.AutoExpireReservationsAsync();

        var (success, message) = await _reservationRepo.CreateReservationAsync(
            MyId(), tableId, reservedAt, guestCount, note);

        return Json(new { success, message });
    }

    /// <summary>Khách hàng xác nhận đã đến bàn (Check-in) trước khi quá hạn 1 tiếng.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int id)
    {
        var (success, message, tableId) = await _reservationRepo.CheckInAsync(id, MyId());
        return Json(new { success, message, tableId });
    }

    /// <summary>Khách hàng hủy lịch đặt bàn khi chưa check-in.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (success, message) = await _reservationRepo.CancelByCustomerAsync(id, MyId());
        return Json(new { success, message });
    }
}
