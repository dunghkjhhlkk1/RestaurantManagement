using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;
using RestaurantManagement.ViewModels;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt các nghiệp vụ hóa đơn, thanh toán và thống kê doanh thu qua Entity Framework Core.
/// </summary>
public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _db;

    public InvoiceRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Thanh toán đơn hàng đang mở: kiểm tra điều kiện, tính giảm giá/VAT, tạo hóa đơn và giải phóng bàn.
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage, int? InvoiceId)> PayOrderAsync(
        int orderId, int cashierId, int discountPercent, int vatPercent, PaymentMethod method, decimal amountReceived)
    {
        var order = await _db.Orders
            .Include(o => o.Table)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null || order.Status != OrderStatus.Open)
            return (false, "Không tìm thấy đơn hàng hoặc đơn đã thanh toán.", null);

        if (order.Items.Any(i => i.Status == ItemStatus.Requested))
            return (false, "Còn món khách yêu cầu chưa được phục vụ xác nhận. Hãy xác nhận hoặc hủy trước khi thanh toán.", null);

        discountPercent = Math.Clamp(discountPercent, 0, 100);
        vatPercent = Math.Clamp(vatPercent, 0, 20);

        var sub = order.Subtotal;
        if (sub <= 0)
            return (false, "Đơn không có món nào để thanh toán.", null);

        var discount = Math.Round(sub * discountPercent / 100);
        var vat = Math.Round((sub - discount) * vatPercent / 100);
        var total = sub - discount + vat;

        if (method == PaymentMethod.Cash && amountReceived < total)
            return (false, "Số tiền khách đưa chưa đủ.", null);

        if (method != PaymentMethod.Cash)
            amountReceived = total;

        var invoice = new Invoice
        {
            OrderId = order.Id,
            CashierId = cashierId,
            Subtotal = sub,
            DiscountPercent = discountPercent,
            DiscountAmount = discount,
            VatPercent = vatPercent,
            VatAmount = vat,
            Total = total,
            Method = method,
            AmountReceived = amountReceived,
            ChangeAmount = amountReceived - total,
            PaidAt = DateTime.Now
        };

        _db.Invoices.Add(invoice);
        order.Status = OrderStatus.Paid;

        if (order.Table != null)
        {
            order.Table.Status = TableStatus.Empty;
        }

        await _db.SaveChangesAsync();
        return (true, null, invoice.Id);
    }

    /// <summary>Lấy thông tin hóa đơn kèm thu ngân, bàn và chi tiết các món đã gọi.</summary>
    public async Task<Invoice?> GetByIdWithDetailsAsync(int id)
    {
        return await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Cashier)
            .Include(i => i.Order!.Table)
            .Include(i => i.Order!.Items)
            .ThenInclude(x => x.MenuItem)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    /// <summary>Lấy danh sách hóa đơn gần nhất phục vụ màn hình lịch sử thu ngân.</summary>
    public async Task<List<Invoice>> GetRecentInvoicesAsync(int count = 100)
    {
        return await _db.Invoices
            .AsNoTracking()
            .Include(i => i.Order!.Table)
            .Include(i => i.Cashier)
            .OrderByDescending(i => i.PaidAt)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>Thống kê tổng doanh thu, số hóa đơn, doanh thu theo ngày và top 10 món bán chạy ngay trên SQL Server.</summary>
    public async Task<DashboardVm> GetDashboardReportAsync(DateTime from, DateTime to)
    {
        var f = from.Date;
        var t = to.Date;
        var end = t.AddDays(1);

        var invQuery = _db.Invoices
            .AsNoTracking()
            .Where(i => i.PaidAt >= f && i.PaidAt < end);

        var byDayRaw = await invQuery
            .GroupBy(i => i.PaidAt.Date)
            .Select(g => new { Day = g.Key, Amount = g.Sum(x => x.Total), Count = g.Count() })
            .OrderBy(x => x.Day)
            .ToListAsync();

        var topItemsRaw = await _db.OrderItems
            .AsNoTracking()
            .Where(i => i.Order!.Invoice != null &&
                        i.Order.Invoice.PaidAt >= f &&
                        i.Order.Invoice.PaidAt < end &&
                        i.Status != ItemStatus.Cancelled)
            .GroupBy(l => l.MenuItem!.Name)
            .Select(g => new
            {
                Name = g.Key,
                Qty = g.Sum(x => x.Quantity),
                Amount = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(x => x.Qty)
            .Take(10)
            .ToListAsync();

        return new DashboardVm
        {
            From = f,
            To = t,
            Revenue = byDayRaw.Sum(x => x.Amount),
            InvoiceCount = byDayRaw.Sum(x => x.Count),
            TopItems = topItemsRaw.Select(x => (x.Name, x.Qty, x.Amount)).ToList(),
            ByDay = byDayRaw.Select(x => (x.Day, x.Amount)).ToList()
        };
    }
}
