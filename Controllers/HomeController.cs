using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Trang chủ hiển thị sơ đồ bàn ăn và trạng thái bàn cho khách hàng.
/// </summary>
public class HomeController : Controller
{
    private readonly IReservationRepository _reservationRepo;
    private readonly ITableRepository _tableRepo;
    private readonly IOrderRepository _orderRepo;

    public HomeController(
        IReservationRepository reservationRepo,
        ITableRepository tableRepo,
        IOrderRepository orderRepo)
    {
        _reservationRepo = reservationRepo;
        _tableRepo = tableRepo;
        _orderRepo = orderRepo;
    }

    /// <summary>Hiển thị sơ đồ bàn ăn, tự động quét hủy đặt bàn quá hạn và đánh dấu bàn của khách.</summary>
    public async Task<IActionResult> Index()
    {
        // Tự động hủy các đặt bàn quá 1 tiếng không check-in
        await _reservationRepo.AutoExpireReservationsAsync();

        // Bàn mà chính khách này đã gọi hoặc đã check-in
        var myTableIds = new HashSet<int>();
        if (int.TryParse(Request.Cookies["my_order"], out var oid))
        {
            var openOrder = await _orderRepo.GetOpenOrderByIdAsync(oid);
            if (openOrder != null)
            {
                myTableIds.Add(openOrder.TableId);
            }
        }

        if (User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            var checkedInTables = await _reservationRepo.GetCheckedInTableIdsForCustomerTodayAsync(uid);
            foreach (var tid in checkedInTables)
            {
                myTableIds.Add(tid);
            }
        }

        ViewBag.MyTables = myTableIds;
        return View(await _tableRepo.GetAllAsync());
    }

    /// <summary>Trang hiển thị thông báo lỗi chung.</summary>
    public IActionResult Error() => View();
}
