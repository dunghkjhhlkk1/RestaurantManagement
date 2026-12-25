using RestaurantManagement.Models;
using RestaurantManagement.ViewModels;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý nghiệp vụ hóa đơn, thanh toán và thống kê doanh thu.
/// </summary>
public interface IInvoiceRepository
{
    /// <summary>Thực hiện thanh toán đơn hàng, tạo hóa đơn và giải phóng bàn.</summary>
    Task<(bool Success, string? ErrorMessage, int? InvoiceId)> PayOrderAsync(
        int orderId, int cashierId, int discountPercent, int vatPercent, PaymentMethod method, decimal amountReceived);

    /// <summary>Lấy thông tin chi tiết hóa đơn kèm danh sách món và thu ngân.</summary>
    Task<Invoice?> GetByIdWithDetailsAsync(int id);

    /// <summary>Lấy danh sách hóa đơn gần nhất (mặc định 100 hóa đơn).</summary>
    Task<List<Invoice>> GetRecentInvoicesAsync(int count = 100);

    /// <summary>Tổng hợp báo cáo doanh thu và top món bán chạy theo khoảng ngày.</summary>
    Task<DashboardVm> GetDashboardReportAsync(DateTime from, DateTime to);
}
