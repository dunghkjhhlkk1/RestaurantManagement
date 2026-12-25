using RestaurantManagement.Models;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý đặt bàn trước, check-in và tự động hủy quá hạn.
/// </summary>
public interface IReservationRepository
{
    /// <summary>Tự động chuyển các lịch đặt bàn quá 1 tiếng không check-in sang trạng thái hết hạn.</summary>
    Task AutoExpireReservationsAsync();

    /// <summary>Lấy danh sách đặt bàn của một khách hàng.</summary>
    Task<List<Reservation>> GetByCustomerIdAsync(int customerId);

    /// <summary>Lấy thông tin đặt bàn theo mã đặt và mã khách hàng.</summary>
    Task<Reservation?> GetByIdAndCustomerAsync(int id, int customerId);

    /// <summary>Tìm lịch đặt bàn theo mã định danh.</summary>
    Task<Reservation?> GetByIdAsync(int id);

    /// <summary>Tạo lịch đặt bàn mới (kiểm tra giờ hợp lệ và trùng lịch ±2 tiếng).</summary>
    Task<(bool Success, string Message)> CreateReservationAsync(int customerId, int tableId, DateTime reservedAt, int guestCount, string? note);

    /// <summary>Xác nhận khách đã đến bàn (Check-in) và chuyển trạng thái bàn thành Có khách.</summary>
    Task<(bool Success, string Message, int? TableId)> CheckInAsync(int id, int customerId);

    /// <summary>Khách hàng tự hủy lịch đặt bàn trước khi check-in.</summary>
    Task<(bool Success, string Message)> CancelByCustomerAsync(int id, int customerId);

    /// <summary>Lấy danh sách lịch đặt bàn theo ngày cho quản trị viên.</summary>
    Task<List<Reservation>> GetByDateAsync(DateTime date);

    /// <summary>Quản trị viên duyệt xác nhận lịch đặt bàn.</summary>
    Task<bool> ConfirmReservationAsync(int id);

    /// <summary>Quản trị viên hủy lịch đặt bàn.</summary>
    Task<bool> CancelReservationAsync(int id);

    /// <summary>Lấy danh sách mã bàn mà khách đã check-in trong ngày hôm nay.</summary>
    Task<List<int>> GetCheckedInTableIdsForCustomerTodayAsync(int customerId);

    /// <summary>Kiểm tra khách hàng đã check-in tại bàn trong ngày hôm nay chưa.</summary>
    Task<bool> HasCheckedInReservationAsync(int customerId, int tableId);
}
