using System.ComponentModel.DataAnnotations;
using SyrianAds.Models;

namespace SyrianAds.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [MinLength(3, ErrorMessage = "الاسم يجب أن يكون 3 أحرف على الأقل")]
        [MaxLength(80, ErrorMessage = "الاسم يجب أن لا يتجاوز 80 حرفاً")]
        [RegularExpression(@"^[؀-ۿa-zA-Z\s\-]+$", ErrorMessage = "الاسم يجب أن يحتوي على حروف عربية أو إنجليزية فقط")]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
        [MaxLength(150, ErrorMessage = "البريد الإلكتروني طويل جداً")]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [RegularExpression(@"^\+\d{7,15}$", ErrorMessage = "رقم الهاتف غير صحيح")]
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; } = "";

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [MinLength(6, ErrorMessage = "كلمة المرور يجب أن تكون 6 أحرف على الأقل")]
        [MaxLength(100, ErrorMessage = "كلمة المرور طويلة جداً")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; } = "";

        [Compare("Password", ErrorMessage = "كلمات المرور غير متطابقة")]
        [DataType(DataType.Password)]
        [Display(Name = "تأكيد كلمة المرور")]
        public string ConfirmPassword { get; set; } = "";

        [Display(Name = "المدينة")]
        public string? City { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; } = "";

        [Display(Name = "تذكرني")]
        public bool RememberMe { get; set; }
    }

    public class CreateAdViewModel
    {
        [Required(ErrorMessage = "عنوان الإعلان مطلوب")]
        [MinLength(5, ErrorMessage = "العنوان يجب أن يكون 5 أحرف على الأقل")]
        [MaxLength(100, ErrorMessage = "العنوان يجب أن لا يتجاوز 100 حرف")]
        [Display(Name = "عنوان الإعلان")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "وصف الإعلان مطلوب")]
        [MinLength(20, ErrorMessage = "الوصف يجب أن يكون 20 حرفاً على الأقل")]
        [MaxLength(3000, ErrorMessage = "الوصف يجب أن لا يتجاوز 3000 حرف")]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "السعر مطلوب")]
        [Range(0, 999999999, ErrorMessage = "السعر يجب أن يكون قيمة موجبة")]
        [Display(Name = "السعر")]
        public decimal? Price { get; set; }

        [Display(Name = "العملة")]
        public string PriceCurrency { get; set; } = "SYP";

        [Required(ErrorMessage = "المدينة مطلوبة")]
        [Display(Name = "المدينة")]
        public string City { get; set; } = "";

        [MaxLength(100, ErrorMessage = "اسم الحي طويل جداً")]
        [Display(Name = "الحي / المنطقة")]
        public string? District { get; set; }

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [RegularExpression(@"^\+\d{7,15}$", ErrorMessage = "رقم الهاتف غير صحيح")]
        [Display(Name = "رقم التواصل")]
        public string PhoneNumber { get; set; } = "";

        [Required(ErrorMessage = "التصنيف مطلوب")]
        [Range(1, int.MaxValue, ErrorMessage = "يجب اختيار تصنيف")]
        [Display(Name = "التصنيف")]
        public int CategoryId { get; set; }

        public List<IFormFile>? Images { get; set; }
        public List<string> AttributeKeys { get; set; } = new();
        public List<string> AttributeValues { get; set; } = new();
    }

    public class AdSearchViewModel
    {
        public string? Query { get; set; }
        public int? CategoryId { get; set; }
        public string? City { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? SortBy { get; set; } = "newest";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public List<Ad> Results { get; set; } = new();
        public int TotalCount { get; set; }
        public List<Category> Categories { get; set; } = new();
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public class PromoteAdViewModel
    {
        public int AdId { get; set; }
        public string AdTitle { get; set; } = "";
        public int Days { get; set; } = 7;
        public decimal Amount => Days switch { 7 => 2.0m, 15 => 3.5m, 30 => 6.0m, _ => 2.0m };

        // Mock payment fields
        [Required(ErrorMessage = "رقم البطاقة مطلوب")]
        [Display(Name = "رقم البطاقة")]
        public string CardNumber { get; set; } = "";

        [Required(ErrorMessage = "اسم حامل البطاقة مطلوب")]
        [Display(Name = "اسم حامل البطاقة")]
        public string CardHolder { get; set; } = "";

        [Required(ErrorMessage = "تاريخ الانتهاء مطلوب")]
        [Display(Name = "تاريخ الانتهاء")]
        public string ExpiryDate { get; set; } = "";

        [Required(ErrorMessage = "CVV مطلوب")]
        [Display(Name = "CVV")]
        public string CVV { get; set; } = "";
    }

    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalAds { get; set; }
        public int PendingAds { get; set; }
        public int ApprovedAds { get; set; }
        public int TotalPromotions { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<Ad> RecentPendingAds { get; set; } = new();
        public List<ApplicationUser> RecentUsers { get; set; } = new();
    }

    public class UserProfileViewModel
    {
        public ApplicationUser User { get; set; } = null!;
        public List<Ad> UserAds { get; set; } = new();
        public int TotalLikes { get; set; }
        public int TotalViews { get; set; }
    }

    public class CreateComplaintViewModel
    {
        [Required(ErrorMessage = "عنوان الشكوى مطلوب")]
        [MaxLength(150)]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "تفاصيل الشكوى مطلوبة")]
        [MinLength(20, ErrorMessage = "يرجى كتابة 20 حرفاً على الأقل")]
        [MaxLength(2000)]
        public string Message { get; set; } = "";

        public SyrianAds.Models.ComplaintType Type { get; set; } = SyrianAds.Models.ComplaintType.Other;
        public int? AdId { get; set; }
    }

    public class EditAdViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "عنوان الإعلان مطلوب")]
        [MinLength(5, ErrorMessage = "العنوان يجب أن يكون 5 أحرف على الأقل")]
        [MaxLength(100, ErrorMessage = "العنوان يجب أن لا يتجاوز 100 حرف")]
        [Display(Name = "عنوان الإعلان")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "وصف الإعلان مطلوب")]
        [MinLength(20, ErrorMessage = "الوصف يجب أن يكون 20 حرفاً على الأقل")]
        [MaxLength(3000, ErrorMessage = "الوصف يجب أن لا يتجاوز 3000 حرف")]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = "";

        [Range(0, 999999999, ErrorMessage = "السعر يجب أن يكون قيمة موجبة")]
        [Display(Name = "السعر")]
        public decimal? Price { get; set; }

        [Display(Name = "العملة")]
        public string PriceCurrency { get; set; } = "SYP";

        [Required(ErrorMessage = "المدينة مطلوبة")]
        [Display(Name = "المدينة")]
        public string City { get; set; } = "";

        [MaxLength(100, ErrorMessage = "اسم الحي طويل جداً")]
        [Display(Name = "الحي / المنطقة")]
        public string? District { get; set; }

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [RegularExpression(@"^\+\d{7,15}$", ErrorMessage = "رقم الهاتف غير صحيح")]
        [Display(Name = "رقم التواصل")]
        public string PhoneNumber { get; set; } = "";

        [Required(ErrorMessage = "التصنيف مطلوب")]
        [Range(1, int.MaxValue, ErrorMessage = "يجب اختيار تصنيف")]
        [Display(Name = "التصنيف")]
        public int CategoryId { get; set; }

        public List<IFormFile>? NewImages { get; set; }
        public List<string> AttributeKeys { get; set; } = new();
        public List<string> AttributeValues { get; set; } = new();
        public List<AdImage> ExistingImages { get; set; } = new();
        public List<int> DeleteImageIds { get; set; } = new();
    }
}
