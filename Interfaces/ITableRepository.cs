using RestaurantManagement.Models;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý danh sách bàn ăn và trạng thái bàn.
/// </summary>
public interface ITableRepository
{
    /// <summary>Lấy toàn bộ danh sách bàn ăn sắp xếp theo mã bàn.</summary>
    Task<List<DiningTable>> GetAllAsync();

    /// <summary>Tìm bàn ăn theo mã bàn.</summary>
    Task<DiningTable?> GetByIdAsync(int id);

    /// <summary>Thêm mới một bàn ăn.</summary>
    Task AddAsync(DiningTable table);

    /// <summary>Cập nhật tên và sức chứa của bàn ăn.</summary>
    Task<bool> UpdateAsync(int id, string name, int capacity);

    /// <summary>Xóa bàn ăn nếu chưa có lịch sử đơn hàng hoặc đặt bàn.</summary>
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);

    /// <summary>Cập nhật trạng thái bàn (Trống / Có khách).</summary>
    Task UpdateStatusAsync(int tableId, TableStatus status);
}
