using RestaurantManagement.Models;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý danh mục và món ăn trong thực đơn.
/// </summary>
public interface IMenuRepository
{
    /// <summary>Lấy danh sách danh mục kèm các món đang mở bán.</summary>
    Task<List<Category>> GetCategoriesWithAvailableItemsAsync();

    /// <summary>Lấy toàn bộ danh mục món ăn.</summary>
    Task<List<Category>> GetAllCategoriesAsync();

    /// <summary>Thêm mới một danh mục món ăn.</summary>
    Task<bool> AddCategoryAsync(string name);

    /// <summary>Lấy toàn bộ món ăn kèm thông tin danh mục.</summary>
    Task<List<MenuItem>> GetAllMenuItemsWithCategoryAsync();

    /// <summary>Tìm món ăn theo mã định danh.</summary>
    Task<MenuItem?> GetMenuItemByIdAsync(int id);

    /// <summary>Thêm mới hoặc cập nhật món ăn (bao gồm đường dẫn ảnh).</summary>
    Task SaveMenuItemAsync(MenuItem item);

    /// <summary>Thêm nhanh món ăn mới qua modal AJAX.</summary>
    Task<bool> AddMenuItemAsync(string name, int categoryId, decimal price, string? description, bool isAvailable);

    /// <summary>Cập nhật thông tin món ăn qua modal AJAX.</summary>
    Task<bool> EditMenuItemAsync(int id, string name, int categoryId, decimal price, string? description, bool isAvailable);

    /// <summary>Đảo trạng thái đang bán / ngừng bán của món ăn.</summary>
    Task<bool> ToggleAvailabilityAsync(int id);

    /// <summary>Xóa vĩnh viễn món ăn nếu chưa từng phát sinh đơn hàng.</summary>
    Task<(bool Success, string? ErrorMessage)> DeleteMenuItemAsync(int id);
}
