using RestaurantManagement.Models;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý tài khoản nhân viên và khách hàng.
/// </summary>
public interface IUserRepository
{
    /// <summary>Tìm tài khoản theo tên đăng nhập (không phân biệt hoa thường).</summary>
    Task<AppUser?> GetByUsernameAsync(string username);

    /// <summary>Kiểm tra tên đăng nhập đã tồn tại trong hệ thống chưa.</summary>
    Task<bool> ExistsByUsernameAsync(string username);

    /// <summary>Tìm tài khoản theo mã người dùng.</summary>
    Task<AppUser?> GetByIdAsync(int id);

    /// <summary>Lấy danh sách toàn bộ tài khoản sắp xếp theo vai trò.</summary>
    Task<List<AppUser>> GetAllAsync();

    /// <summary>Thêm tài khoản mới vào cơ sở dữ liệu.</summary>
    Task AddAsync(AppUser user);

    /// <summary>Cập nhật thông tin tài khoản.</summary>
    Task UpdateAsync(AppUser user);

    /// <summary>Khóa hoặc mở khóa tài khoản (ngoại trừ tài khoản admin gốc).</summary>
    Task<bool> ToggleActiveAsync(int id);

    /// <summary>Đặt lại mật khẩu mới đã băm cho tài khoản.</summary>
    Task<bool> ResetPasswordAsync(int id, string passwordHash);

    /// <summary>Xóa tài khoản nếu chưa phát sinh đơn hàng, hóa đơn hoặc đặt bàn.</summary>
    Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id, string currentUsername);
}
