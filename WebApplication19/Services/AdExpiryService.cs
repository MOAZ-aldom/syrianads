using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;

namespace SyrianAds.Services
{
    // خدمة تعمل في الخلفية كل ساعة لحذف الإعلانات المنتهية
    public class AdExpiryService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<AdExpiryService> _logger;

        public AdExpiryService(IServiceProvider services, ILogger<AdExpiryService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ExpireOldAds();
                // تعمل كل ساعة
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task ExpireOldAds()
        {
            try
            {
                using var scope = _services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // جلب الإعلانات المنتهية الصلاحية
                var expiredAds = await db.Ads
                    .Where(a => a.Status == AdStatus.Approved
                             && a.ExpiresAt.HasValue
                             && a.ExpiresAt < DateTime.Now)
                    .ToListAsync();

                if (expiredAds.Any())
                {
                    foreach (var ad in expiredAds)
                    {
                        ad.Status = AdStatus.Expired;

                        // إشعار المستخدم
                        db.Notifications.Add(new Notification
                        {
                            Title = "انتهت صلاحية إعلانك",
                            Message = $"انتهت مدة إعلانك '{ad.Title}' (30 يوم). يمكنك نشره مجدداً.",
                            UserId = ad.UserId,
                            Link = $"/Ads/MyAds"
                        });
                    }

                    await db.SaveChangesAsync();
                    _logger.LogInformation($"تم إنهاء صلاحية {expiredAds.Count} إعلان");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في خدمة إنهاء صلاحية الإعلانات");
            }
        }
    }
}
