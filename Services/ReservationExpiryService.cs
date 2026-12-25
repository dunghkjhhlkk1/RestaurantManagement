using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Services;

/// <summary>
/// Tiến trình chạy nền (BackgroundService) định kỳ kiểm tra và tự động hủy
/// các lịch đặt bàn quá 1 tiếng nhưng khách chưa xác nhận check-in.
/// </summary>
public class ReservationExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReservationExpiryService> _logger;

    public ReservationExpiryService(IServiceScopeFactory scopeFactory, ILogger<ReservationExpiryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Vòng lặp thực thi định kỳ mỗi 2 phút trong suốt vòng đời ứng dụng.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            try
            {
                // Tạo scope mới vì DbContext/Repository có vòng đời Scoped
                using var scope = _scopeFactory.CreateScope();
                var reservationRepo = scope.ServiceProvider.GetRequiredService<IReservationRepository>();
                await reservationRepo.AutoExpireReservationsAsync();
                _logger.LogInformation("ReservationExpiryService executed AutoExpireReservationsAsync.");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error in ReservationExpiryService");
            }
        }
    }
}
