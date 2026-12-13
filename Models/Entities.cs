using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantManagement.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff"; // Gộp Phục vụ (Waiter) & Thu ngân (Cashier)
    public const string Kitchen = "Kitchen";
    public const string Customer = "Customer";

    // Hỗ trợ tương thích ngược
    public const string Waiter = "Staff";
    public const string Cashier = "Staff";
}

public class AppUser
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string Username { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(20)] public string Role { get; set; } = Roles.Staff;
    public bool IsActive { get; set; } = true;
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public class Category
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    public List<MenuItem> Items { get; set; } = new();
}

public class MenuItem
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal Price { get; set; }
    [StringLength(300)] public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public enum TableStatus { Empty = 0, Occupied = 1 }

public class DiningTable
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string Name { get; set; } = "";
    public int Capacity { get; set; } = 4;
    public TableStatus Status { get; set; } = TableStatus.Empty;
}

public enum ReservationStatus { Pending = 0, Confirmed = 1, CheckedIn = 2, Cancelled = 3, Expired = 4 }

public class Reservation
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public AppUser? Customer { get; set; }
    public int TableId { get; set; }
    public DiningTable? Table { get; set; }
    public DateTime ReservedAt { get; set; }   // Ngày+giờ khách muốn ăn
    public int GuestCount { get; set; } = 2;
    [StringLength(300)] public string? Note { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CheckedInAt { get; set; }
}

public enum OrderStatus { Open = 0, Paid = 1, Cancelled = 2 }

public class Order
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public DiningTable? Table { get; set; }
    public int? WaiterId { get; set; }
    public AppUser? Waiter { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public OrderStatus Status { get; set; } = OrderStatus.Open;
    public List<OrderItem> Items { get; set; } = new();
    public Invoice? Invoice { get; set; }

    [NotMapped]
    public decimal Subtotal => Items.Where(i => i.Status != ItemStatus.Cancelled).Sum(i => i.UnitPrice * i.Quantity);
}

/// <summary>Requested = khách yêu cầu (chờ phục vụ xác nhận); Sent = đã gửi bếp; Preparing = đang làm; Ready = đã xong; Served = đã phục vụ.</summary>
public enum ItemStatus { Requested = 0, Sent = 1, Preparing = 2, Ready = 3, Served = 4, Cancelled = 5 }

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int MenuItemId { get; set; }
    public MenuItem? MenuItem { get; set; }
    public int Quantity { get; set; } = 1;
    [Column(TypeName = "decimal(18,0)")] public decimal UnitPrice { get; set; }
    [StringLength(200)] public string? Note { get; set; }
    public ItemStatus Status { get; set; } = ItemStatus.Sent;
    public bool RequestedByCustomer { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum PaymentMethod { Cash = 0, Card = 1, Transfer = 2 }

public class Invoice
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int CashierId { get; set; }
    public AppUser? Cashier { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal Subtotal { get; set; }
    public int DiscountPercent { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal DiscountAmount { get; set; }
    public int VatPercent { get; set; } = 8;
    [Column(TypeName = "decimal(18,0)")] public decimal VatAmount { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal Total { get; set; }
    public PaymentMethod Method { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal AmountReceived { get; set; }
    [Column(TypeName = "decimal(18,0)")] public decimal ChangeAmount { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;
}

public static class Display
{
    public static string Vnd(decimal v) => string.Format(new System.Globalization.CultureInfo("vi-VN"), "{0:N0}đ", v);
    public static string Text(this ItemStatus s) => s switch
    {
        ItemStatus.Requested => "Khách yêu cầu",
        ItemStatus.Sent => "Chờ bếp",
        ItemStatus.Preparing => "Đang làm",
        ItemStatus.Ready => "Đã xong - chờ phục vụ",
        ItemStatus.Served => "Đã phục vụ",
        _ => "Đã hủy"
    };
    public static string Color(this ItemStatus s) => s switch
    {
        ItemStatus.Requested => "bg-purple-100 text-purple-700",
        ItemStatus.Sent => "bg-amber-100 text-amber-700",
        ItemStatus.Preparing => "bg-blue-100 text-blue-700",
        ItemStatus.Ready => "bg-green-100 text-green-700",
        ItemStatus.Served => "bg-slate-100 text-slate-600",
        _ => "bg-red-100 text-red-600 line-through"
    };
    public static string Text(this PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "Tiền mặt", PaymentMethod.Card => "Thẻ", _ => "Chuyển khoản"
    };
    public static string Text(this ReservationStatus s) => s switch {
        ReservationStatus.Pending => "Chờ xác nhận",
        ReservationStatus.Confirmed => "Đã xác nhận",
        ReservationStatus.CheckedIn => "Đã check-in",
        ReservationStatus.Cancelled => "Đã hủy",
        _ => "Hết hạn"
    };
    public static string Color(this ReservationStatus s) => s switch {
        ReservationStatus.Pending => "bg-amber-100 text-amber-700",
        ReservationStatus.Confirmed => "bg-blue-100 text-blue-700",
        ReservationStatus.CheckedIn => "bg-green-100 text-green-700",
        ReservationStatus.Cancelled => "bg-red-100 text-red-700",
        _ => "bg-slate-100 text-slate-500"
    };
}
