using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt nghiệp vụ đặt bàn trước, check-in nhận bàn và tự động hủy quá hạn 1 tiếng.
/// </summary>
public class ReservationRepository : IReservationRepository
{
    private readonly AppDbContext _db;

    public ReservationRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Quét và chuyển trạng thái Expired cho các đặt bàn quá 1 tiếng chưa check-in.</summary>
    public async Task AutoExpireReservationsAsync()
    {
        var cutoff = DateTime.Now.AddHours(-1);
        var expired = await _db.Reservations
            .Where(r => (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed) && r.ReservedAt <= cutoff)
            .ToListAsync();

        if (expired.Any())
        {
            foreach (var r in expired)
            {
                r.Status = ReservationStatus.Expired;
            }
            await _db.SaveChangesAsync();
        }
    }

    /// <summary>Lấy danh sách đặt bàn của khách hàng, sắp xếp mới nhất trước.</summary>
    public async Task<List<Reservation>> GetByCustomerIdAsync(int customerId)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Table)
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.ReservedAt)
            .ToListAsync();
    }

    /// <summary>Tìm đặt bàn theo mã và xác thực đúng chủ sở hữu.</summary>
    public async Task<Reservation?> GetByIdAndCustomerAsync(int id, int customerId)
    {
        return await _db.Reservations
            .Include(x => x.Table)
            .FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId);
    }

    /// <summary>Tìm đặt bàn theo mã định danh.</summary>
    public async Task<Reservation?> GetByIdAsync(int id)
    {
        return await _db.Reservations
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    /// <summary>Tạo lịch đặt bàn mới, kiểm tra sức chứa bàn và chặn trùng lịch trong ±2 tiếng.</summary>
    public async Task<(bool Success, string Message)> CreateReservationAsync(int customerId, int tableId, DateTime reservedAt, int guestCount, string? note)
    {
        if (reservedAt < DateTime.Now.AddMinutes(15))
            return (false, "Thời gian đặt bàn phải trước giờ ăn ít nhất 15 phút.");

        var table = await _db.Tables.FindAsync(tableId);
        if (table == null)
            return (false, "Bàn không tồn tại.");

        if (guestCount > table.Capacity + 2)
            return (false, $"{table.Name} chỉ có sức chứa tối đa {table.Capacity} người.");

        var minTime = reservedAt.AddHours(-2);
        var maxTime = reservedAt.AddHours(2);

        // Kiểm tra xung đột đặt bàn trong vòng 2 tiếng
        var conflict = await _db.Reservations.AnyAsync(r =>
            r.TableId == tableId &&
            r.Status != ReservationStatus.Cancelled &&
            r.Status != ReservationStatus.Expired &&
            r.ReservedAt > minTime && r.ReservedAt < maxTime);

        if (conflict)
            return (false, $"{table.Name} đã được khách khác đặt trong khung giờ này. Vui lòng chọn bàn hoặc giờ khác.");

        var reservation = new Reservation
        {
            CustomerId = customerId,
            TableId = tableId,
            ReservedAt = reservedAt,
            GuestCount = Math.Max(1, guestCount),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            Status = ReservationStatus.Pending
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        return (true, $"Đặt {table.Name} thành công lúc {reservedAt:HH:mm dd/MM/yyyy}! Quý khách vui lòng đến đúng giờ và xác nhận đã đến bàn.");
    }

    /// <summary>Xác nhận khách đã đến bàn (Check-in) trong vòng 1 tiếng kể từ giờ hẹn và khóa bàn.</summary>
    public async Task<(bool Success, string Message, int? TableId)> CheckInAsync(int id, int customerId)
    {
        await AutoExpireReservationsAsync();

        var r = await _db.Reservations.Include(x => x.Table).FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId);
        if (r == null)
            return (false, "Không tìm thấy thông tin đặt bàn.", null);

        if (r.Status == ReservationStatus.CheckedIn)
            return (false, "Bạn đã xác nhận đến bàn này rồi.", null);

        if (r.Status == ReservationStatus.Cancelled || r.Status == ReservationStatus.Expired)
            return (false, "Đặt bàn này đã bị hủy hoặc hết hạn.", null);

        if (r.ReservedAt.AddHours(1) < DateTime.Now)
        {
            r.Status = ReservationStatus.Expired;
            await _db.SaveChangesAsync();
            return (false, "Đặt bàn đã quá 1 tiếng so với giờ hẹn mà không xác nhận nên đã tự động bị hủy.", null);
        }

        r.Status = ReservationStatus.CheckedIn;
        r.CheckedInAt = DateTime.Now;
        if (r.Table != null)
        {
            r.Table.Status = TableStatus.Occupied;
        }

        await _db.SaveChangesAsync();
        return (true, $"Xác nhận đã đến bàn {r.Table?.Name} thành công! Chúc quý khách dùng bữa ngon miệng.", r.TableId);
    }

    /// <summary>Khách hàng tự hủy lịch đặt bàn trước khi check-in.</summary>
    public async Task<(bool Success, string Message)> CancelByCustomerAsync(int id, int customerId)
    {
        var r = await _db.Reservations.Include(x => x.Table).FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId);
        if (r == null)
            return (false, "Không tìm thấy đặt bàn.");

        if (r.Status == ReservationStatus.CheckedIn)
            return (false, "Không thể hủy khi bạn đã xác nhận đang ở bàn.");

        r.Status = ReservationStatus.Cancelled;
        await _db.SaveChangesAsync();
        return (true, "Đã hủy đặt bàn thành công.");
    }

    /// <summary>Lấy danh sách lịch đặt bàn trong một ngày cụ thể cho trang quản trị.</summary>
    public async Task<List<Reservation>> GetByDateAsync(DateTime date)
    {
        return await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Table)
            .Where(r => r.ReservedAt.Date == date.Date)
            .OrderBy(r => r.ReservedAt)
            .ToListAsync();
    }

    /// <summary>Quản trị viên duyệt xác nhận lịch đặt bàn (Pending -> Confirmed).</summary>
    public async Task<bool> ConfirmReservationAsync(int id)
    {
        var r = await _db.Reservations.FindAsync(id);
        if (r != null && r.Status == ReservationStatus.Pending)
        {
            r.Status = ReservationStatus.Confirmed;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Quản trị viên hủy lịch đặt bàn.</summary>
    public async Task<bool> CancelReservationAsync(int id)
    {
        var r = await _db.Reservations.FindAsync(id);
        if (r != null)
        {
            r.Status = ReservationStatus.Cancelled;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Lấy danh sách mã bàn khách đã check-in trong ngày hôm nay.</summary>
    public async Task<List<int>> GetCheckedInTableIdsForCustomerTodayAsync(int customerId)
    {
        return await _db.Reservations
            .Where(r => r.CustomerId == customerId && r.Status == ReservationStatus.CheckedIn && r.ReservedAt.Date == DateTime.Today)
            .Select(r => r.TableId)
            .ToListAsync();
    }

    /// <summary>Kiểm tra khách hàng có đang check-in tại bàn này trong ngày hôm nay không.</summary>
    public async Task<bool> HasCheckedInReservationAsync(int customerId, int tableId)
    {
        return await _db.Reservations.AnyAsync(r =>
            r.CustomerId == customerId &&
            r.TableId == tableId &&
            r.Status == ReservationStatus.CheckedIn &&
            r.ReservedAt.Date == DateTime.Today);
    }
}
