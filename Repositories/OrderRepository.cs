using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;
using RestaurantManagement.ViewModels;

using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Repositories;

/// <summary>
/// Cài đặt nghiệp vụ quản lý đơn gọi món theo bàn và cập nhật trạng thái chế biến tại bếp.
/// </summary>
public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public OrderRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lấy đơn đang mở của bàn; nếu chưa có thì tạo đơn mới và đánh dấu bàn có khách.</summary>
    public async Task<Order> GetOrCreateOpenOrderAsync(int tableId, int? waiterId)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.TableId == tableId && o.Status == OrderStatus.Open);

        if (order != null)
        {
            if (order.WaiterId == null && waiterId != null)
            {
                order.WaiterId = waiterId;
                await _db.SaveChangesAsync();
            }
            return order;
        }

        order = new Order { TableId = tableId, WaiterId = waiterId };
        _db.Orders.Add(order);

        var table = await _db.Tables.FindAsync(tableId);
        if (table != null)
        {
            table.Status = TableStatus.Occupied;
        }

        await _db.SaveChangesAsync();
        return order;
    }

    /// <summary>Thêm các món hợp lệ (còn bán, số lượng 1-99) vào đơn và lưu đơn giá tại thời điểm gọi.</summary>
    public async Task<int> AddItemsToOrderAsync(int orderId, IEnumerable<CartLine> lines, ItemStatus status, bool byCustomer)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return 0;

        var validLines = lines.Where(l => l.Quantity > 0 && l.Quantity <= 99).ToList();
        if (validLines.Count == 0) return 0;

        // Nạp một lần các món hợp lệ để tránh N+1 query xuống SQL Server
        var itemIds = validLines.Select(l => l.MenuItemId).Distinct().ToList();
        var menuItems = await _db.MenuItems
            .AsNoTracking()
            .Where(m => itemIds.Contains(m.Id) && m.IsAvailable)
            .ToDictionaryAsync(m => m.Id);

        int count = 0;
        foreach (var l in validLines)
        {
            if (!menuItems.TryGetValue(l.MenuItemId, out var mi)) continue;

            order.Items.Add(new OrderItem
            {
                MenuItemId = mi.Id,
                Quantity = l.Quantity,
                UnitPrice = mi.Price,
                Note = string.IsNullOrWhiteSpace(l.Note) ? null : l.Note.Trim(),
                Status = status,
                RequestedByCustomer = byCustomer
            });
            count++;
        }

        await _db.SaveChangesAsync();
        return count;
    }

    /// <summary>Lấy từ điển ánh xạ TableId -> Order đang mở phục vụ sơ đồ bàn nhân viên.</summary>
    public async Task<Dictionary<int, Order>> GetOpenOrdersByTableAsync()
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.Open)
            .ToDictionaryAsync(o => o.TableId);
    }

    /// <summary>Lấy danh sách các đơn đang mở kèm bàn và món cho quầy thu ngân.</summary>
    public async Task<List<Order>> GetOpenOrdersWithDetailsAsync()
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.Open)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync();
    }

    /// <summary>Lấy chi tiết đơn hàng kèm bàn, phục vụ và danh sách món.</summary>
    public async Task<Order?> GetOrderWithDetailsAsync(int id)
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.Waiter)
            .Include(o => o.Items)
            .ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    /// <summary>Lấy đơn đang mở của một bàn kèm thông tin món ăn.</summary>
    public async Task<Order?> GetOpenOrderByTableWithItemsAsync(int tableId)
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(o => o.TableId == tableId && o.Status == OrderStatus.Open);
    }

    /// <summary>Tìm đơn đang mở theo mã đơn.</summary>
    public async Task<Order?> GetOpenOrderByIdAsync(int orderId)
    {
        return await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.Status == OrderStatus.Open);
    }

    /// <summary>Kiểm tra mã đơn có đang mở tại bàn chỉ định hay không.</summary>
    public async Task<bool> IsOpenOrderForTableAsync(int orderId, int tableId)
    {
        return await _db.Orders.AnyAsync(o => o.Id == orderId && o.TableId == tableId && o.Status == OrderStatus.Open);
    }

    /// <summary>Lấy các món cần chế biến hoặc chờ bưng hiển thị trên màn hình bếp (KDS).</summary>
    public async Task<List<OrderItem>> GetKitchenOrderItemsAsync()
    {
        return await _db.OrderItems
            .AsNoTracking()
            .Include(i => i.MenuItem)
            .Include(i => i.Order!.Table)
            .Where(i => i.Order!.Status == OrderStatus.Open &&
                        (i.Status == ItemStatus.Sent || i.Status == ItemStatus.Preparing || i.Status == ItemStatus.Ready))
            .OrderBy(i => i.CreatedAt)
            .ToListAsync();
    }

    /// <summary>Chuyển trạng thái món tại bếp theo đúng thứ tự: Sent -> Preparing -> Ready.</summary>
    public async Task<bool> UpdateKitchenItemStatusAsync(int itemId, ItemStatus status)
    {
        var item = await _db.OrderItems.FindAsync(itemId);
        if (item != null && ((item.Status == ItemStatus.Sent && status == ItemStatus.Preparing) ||
                             (item.Status == ItemStatus.Preparing && status == ItemStatus.Ready)))
        {
            item.Status = status;
            await _db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    /// <summary>Helper dùng chung cho các bước chuyển trạng thái món và trả về mã bàn.</summary>
    private async Task<int?> TransitionItemAsync(int itemId, Func<ItemStatus, bool> canTransition, ItemStatus nextStatus)
    {
        var item = await _db.OrderItems.Include(i => i.Order).FirstOrDefaultAsync(i => i.Id == itemId);
        if (item != null && canTransition(item.Status))
        {
            item.Status = nextStatus;
            await _db.SaveChangesAsync();
        }
        return item?.Order?.TableId;
    }

    /// <summary>Phục vụ xác nhận món khách yêu cầu (Requested -> Sent) để gửi bếp.</summary>
    public Task<int?> ConfirmItemAsync(int itemId) =>
        TransitionItemAsync(itemId, s => s == ItemStatus.Requested, ItemStatus.Sent);

    /// <summary>Phục vụ xác nhận đã bưng món ra bàn (Ready -> Served).</summary>
    public Task<int?> ServeItemAsync(int itemId) =>
        TransitionItemAsync(itemId, s => s == ItemStatus.Ready, ItemStatus.Served);

    /// <summary>Hủy món khi chưa vào bếp chế biến (Requested/Sent -> Cancelled).</summary>
    public Task<int?> CancelItemAsync(int itemId) =>
        TransitionItemAsync(itemId, s => s is ItemStatus.Requested or ItemStatus.Sent, ItemStatus.Cancelled);
}
