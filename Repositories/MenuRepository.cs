using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt các thao tác truy vấn và quản lý danh mục, món ăn trong thực đơn.
/// </summary>
public class MenuRepository : IMenuRepository
{
    private readonly AppDbContext _db;

    public MenuRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lấy danh sách danh mục kèm các món đang mở bán cho trang thực đơn.</summary>
    public async Task<List<Category>> GetCategoriesWithAvailableItemsAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .Include(c => c.Items.Where(i => i.IsAvailable))
            .OrderBy(c => c.Id)
            .ToListAsync();
    }

    /// <summary>Lấy toàn bộ danh mục món ăn sắp xếp theo tên.</summary>
    public async Task<List<Category>> GetAllCategoriesAsync()
    {
        return await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }

    /// <summary>Thêm mới danh mục món ăn.</summary>
    public async Task<bool> AddCategoryAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        _db.Categories.Add(new Category { Name = name.Trim() });
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Lấy toàn bộ món ăn kèm danh mục cho trang quản trị.</summary>
    public async Task<List<MenuItem>> GetAllMenuItemsWithCategoryAsync()
    {
        return await _db.MenuItems
            .AsNoTracking()
            .Include(m => m.Category)
            .OrderBy(m => m.CategoryId)
            .ThenBy(m => m.Name)
            .ToListAsync();
    }

    /// <summary>Tìm món ăn theo mã định danh.</summary>
    public async Task<MenuItem?> GetMenuItemByIdAsync(int id)
    {
        return await _db.MenuItems.FindAsync(id);
    }

    /// <summary>Lưu món ăn (thêm mới nếu Id == 0, ngược lại cập nhật).</summary>
    public async Task SaveMenuItemAsync(MenuItem item)
    {
        if (item.Id == 0)
        {
            _db.MenuItems.Add(item);
        }
        else
        {
            _db.MenuItems.Update(item);
        }
        await _db.SaveChangesAsync();
    }

    /// <summary>Thêm nhanh món ăn mới từ modal quản trị.</summary>
    public async Task<bool> AddMenuItemAsync(string name, int categoryId, decimal price, string? description, bool isAvailable)
    {
        if (string.IsNullOrWhiteSpace(name) || price < 0) return false;
        var item = new MenuItem
        {
            Name = name.Trim(),
            CategoryId = categoryId,
            Price = price,
            Description = description?.Trim(),
            IsAvailable = isAvailable
        };
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Cập nhật thông tin món ăn từ modal quản trị.</summary>
    public async Task<bool> EditMenuItemAsync(int id, string name, int categoryId, decimal price, string? description, bool isAvailable)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item == null || string.IsNullOrWhiteSpace(name) || price < 0) return false;

        item.Name = name.Trim();
        item.CategoryId = categoryId;
        item.Price = price;
        item.Description = description?.Trim();
        item.IsAvailable = isAvailable;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Đảo trạng thái đang bán / ngừng bán của món ăn.</summary>
    public async Task<bool> ToggleAvailabilityAsync(int id)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item != null)
        {
            item.IsAvailable = !item.IsAvailable;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Xóa món ăn nếu chưa từng xuất hiện trong bất kỳ đơn hàng nào.</summary>
    public async Task<(bool Success, string? ErrorMessage)> DeleteMenuItemAsync(int id)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item == null) return (false, "Món ăn không tồn tại.");

        if (await _db.OrderItems.AnyAsync(oi => oi.MenuItemId == id))
            return (false, "Món ăn đã có trong lịch sử đơn hàng, không thể xóa hẳn. Vui lòng chọn 'Ngừng bán' để bảo toàn dữ liệu báo cáo.");

        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
