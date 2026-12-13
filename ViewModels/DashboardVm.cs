namespace RestaurantManagement.ViewModels;

/// <summary>ViewModel tổng hợp số liệu báo cáo doanh thu và món bán chạy cho Admin.</summary>
public class DashboardVm
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal Revenue { get; set; }
    public int InvoiceCount { get; set; }
    public List<(string Name, int Qty, decimal Amount)> TopItems { get; set; } = new();
    public List<(DateTime Day, decimal Amount)> ByDay { get; set; } = new();
}
