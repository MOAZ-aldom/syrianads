using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SyrianAds.Models
{
    // ===== USER =====
    public class ApplicationUser : IdentityUser
    {
        [Required] public string FullName { get; set; } = "";
        public string? ProfileImageUrl { get; set; }
        public string? PhoneNumber2 { get; set; }
        public string? City { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsBlocked { get; set; } = false;

        // التحقق من البريد الإلكتروني
        public bool IsEmailVerified { get; set; } = false;
        public string? EmailVerificationCode { get; set; }
        public DateTime? VerificationCodeExpiry { get; set; }

        // صلاحيات مخصصة للأدمن (JSON مخزن كنص)
        public string? AdminPermissionsJson { get; set; }

        public ICollection<Ad> Ads { get; set; } = new List<Ad>();
        public ICollection<AdLike> Likes { get; set; } = new List<AdLike>();
        public ICollection<PaymentTransaction> Payments { get; set; } = new List<PaymentTransaction>();
    }

    // صلاحيات الأدمن المخصصة
    public class AdminPermissions
    {
        public bool CanApproveAds { get; set; } = true;
        public bool CanDeleteAds { get; set; } = false;
        public bool CanManageUsers { get; set; } = false;
        public bool CanViewStatistics { get; set; } = true;
        public bool CanBlockUsers { get; set; } = false;
        public bool CanManageComplaints { get; set; } = false;
    }

    // ===== CATEGORY =====
    public class Category
    {
        public int Id { get; set; }
        [Required] public string NameAr { get; set; } = "";
        public string? NameEn { get; set; }
        public string? IconClass { get; set; }
        public string? ImageUrl { get; set; }
        public int? ParentCategoryId { get; set; }
        [ForeignKey("ParentCategoryId")] public Category? ParentCategory { get; set; }
        public ICollection<Category> SubCategories { get; set; } = new List<Category>();
        public ICollection<Ad> Ads { get; set; } = new List<Ad>();
        public int SortOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    // ===== AD =====
    public class Ad
    {
        public int Id { get; set; }
        [Required] public string Title { get; set; } = "";
        [Required] public string Description { get; set; } = "";
        public decimal? Price { get; set; }
        public string? PriceCurrency { get; set; } = "SYP";
        public string? City { get; set; }
        public string? District { get; set; }
        public string PhoneNumber { get; set; } = "";
        public AdStatus Status { get; set; } = AdStatus.Pending;
        public bool IsPromoted { get; set; } = false;
        public DateTime? PromotedUntil { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        // الإعلان يُحذف تلقائياً بعد شهر من النشر
        public DateTime? ExpiresAt { get; set; }
        public int ViewsCount { get; set; } = 0;

        // سبب وجود الإعلان حالياً بحالة "بانتظار المراجعة" (جديد / معدّل / إعادة نشر)
        public AdPendingReason? PendingReason { get; set; }

        // آخر سبب رفض كتبه الأدمن (لعرضه على المستخدم)
        public string? RejectionReason { get; set; }

        public string UserId { get; set; } = "";
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        public int CategoryId { get; set; }
        [ForeignKey("CategoryId")] public Category Category { get; set; } = null!;
        public ICollection<AdImage> Images { get; set; } = new List<AdImage>();
        public ICollection<AdLike> Likes { get; set; } = new List<AdLike>();
        public ICollection<AdAttribute> Attributes { get; set; } = new List<AdAttribute>();

        [NotMapped]
        public int LikesCount => Likes?.Count ?? 0;

        [NotMapped]
        public double LikePercentage
        {
            get
            {
                if (ViewsCount == 0) return 0;
                return Math.Round((double)LikesCount / ViewsCount * 100, 1);
            }
        }
    }

    public enum AdStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        Expired = 3,
        // محذوف: فقط عندما يحذفه المستخدم نفسه قبل أن يوافق عليه الأدمن (لم يُنشر مطلقاً)
        Deleted = 4,
        // محظور: عندما يحظره الأدمن إعلاناً كان منشوراً (يبقى مخزناً بقاعدة البيانات لكن لا يُعرض للزوار)
        Blocked = 5
    }

    // سبب وجود الإعلان بحالة "بانتظار المراجعة" — يساعد الأدمن على فهم سياق الطلب
    public enum AdPendingReason
    {
        New = 0,         // إعلان جديد لأول مرة
        Edited = 1,       // إعلان كان منشوراً وتم تعديله فأصبح يحتاج مراجعة جديدة
        Republished = 2   // إعلان كان منتهي الصلاحية وطلب صاحبه إعادة نشره
    }

    // ===== AD IMAGE =====
    public class AdImage
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = "";
        public bool IsMain { get; set; } = false;
        public int AdId { get; set; }
        [ForeignKey("AdId")] public Ad Ad { get; set; } = null!;
    }

    // ===== AD LIKE =====
    public class AdLike
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? SessionId { get; set; }
        public int AdId { get; set; }
        [ForeignKey("AdId")] public Ad Ad { get; set; } = null!;
        [ForeignKey("UserId")] public ApplicationUser? User { get; set; }
        public DateTime LikedAt { get; set; } = DateTime.UtcNow;
    }

    // ===== AD ATTRIBUTE (for dynamic fields per category) =====
    public class AdAttribute
    {
        public int Id { get; set; }
        public string Key { get; set; } = "";
        public string KeyAr { get; set; } = "";
        public string Value { get; set; } = "";
        public int AdId { get; set; }
        [ForeignKey("AdId")] public Ad Ad { get; set; } = null!;
    }

    // ===== PAYMENT TRANSACTION =====
    public class PaymentTransaction
    {
        public int Id { get; set; }
        public string TransactionId { get; set; } = Guid.NewGuid().ToString();
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "USD";
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public PaymentType Type { get; set; } = PaymentType.AdPromotion;
        public string? CardNumber { get; set; }
        public string? CardHolder { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        // ملاحظة: تاريخ بدء الترويج محذوف - يُحسب من CreatedAt
        public string UserId { get; set; } = "";
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        public int? AdId { get; set; }
        [ForeignKey("AdId")] public Ad? Ad { get; set; }
        public int PromotionDays { get; set; } = 7;
    }

    public enum PaymentStatus { Pending, Success, Failed }
    public enum PaymentType { AdPromotion }

    // ===== BANK CARD (محاكاة جدول بنك حقيقي للتحقق من الدفع) =====
    // هذا الجدول يمثل "البنك": فيه أرقام بطاقات وهمية وأرصدتها
    // عند الدفع، يتم التحقق من تطابق بيانات البطاقة المُدخلة مع سجل هنا، ثم التحقق من كفاية الرصيد وخصمه
    public class BankCard
    {
        public int Id { get; set; }
        [Required] public string CardNumber { get; set; } = "";
        [Required] public string CardHolder { get; set; } = "";
        // بصيغة MM/YY
        [Required] public string ExpiryDate { get; set; } = "";
        [Required] public string CVV { get; set; } = "";
        public decimal Balance { get; set; } = 0;
        public string Currency { get; set; } = "USD";
    }

    // ===== SITE SETTINGS =====
    public class SiteSettings
    {
        public int Id { get; set; }
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
    }

    // ===== COMPLAINT =====
    public class Complaint
    {
        public int Id { get; set; }
        [Required] public string Title { get; set; } = "";
        [Required] public string Message { get; set; } = "";
        public ComplaintType Type { get; set; } = ComplaintType.Other;
        public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;
        public string? AdminReply { get; set; }
        public DateTime? RepliedAt { get; set; }
        public string UserId { get; set; } = "";
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        public int? AdId { get; set; }
        [ForeignKey("AdId")] public Ad? Ad { get; set; }
        public string? AdminId { get; set; }
        [ForeignKey("AdminId")] public ApplicationUser? Admin { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum ComplaintType
    {
        AdViolation = 0,
        UserBehavior = 1,
        TechnicalIssue = 2,
        PaymentIssue = 3,
        Other = 4
    }

    public enum ComplaintStatus
    {
        Open = 0,
        InReview = 1,
        Resolved = 2,
        Closed = 3
    }

    // ===== AUDIT LOG =====
    public class AuditLog
    {
        public int Id { get; set; }
        public string Action { get; set; } = "";       // "ApproveAd" | "RejectAd" | "BlockUser" ...
        public string EntityType { get; set; } = "";   // "Ad" | "User"
        public string EntityId { get; set; } = "";
        public string? Details { get; set; }
        public string AdminId { get; set; } = "";
        [ForeignKey("AdminId")] public ApplicationUser Admin { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // ===== NOTIFICATION =====
    public class Notification
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public bool IsRead { get; set; } = false;
        public string UserId { get; set; } = "";
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? Link { get; set; }
    }
}
