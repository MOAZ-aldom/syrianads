using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Database — PostgreSQL في الإنتاج (Railway)، SQL Server محلياً
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (!string.IsNullOrEmpty(databaseUrl))
    {
        // Railway PostgreSQL
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':');
        var connStr = $"Host={uri.Host};Port={uri.Port};Database={uri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={userInfo[1]};SSL Mode=Require;Trust Server Certificate=true;";
        options.UseNpgsql(connStr);
    }
    else
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
    }
});

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "SyrianAds.Auth";
});

// فحص Security Stamp على كل طلب لطرد المستخدمين المحظورين أو المسحوبة صلاحياتهم فوراً
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("create_ad", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(10);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("like", opt =>
    {
        opt.PermitLimit = 30;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
    options.RejectionStatusCode = 429;
});

builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});
// خدمة إرسال الإيميل
builder.Services.AddScoped<SyrianAds.Services.EmailService>();
// خدمة الحذف التلقائي للإعلانات المنتهية
builder.Services.AddHostedService<SyrianAds.Services.AdExpiryService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Default route
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed admin user and roles
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        // تسجيل خدمة الإيميل لتتمكن من استخدامها في الكنترولرات
    
        await db.Database.MigrateAsync();

        // Create roles
        foreach (var role in new[] { "Admin", "User" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Create admin
        const string adminEmail = "admin@syrianads.com";
        ApplicationUser? adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "مدير المنصة",
                EmailConfirmed = true,
                IsEmailVerified = true
            };
            var result = await userManager.CreateAsync(adminUser, "Admin@123456");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // Seed demo ads if DB is empty
        if (!db.Ads.Any())
        {
            const string demoEmail = "demo@syrianads.com";
            var demoUser = await userManager.FindByEmailAsync(demoEmail);
            if (demoUser == null)
            {
                demoUser = new ApplicationUser
                {
                    UserName = demoEmail, Email = demoEmail,
                    FullName = "مستخدم تجريبي", EmailConfirmed = true, IsEmailVerified = true,
                    City = "دمشق", CreatedAt = DateTime.UtcNow
                };
                var r = await userManager.CreateAsync(demoUser, "Demo@123456");
                if (r.Succeeded) await userManager.AddToRoleAsync(demoUser, "User");
            }

            var demoAds = new[]
            {
                new SyrianAds.Models.Ad { Title = "تويوتا كامري 2019 للبيع", Description = "سيارة بحالة ممتازة، ماشية 85,000 كم، صيانة دورية، لون أبيض لؤلؤي، كاملة المواصفات.", Price = 12500, PriceCurrency = "USD", City = "دمشق", PhoneNumber = "0991234567", CategoryId = 7, UserId = demoUser!.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), IsPromoted = true, PromotedUntil = DateTime.UtcNow.AddDays(7), ViewsCount = 142 },
                new SyrianAds.Models.Ad { Title = "شقة للإيجار في المزة", Description = "شقة 3 غرف وصالون، طابق ثالث، مصعد، موقف سيارة، قريبة من الخدمات.", Price = 350, PriceCurrency = "USD", City = "دمشق", District = "المزة", PhoneNumber = "0995678901", CategoryId = 12, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 89 },
                new SyrianAds.Models.Ad { Title = "آيفون 14 برو ماكس 256GB", Description = "آيفون 14 برو ماكس لون ذهبي، استخدام 6 أشهر، بكامل ملحقاته وكرتونه الأصلي.", Price = 850, PriceCurrency = "USD", City = "حلب", PhoneNumber = "0944321098", CategoryId = 15, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 231 },
                new SyrianAds.Models.Ad { Title = "أرض للبيع في جرمانا", Description = "أرض مساحة 500 م²، موقع استراتيجي، قريبة من الطريق الرئيسي، ملكية مسجلة.", Price = 45000, PriceCurrency = "USD", City = "دمشق", District = "جرمانا", PhoneNumber = "0933111222", CategoryId = 13, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), IsPromoted = true, PromotedUntil = DateTime.UtcNow.AddDays(14), ViewsCount = 67 },
                new SyrianAds.Models.Ad { Title = "دراجة نارية هوندا 2021", Description = "دراجة هوندا CBR 250R، حالة ممتازة، ماشية 15,000 كم، تسجيل سنوي جديد.", Price = 3200, PriceCurrency = "USD", City = "اللاذقية", PhoneNumber = "0966555444", CategoryId = 8, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 54 },
                new SyrianAds.Models.Ad { Title = "لابتوب Dell XPS 15 للبيع", Description = "Dell XPS 15 معالج i7 الجيل 12، RAM 16GB، SSD 512GB، شاشة 4K OLED.", Price = 1100, PriceCurrency = "USD", City = "حمص", PhoneNumber = "0933777888", CategoryId = 16, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 178 },
                new SyrianAds.Models.Ad { Title = "خدمات تنظيف منازل احترافية", Description = "فريق متخصص في تنظيف المنازل والشقق والمكاتب. خبرة 5 سنوات، مواد عالية الجودة.", City = "دمشق", PhoneNumber = "0991000111", CategoryId = 19, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 33 },
                new SyrianAds.Models.Ad { Title = "غسالة Samsung 7KG للبيع", Description = "غسالة Samsung فول أوتوماتيك، استخدام سنتين، شغالة بشكل ممتاز، مع ضمان.", Price = 180, PriceCurrency = "USD", City = "حلب", PhoneNumber = "0944222333", CategoryId = 3, UserId = demoUser.Id, Status = SyrianAds.Models.AdStatus.Approved, ExpiresAt = DateTime.UtcNow.AddDays(30), ViewsCount = 45 },
            };

            db.Ads.AddRange(demoAds);
            await db.SaveChangesAsync();
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error during database seeding");
    }
}

app.Run();
