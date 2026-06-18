using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Models;

namespace SyrianAds.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Ad> Ads { get; set; }
        public DbSet<AdImage> AdImages { get; set; }
        public DbSet<AdLike> AdLikes { get; set; }
        public DbSet<AdAttribute> AdAttributes { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
        public DbSet<BankCard> BankCards { get; set; }
        public DbSet<SiteSettings> SiteSettings { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Complaint> Complaints { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Ad>().HasIndex(a => a.Status);
            builder.Entity<Ad>().HasIndex(a => a.CategoryId);
            builder.Entity<Ad>().HasIndex(a => a.UserId);
            builder.Entity<Ad>().HasIndex(a => a.IsPromoted);
            builder.Entity<Ad>().HasIndex(a => a.ExpiresAt);
            builder.Entity<Notification>().HasIndex(n => n.UserId);
            builder.Entity<AdLike>().HasIndex(l => new { l.AdId, l.UserId });

            builder.Entity<Complaint>().HasIndex(c => c.UserId);
            builder.Entity<Complaint>().HasIndex(c => c.Status);
            builder.Entity<Ad>().Property(a => a.Price).HasPrecision(18, 2);
            builder.Entity<BankCard>().Property(b => b.Balance).HasPrecision(18, 2);
            builder.Entity<PaymentTransaction>().Property(p => p.Amount).HasPrecision(18, 2);

            // Seed Categories
            builder.Entity<Category>().HasData(
                // Main Categories
                new Category { Id = 1, NameAr = "المركبات", NameEn = "Vehicles", IconClass = "fas fa-car", SortOrder = 1 },
                new Category { Id = 2, NameAr = "العقارات والبيوت", NameEn = "Real Estate", IconClass = "fas fa-home", SortOrder = 2 },
                new Category { Id = 3, NameAr = "الأدوات المنزلية", NameEn = "Home Tools", IconClass = "fas fa-couch", SortOrder = 3 },
                new Category { Id = 4, NameAr = "الأدوات المستعملة", NameEn = "Used Items", IconClass = "fas fa-recycle", SortOrder = 4 },
                new Category { Id = 5, NameAr = "الأجهزة الكهربائية", NameEn = "Electronics", IconClass = "fas fa-bolt", SortOrder = 5 },
                new Category { Id = 6, NameAr = "الخدمات العامة", NameEn = "Services", IconClass = "fas fa-wrench", SortOrder = 6 },

                // Vehicles Sub
                new Category { Id = 7, NameAr = "السيارات", NameEn = "Cars", IconClass = "fas fa-car", ParentCategoryId = 1, SortOrder = 1 },
                new Category { Id = 8, NameAr = "الدراجات النارية", NameEn = "Motorcycles", IconClass = "fas fa-motorcycle", ParentCategoryId = 1, SortOrder = 2 },
                new Category { Id = 9, NameAr = "الشاحنات والحافلات", NameEn = "Trucks & Buses", IconClass = "fas fa-truck", ParentCategoryId = 1, SortOrder = 3 },
                new Category { Id = 10, NameAr = "قطع غيار السيارات", NameEn = "Car Parts", IconClass = "fas fa-cogs", ParentCategoryId = 1, SortOrder = 4 },

                // Real Estate Sub
                new Category { Id = 11, NameAr = "شقق للبيع", NameEn = "Apartments for Sale", IconClass = "fas fa-building", ParentCategoryId = 2, SortOrder = 1 },
                new Category { Id = 12, NameAr = "شقق للإيجار", NameEn = "Apartments for Rent", IconClass = "fas fa-key", ParentCategoryId = 2, SortOrder = 2 },
                new Category { Id = 13, NameAr = "أراضي", NameEn = "Land", IconClass = "fas fa-map", ParentCategoryId = 2, SortOrder = 3 },
                new Category { Id = 14, NameAr = "محلات تجارية", NameEn = "Shops", IconClass = "fas fa-store", ParentCategoryId = 2, SortOrder = 4 },

                // Electronics Sub
                new Category { Id = 15, NameAr = "هواتف وأجهزة لوحية", NameEn = "Phones & Tablets", IconClass = "fas fa-mobile-alt", ParentCategoryId = 5, SortOrder = 1 },
                new Category { Id = 16, NameAr = "حاسوب ولابتوب", NameEn = "Computers & Laptops", IconClass = "fas fa-laptop", ParentCategoryId = 5, SortOrder = 2 },
                new Category { Id = 17, NameAr = "تلفاز وأجهزة صوتية", NameEn = "TV & Audio", IconClass = "fas fa-tv", ParentCategoryId = 5, SortOrder = 3 },

                // Services Sub
                new Category { Id = 18, NameAr = "خدمات البناء", NameEn = "Construction", IconClass = "fas fa-hard-hat", ParentCategoryId = 6, SortOrder = 1 },
                new Category { Id = 19, NameAr = "خدمات التنظيف", NameEn = "Cleaning", IconClass = "fas fa-broom", ParentCategoryId = 6, SortOrder = 2 },
                new Category { Id = 20, NameAr = "خدمات التعليم", NameEn = "Education", IconClass = "fas fa-graduation-cap", ParentCategoryId = 6, SortOrder = 3 },
                new Category { Id = 21, NameAr = "خدمات النقل", NameEn = "Transportation", IconClass = "fas fa-truck-moving", ParentCategoryId = 6, SortOrder = 4 }
            );

            // ============================================================
            // Seed بطاقات بنكية وهمية (محاكاة "بنك" حقيقي للتحقق من الدفع)
            // استخدم هذه البيانات بالضبط أثناء تجربة ميزة الترويج/الدفع
            // ============================================================
            builder.Entity<BankCard>().HasData(
                // بطاقة برصيد كافٍ — الدفع سينجح
                new BankCard
                {
                    Id = 1,
                    CardNumber = "4111111111111111",
                    CardHolder = "MOAZ ALDOM",
                    ExpiryDate = "12/27",
                    CVV = "123",
                    Balance = 100m,
                    Currency = "USD"
                },
                // بطاقة برصيد قليل (أقل من سعر بعض خطط الترويج) — لتجربة "لا يوجد رصيد كافٍ"
                new BankCard
                {
                    Id = 2,
                    CardNumber = "4222222222222222",
                    CardHolder = "TEST USER",
                    ExpiryDate = "10/26",
                    CVV = "456",
                    Balance = 2.5m,
                    Currency = "USD"
                },
                // بطاقة رصيدها صفر — الدفع سيفشل دائماً
                new BankCard
                {
                    Id = 3,
                    CardNumber = "4000000000000002",
                    CardHolder = "NO BALANCE",
                    ExpiryDate = "01/26",
                    CVV = "111",
                    Balance = 0m,
                    Currency = "USD"
                }
            );
        }
    }
}
