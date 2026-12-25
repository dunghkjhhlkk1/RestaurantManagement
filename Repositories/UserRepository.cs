using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt các thao tác quản lý tài khoản nhân viên và khách hàng.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Tìm tài khoản đang hoạt động theo tên đăng nhập (không phân biệt hoa thường).</summary>
    public async Task<AppUser?> GetByUsernameAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;
        var uname = username.Trim().ToLower();
        return await _db.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == uname && u.IsActive);
    }

    /// <summary>Kiểm tra tên đăng nhập đã tồn tại hay chưa.</summary>
    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return false;
        var uname = username.Trim().ToLower();
        return await _db.Users.AnyAsync(u => u.Username.ToLower() == uname);
    }

    /// <summary>Tìm tài khoản theo mã người dùng.</summary>
    public async Task<AppUser?> GetByIdAsync(int id)
    {
        return await _db.Users.FindAsync(id);
    }

    /// <summary>Lấy danh sách tất cả tài khoản sắp xếp theo vai trò.</summary>
    public async Task<List<AppUser>> GetAllAsync()
    {
        return await _db.Users.AsNoTracking().OrderBy(u => u.Role).ToListAsync();
    }

    /// <summary>Thêm tài khoản mới vào cơ sở dữ liệu.</summary>
    public async Task AddAsync(AppUser user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }

    /// <summary>Cập nhật thông tin tài khoản.</summary>
    public async Task UpdateAsync(AppUser user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }

    /// <summary>Khóa hoặc mở khóa tài khoản (bảo vệ tài khoản admin gốc).</summary>
    public async Task<bool> ToggleActiveAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user != null && user.Username != "admin")
        {
            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Cập nhật mật khẩu mới đã băm cho tài khoản.</summary>
    public async Task<bool> ResetPasswordAsync(int id, string passwordHash)
    {
        var user = await _db.Users.FindAsync(id);
        if (user != null)
        {
            user.PasswordHash = passwordHash;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Xóa tài khoản nếu không phải admin/tài khoản hiện tại và chưa có lịch sử giao dịch.</summary>
    public async Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id, string currentUsername)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return (false, "Tài khoản không tồn tại.");

        if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.Username, currentUsername, StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Không thể xóa tài khoản Quản trị viên chính hoặc tài khoản đang đăng nhập.");
        }

        if (await _db.Orders.AnyAsync(o => o.WaiterId == id))
            return (false, "Nhân viên đã có lịch sử phục vụ đơn hàng, không thể xóa hẳn. Vui lòng chọn 'Khóa tài khoản' để bảo toàn dữ liệu báo cáo.");

        if (await _db.Invoices.AnyAsync(i => i.CashierId == id))
            return (false, "Nhân viên đã có lịch sử thu ngân/hóa đơn, không thể xóa hẳn. Vui lòng chọn 'Khóa tài khoản' để bảo toàn dữ liệu báo cáo.");

        if (await _db.Reservations.AnyAsync(r => r.CustomerId == id))
            return (false, "Tài khoản đã có lịch sử đặt bàn, không thể xóa hẳn. Vui lòng chọn 'Khóa tài khoản' để bảo toàn dữ liệu báo cáo.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
