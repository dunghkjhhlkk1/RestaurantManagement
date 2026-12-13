using RestaurantManagement.Models;
using RestaurantManagement.ViewModels;

namespace RestaurantManagement.Interfaces;

/// <summary>
/// Giao diện quản lý đơn gọi món theo bàn và luồng chế biến tại bếp.
/// </summary>
public interface IOrderRepository
{
    /// <summary>Lấy đơn đang mở của bàn hoặc tạo mới và đánh dấu bàn có khách.</summary>
    Task<Order> GetOrCreateOpenOrderAsync(int tableId, int? waiterId);

    /// <summary>Thêm danh sách món từ giỏ hàng vào đơn với trạng thái chỉ định.</summary>
    Task<int> AddItemsToOrderAsync(int orderId, IEnumerable<CartLine> lines, ItemStatus status, bool byCustomer);

    /// <summary>Lấy từ điển các đơn đang mở theo mã bàn.</summary>
    Task<Dictionary<int, Order>> GetOpenOrdersByTableAsync();

    /// <summary>Lấy danh sách các đơn đang mở kèm bàn và chi tiết món.</summary>
    Task<List<Order>> GetOpenOrdersWithDetailsAsync();

    /// <summary>Lấy chi tiết đơn hàng theo mã đơn.</summary>
    Task<Order?> GetOrderWithDetailsAsync(int id);

    /// <summary>Lấy đơn đang mở của một bàn kèm chi tiết món ăn.</summary>
    Task<Order?> GetOpenOrderByTableWithItemsAsync(int tableId);

    /// <summary>Lấy đơn đang mở theo mã đơn.</summary>
    Task<Order?> GetOpenOrderByIdAsync(int orderId);

    /// <summary>Kiểm tra mã đơn có thuộc về bàn đang mở hay không.</summary>
    Task<bool> IsOpenOrderForTableAsync(int orderId, int tableId);

    /// <summary>Lấy danh sách các món đang chờ làm, đang làm hoặc đã xong cho màn hình bếp.</summary>
    Task<List<OrderItem>> GetKitchenOrderItemsAsync();

    /// <summary>Cập nhật trạng thái chế biến của món tại bếp (Sent -> Preparing -> Ready).</summary>
    Task<bool> UpdateKitchenItemStatusAsync(int itemId, ItemStatus status);

    /// <summary>Phục vụ xác nhận món khách yêu cầu và gửi xuống bếp.</summary>
    Task<int?> ConfirmItemAsync(int itemId);

    /// <summary>Phục vụ xác nhận đã bưng món ra bàn.</summary>
    Task<int?> ServeItemAsync(int itemId);

    /// <summary>Hủy món khi bếp chưa bắt đầu chế biến.</summary>
    Task<int?> CancelItemAsync(int itemId);
}
