using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt các thao tác quản lý bàn ăn trong nhà hàng.
/// </summary>
public class TableRepository : ITableRepository
{
    private readonly AppDbContext _db;

    public TableRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lấy toàn bộ bàn ăn theo thứ tự tăng dần mã bàn.</summary>
    public async Task<List<DiningTable>> GetAllAsync()
    {
        return await _db.Tables.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
    }

    /// <summary>Tìm bàn ăn theo mã định danh.</summary>
    public async Task<DiningTable?> GetByIdAsync(int id)
    {
        return await _db.Tables.FindAsync(id);
    }

    /// <summary>Thêm mới một bàn ăn.</summary>
    public async Task AddAsync(DiningTable table)
    {
        _db.Tables.Add(table);
        await _db.SaveChangesAsync();
    }

    /// <summary>Cập nhật tên bàn và số chỗ ngồi tối đa.</summary>
    public async Task<bool> UpdateAsync(int id, string name, int capacity)
    {
        var table = await _db.Tables.FindAsync(id);
        if (table == null) return false;

        table.Name = name.Trim();
        table.Capacity = Math.Max(1, capacity);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Xóa bàn ăn nếu chưa từng phát sinh đơn hàng.</summary>
    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var table = await _db.Tables.FindAsync(id);
        if (table == null) return (false, "Bàn không tồn tại.");

        if (await _db.Orders.AnyAsync(o => o.TableId == id))
            return (false, "Bàn đã có lịch sử đơn hàng, không thể xóa.");

        _db.Tables.Remove(table);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>Cập nhật trạng thái bàn (Trống / Có khách).</summary>
    public async Task UpdateStatusAsync(int tableId, TableStatus status)
    {
        var table = await _db.Tables.FindAsync(tableId);
        if (table != null)
        {
            table.Status = status;
            await _db.SaveChangesAsync();
        }
    }
}
