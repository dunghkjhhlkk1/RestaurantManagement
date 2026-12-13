namespace RestaurantManagement.ViewModels;

/// <summary>Đại diện một dòng món ăn trong giỏ hàng gửi từ trình duyệt.</summary>
public class CartLine
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public string? Note { get; set; }
}

/// <summary>Dữ liệu yêu cầu gọi món theo bàn gửi lên từ AJAX.</summary>
public class CartRequest
{
    public int TableId { get; set; }
    public List<CartLine> Lines { get; set; } = new();
}
