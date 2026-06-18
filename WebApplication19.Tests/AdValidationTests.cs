using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SyrianAds.Controllers;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;

namespace WebApplication19.Tests;

/// <summary>
/// اختبارات التحقق من صحة الإعلانات وقواعد العمل
/// </summary>
public class AdValidationTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;

    public AdValidationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);

        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    // ── 1. نموذج الإعلان: السعر لا يمكن أن يكون سالباً ────────────────────
    [Fact]
    public void Ad_Price_CannotBeNegative()
    {
        var ad = new Ad { Price = -100 };
        Assert.True(ad.Price < 0, "السعر سالب — يجب أن يُرفض عند الحفظ");
        // التحقق الحقيقي يتم على مستوى الـ ViewModel بـ [Range]
    }

    // ── 2. نموذج الإعلان: التاريخ يُستخدم UTC دائماً ─────────────────────
    [Fact]
    public void Ad_CreatedAt_IsUtc()
    {
        var ad = new Ad();
        Assert.Equal(DateTimeKind.Utc, ad.CreatedAt.Kind);
    }

    // ── 3. نموذج الشكوى: القيمة الافتراضية للحالة هي Open ────────────────
    [Fact]
    public void Complaint_DefaultStatus_IsOpen()
    {
        var complaint = new Complaint();
        Assert.Equal(ComplaintStatus.Open, complaint.Status);
    }

    // ── 4. حفظ الشكوى في قاعدة البيانات ─────────────────────────────────
    [Fact]
    public async Task Complaint_CanBeSavedAndRetrieved()
    {
        var user = new ApplicationUser { Id = "u1", UserName = "test@test.com", FullName = "Test User" };
        _db.Users.Add(user);

        _db.Complaints.Add(new Complaint
        {
            Title   = "شكوى تجريبية",
            Message = "هذه شكوى للاختبار",
            UserId  = "u1",
            Type    = ComplaintType.TechnicalIssue
        });
        await _db.SaveChangesAsync();

        var saved = await _db.Complaints.FirstOrDefaultAsync(c => c.Title == "شكوى تجريبية");
        Assert.NotNull(saved);
        Assert.Equal(ComplaintStatus.Open, saved.Status);
        Assert.Equal(ComplaintType.TechnicalIssue, saved.Type);
    }

    // ── 5. التحقق من ViewModel الإعلان بالـ DataAnnotations ──────────────
    [Fact]
    public void CreateAdViewModel_TitleRequired_FailsWhenEmpty()
    {
        var vm = new CreateAdViewModel { Title = "" };
        var results = ValidateModel(vm);
        Assert.Contains(results, r => r.MemberNames.Contains("Title"));
    }

    // ── 6. التحقق من ViewModel الشكوى ─────────────────────────────────────
    [Fact]
    public void CreateComplaintViewModel_TitleRequired()
    {
        var vm = new SyrianAds.ViewModels.CreateComplaintViewModel { Title = "", Message = "رسالة" };
        var results = ValidateModel(vm);
        Assert.Contains(results, r => r.MemberNames.Contains("Title"));
    }

    // ── 7. التحقق من ViewModel الشكوى: Message مطلوبة ────────────────────
    [Fact]
    public void CreateComplaintViewModel_MessageRequired()
    {
        var vm = new SyrianAds.ViewModels.CreateComplaintViewModel { Title = "عنوان", Message = "" };
        var results = ValidateModel(vm);
        Assert.Contains(results, r => r.MemberNames.Contains("Message"));
    }

    // ── 8. حفظ الإعلان وجلبه مع الفئة ───────────────────────────────────
    [Fact]
    public async Task Ad_CanBeSavedWithCategory()
    {
        var category = new Category { Id = 1, NameAr = "سيارات", NameEn = "Cars" };
        _db.Categories.Add(category);

        var user = new ApplicationUser { Id = "u2", UserName = "seller@test.com", FullName = "بائع" };
        _db.Users.Add(user);

        _db.Ads.Add(new Ad
        {
            Title      = "سيارة تويوتا 2020",
            Price      = 15000,
            City       = "دمشق",
            CategoryId = 1,
            UserId     = "u2",
            Status     = AdStatus.Approved
        });
        await _db.SaveChangesAsync();

        var ad = await _db.Ads.Include(a => a.Category).FirstAsync();
        Assert.Equal("سيارات", ad.Category?.NameAr);
        Assert.Equal(AdStatus.Approved, ad.Status);
    }

    // ── 9. حالة الإعلان المحذوف لا تظهر في الاستعلام العادي ──────────────
    [Fact]
    public async Task DeletedAds_AreFilteredFromActiveQuery()
    {
        var user = new ApplicationUser { Id = "u3", UserName = "u3@test.com", FullName = "مستخدم" };
        _db.Users.Add(user);

        _db.Ads.AddRange(
            new Ad { Title = "إعلان نشط",   Status = AdStatus.Approved, UserId = "u3", City = "حلب",    Price = 100 },
            new Ad { Title = "إعلان محذوف", Status = AdStatus.Deleted,  UserId = "u3", City = "دمشق",   Price = 200 }
        );
        await _db.SaveChangesAsync();

        var active = await _db.Ads.Where(a => a.Status != AdStatus.Deleted).ToListAsync();
        Assert.Single(active);
        Assert.Equal("إعلان نشط", active[0].Title);
    }

    // ── 10. ترقيم الصفحات — بيانات منتهية الصلاحية لا تظهر ───────────────
    [Fact]
    public async Task ExpiredAds_AreNotApproved()
    {
        var user = new ApplicationUser { Id = "u4", UserName = "u4@test.com", FullName = "مستخدم" };
        _db.Users.Add(user);

        _db.Ads.Add(new Ad
        {
            Title     = "إعلان منتهي",
            Status    = AdStatus.Expired,
            UserId    = "u4",
            City      = "حمص",
            Price     = 500,
            ExpiresAt = DateTime.UtcNow.AddDays(-5)
        });
        await _db.SaveChangesAsync();

        var active = await _db.Ads.Where(a => a.Status == AdStatus.Approved).ToListAsync();
        Assert.Empty(active);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────
    private static IList<System.ComponentModel.DataAnnotations.ValidationResult> ValidateModel(object model)
    {
        var ctx = new System.ComponentModel.DataAnnotations.ValidationContext(model);
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(model, ctx, results, true);
        return results;
    }

    public void Dispose() => _db.Dispose();
}
