using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Models;

namespace RestaurantManagement.Data;

/// <summary>
/// DbContext chính của hệ thống, ánh xạ 8 thực thể sang các bảng trong SQL Server
/// và cấu hình chỉ mục duy nhất (Unique Index) cùng quy tắc khóa ngoại.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<DiningTable> Tables => Set<DiningTable>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>Cấu hình ràng buộc khóa ngoại và chỉ mục duy nhất trên mô hình dữ liệu.</summary>
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Invoice>().HasIndex(i => i.OrderId).IsUnique();
        b.Entity<Invoice>().HasOne(i => i.Order).WithOne(o => o.Invoice).HasForeignKey<Invoice>(i => i.OrderId);
        b.Entity<Order>().HasOne(o => o.Waiter).WithMany().HasForeignKey(o => o.WaiterId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Invoice>().HasOne(i => i.Cashier).WithMany().HasForeignKey(i => i.CashierId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Reservation>().HasOne(r => r.Customer).WithMany().HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Reservation>().HasOne(r => r.Table).WithMany().HasForeignKey(r => r.TableId).OnDelete(DeleteBehavior.NoAction);
    }
}
