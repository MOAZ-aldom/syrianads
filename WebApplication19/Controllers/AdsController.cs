using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;

namespace SyrianAds.Controllers
{
    public class AdsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<AdsController> _logger;

        public AdsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env, ILogger<AdsController> logger)
        {
            _db = db;
            _userManager = userManager;
            _env = env;
            _logger = logger;
        }

        // GET: Ad Details
        public async Task<IActionResult> Details(int id)
        {
            var ad = await _db.Ads
                .Include(a => a.Images)
                .Include(a => a.Category).ThenInclude(c => c.ParentCategory)
                .Include(a => a.Likes)
                .Include(a => a.User)
                .Include(a => a.Attributes)
                .FirstOrDefaultAsync(a => a.Id == id && a.Status == AdStatus.Approved);

            if (ad == null) return NotFound();

            // Increment views
            ad.ViewsCount++;
            await _db.SaveChangesAsync();

            // Related ads
            var relatedAds = await _db.Ads
                .Where(a => a.CategoryId == ad.CategoryId && a.Id != id && a.Status == AdStatus.Approved)
                .Include(a => a.Images)
                .Include(a => a.Likes)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedAds = relatedAds;

            // Check if current user liked
            var sessionId = HttpContext.Session.GetString("SessionId") ?? Guid.NewGuid().ToString();
            HttpContext.Session.SetString("SessionId", sessionId);
            var userId = _userManager.GetUserId(User);
            ViewBag.UserLiked = await _db.AdLikes.AnyAsync(l =>
                l.AdId == id && (l.SessionId == sessionId || (userId != null && l.UserId == userId)));

            // API support — return JSON when requested by mobile/JS clients
            if (Request.Headers.Accept.ToString().Contains("application/json"))
            {
                return Json(new
                {
                    id       = ad.Id,
                    title    = ad.Title,
                    price    = ad.Price,
                    city     = ad.City,
                    category = ad.Category?.NameAr,
                    views    = ad.ViewsCount,
                    likes    = ad.Likes.Count,
                    images   = ad.Images.Select(i => i.ImageUrl)
                });
            }

            return View(ad);
        }

        // POST: Like
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("like")]
        public async Task<IActionResult> Like(int id)
        {
            var userId = _userManager.GetUserId(User);
            AdLike? existing;

            if (userId != null)
            {
                // مستخدم مسجل: نتحقق فقط بـ UserId (مستقل عن الـ Session)
                existing = await _db.AdLikes.FirstOrDefaultAsync(l =>
                    l.AdId == id && l.UserId == userId);
            }
            else
            {
                // زائر: نتحقق بـ SessionId فقط
                var sessionId = HttpContext.Session.GetString("SessionId") ?? Guid.NewGuid().ToString();
                HttpContext.Session.SetString("SessionId", sessionId);
                existing = await _db.AdLikes.FirstOrDefaultAsync(l =>
                    l.AdId == id && l.SessionId == sessionId);
            }

            bool liked;
            if (existing != null)
            {
                _db.AdLikes.Remove(existing);
                liked = false;
            }
            else
            {
                var sessionId2 = userId == null
                    ? (HttpContext.Session.GetString("SessionId") ?? Guid.NewGuid().ToString())
                    : null;
                _db.AdLikes.Add(new AdLike
                {
                    AdId = id,
                    UserId = userId,
                    SessionId = sessionId2
                });
                liked = true;
            }

            await _db.SaveChangesAsync();
            var count = await _db.AdLikes.CountAsync(l => l.AdId == id);
            var ad = await _db.Ads.FindAsync(id);
            double pct = ad?.ViewsCount > 0 ? Math.Round((double)count / ad.ViewsCount * 100, 1) : 0;

            return Json(new { liked, count, percentage = pct });
        }

        // GET: Create Ad
        [Authorize]
        public async Task<IActionResult> Create()
        {
            var categories = await _db.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories.Select(c => new
                {
                    c.Id,
                    Name = c.ParentCategoryId == null ? c.NameAr : $"-- {c.NameAr}"
                }), "Id", "Name");

            return View(new CreateAdViewModel());
        }

        // POST: Create Ad
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("create_ad")]
        public async Task<IActionResult> Create(CreateAdViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var ad = new Ad
            {
                Title = model.Title,
                Description = model.Description,
                Price = model.Price,
                PriceCurrency = model.PriceCurrency,
                City = model.City,
                District = model.District,
                PhoneNumber = model.PhoneNumber,
                CategoryId = model.CategoryId,
                UserId = user.Id,
                Status = AdStatus.Pending,
                PendingReason = AdPendingReason.New,
                // الإعلان يُحذف تلقائياً بعد شهر من الموافقة
                ExpiresAt = null // سيُضبط عند موافقة الأدمن
            };

            // Handle attributes
            for (int i = 0; i < model.AttributeKeys.Count && i < model.AttributeValues.Count; i++)
            {
                if (!string.IsNullOrEmpty(model.AttributeKeys[i]))
                    ad.Attributes.Add(new AdAttribute { Key = model.AttributeKeys[i], Value = model.AttributeValues[i], KeyAr = model.AttributeKeys[i] });
            }

            _db.Ads.Add(ad);
            await _db.SaveChangesAsync();
            _logger.LogInformation("New ad created. AdId={AdId}, Title={Title}, UserId={UserId}",
                ad.Id, ad.Title, _userManager.GetUserId(User));

            // Handle images
            if (model.Images != null && model.Images.Any())
            {
                var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                const long maxSize = 5 * 1024 * 1024; // 5 MB
                bool first = true;
                foreach (var img in model.Images.Take(5))
                {
                    if (img.Length == 0) continue;
                    var ext = Path.GetExtension(img.FileName).ToLowerInvariant();
                    if (!allowedExt.Contains(ext) || img.Length > maxSize)
                    {
                        ModelState.AddModelError("Images", "يُقبل فقط JPG / PNG / WebP بحجم لا يتجاوز 5 ميغابايت");
                        await LoadCategoriesAsync();
                        return View(model);
                    }
                    if (img.Length > 0)
                    {
                        var fileName = $"{Guid.NewGuid()}{ext}";
                        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "ads");
                        Directory.CreateDirectory(uploadsDir);
                        var filePath = Path.Combine(uploadsDir, fileName);
                        using var stream = new FileStream(filePath, FileMode.Create);
                        await img.CopyToAsync(stream);

                        _db.AdImages.Add(new AdImage { AdId = ad.Id, ImageUrl = $"/uploads/ads/{fileName}", IsMain = first });
                        first = false;
                    }
                }
                await _db.SaveChangesAsync();
            }

            // Notify admin
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins)
            {
                _db.Notifications.Add(new Notification
                {
                    Title = "إعلان جديد بانتظار المراجعة",
                    Message = $"إعلان جديد: {ad.Title} بانتظار موافقتك",
                    UserId = admin.Id,
                    Link = $"/Admin/ReviewAd/{ad.Id}"
                });
            }
            await _db.SaveChangesAsync();

            TempData["Success"] = "تم إرسال إعلانك بنجاح، سيتم مراجعته من قبل الإدارة قريباً";
            return RedirectToAction("MyAds");
        }

        // GET: My Ads
        [Authorize]
        public async Task<IActionResult> MyAds()
        {
            var userId = _userManager.GetUserId(User);
            var ads = await _db.Ads
                .Where(a => a.UserId == userId && a.Status != AdStatus.Deleted)
                .Include(a => a.Images)
                .Include(a => a.Likes)
                .Include(a => a.Category)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
            return View(ads);
        }

        // POST: Delete Ad (User) — مسموح فقط إذا كان الإعلان لسه بانتظار المراجعة (لم يُعتمد بعد)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
            if (ad == null) return NotFound();

            // بعد أن يوافق الأدمن على الإعلان (أو يرفضه/ينتهي/يُحظر) لا يحق للمستخدم حذفه نهائياً
            // يمكنه فقط تعديله، أو إعادة نشره إذا انتهت صلاحيته
            if (ad.Status != AdStatus.Pending)
            {
                TempData["Error"] = "لا يمكن حذف الإعلان بعد إرساله للمراجعة. يمكنك تعديله، أو إعادة نشره إذا كان منتهي الصلاحية.";
                return RedirectToAction("MyAds");
            }

            ad.Status = AdStatus.Deleted;
            await _db.SaveChangesAsync();
            _logger.LogInformation("Ad deleted by user. AdId={AdId}, UserId={UserId}", ad.Id, _userManager.GetUserId(User));
            TempData["Success"] = "تم حذف الإعلان بنجاح";
            return RedirectToAction("MyAds");
        }

        // POST: Admin Block Ad — لا يوجد حذف فعلي من قبل الإدارة، فقط حظر، ويبقى الإعلان مخزناً بقاعدة البيانات
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminBlock(int id)
        {
            var ad = await _db.Ads.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null) return NotFound();
            ad.Status = AdStatus.Blocked;
            _db.Notifications.Add(new Notification
            {
                Title = "تم حظر إعلانك من قبل الإدارة",
                Message = $"تم حظر إعلانك '{ad.Title}' من قبل إدارة الموقع",
                UserId = ad.UserId
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "تم حظر الإعلان";
            return RedirectToAction("AllAds", "Admin");
        }

        // POST: Republish — إعادة نشر إعلان منتهي الصلاحية (يحتاج موافقة الأدمن من جديد)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Republish(int id)
        {
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
            if (ad == null) return NotFound();

            if (ad.Status != AdStatus.Expired)
            {
                TempData["Error"] = "يمكن إعادة نشر الإعلانات المنتهية الصلاحية فقط";
                return RedirectToAction("MyAds");
            }

            ad.Status = AdStatus.Pending;
            ad.PendingReason = AdPendingReason.Republished;
            ad.UpdatedAt = DateTime.UtcNow;
            ad.ExpiresAt = null;

            var user = await _userManager.GetUserAsync(User);
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins)
            {
                _db.Notifications.Add(new Notification
                {
                    Title = "طلب إعادة نشر إعلان منتهي الصلاحية",
                    Message = $"طلب {user?.FullName} إعادة نشر الإعلان: {ad.Title}",
                    UserId = admin.Id,
                    Link = $"/Admin/ReviewAd/{ad.Id}"
                });
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "تم إرسال طلب إعادة النشر، بانتظار موافقة الإدارة";
            return RedirectToAction("MyAds");
        }

        // GET: Edit Ad
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads
                .Include(a => a.Images)
                .Include(a => a.Attributes)
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
            if (ad == null) return NotFound();
            await LoadCategoriesAsync();
            var model = new EditAdViewModel
            {
                Id = ad.Id,
                Title = ad.Title,
                Description = ad.Description,
                Price = ad.Price,
                PriceCurrency = ad.PriceCurrency ?? "SYP",
                City = ad.City ?? "",
                District = ad.District,
                PhoneNumber = ad.PhoneNumber,
                CategoryId = ad.CategoryId,
                ExistingImages = ad.Images?.ToList() ?? new(),
                AttributeKeys = ad.Attributes?.Select(a => a.KeyAr).ToList() ?? new(),
                AttributeValues = ad.Attributes?.Select(a => a.Value).ToList() ?? new()
            };
            return View(model);
        }

        // POST: Edit Ad
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditAdViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                model.ExistingImages = await _db.AdImages.Where(i => i.AdId == model.Id).ToListAsync();
                return View(model);
            }
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads
                .Include(a => a.Images)
                .Include(a => a.Attributes)
                .FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == userId);
            if (ad == null) return NotFound();

            ad.Title = model.Title;
            ad.Description = model.Description;
            ad.Price = model.Price;
            ad.PriceCurrency = model.PriceCurrency;
            ad.City = model.City;
            ad.District = model.District;
            ad.PhoneNumber = model.PhoneNumber;
            ad.CategoryId = model.CategoryId;
            ad.UpdatedAt = DateTime.UtcNow;

            if (ad.Status == AdStatus.Approved)
            {
                ad.Status = AdStatus.Pending;
                ad.PendingReason = AdPendingReason.Edited;
                TempData["Info"] = "تم حفظ التعديلات وسيتم إعادة مراجعة الإعلان من قبل الإدارة";
            }
            else
            {
                TempData["Success"] = "تم حفظ التعديلات بنجاح";
            }

            if (model.DeleteImageIds?.Any() == true)
            {
                var toDelete = await _db.AdImages
                    .Where(i => model.DeleteImageIds.Contains(i.Id) && i.AdId == ad.Id).ToListAsync();
                _db.AdImages.RemoveRange(toDelete);
            }

            var oldAttrs = await _db.AdAttributes.Where(a => a.AdId == ad.Id).ToListAsync();
            _db.AdAttributes.RemoveRange(oldAttrs);
            for (int i = 0; i < model.AttributeKeys.Count && i < model.AttributeValues.Count; i++)
            {
                if (!string.IsNullOrEmpty(model.AttributeKeys[i]))
                    _db.AdAttributes.Add(new AdAttribute { AdId = ad.Id, Key = model.AttributeKeys[i], KeyAr = model.AttributeKeys[i], Value = model.AttributeValues[i] });
            }

            if (model.NewImages != null && model.NewImages.Any())
            {
                var allowedExtEdit = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                const long maxSizeEdit = 5 * 1024 * 1024;
                var currentCount = await _db.AdImages.CountAsync(i => i.AdId == ad.Id);
                foreach (var img in model.NewImages.Take(5 - currentCount))
                {
                    if (img.Length == 0) continue;
                    var extEdit = Path.GetExtension(img.FileName).ToLowerInvariant();
                    if (!allowedExtEdit.Contains(extEdit) || img.Length > maxSizeEdit)
                    {
                        ModelState.AddModelError("NewImages", "يُقبل فقط JPG / PNG / WebP بحجم لا يتجاوز 5 ميغابايت");
                        await LoadCategoriesAsync();
                        model.ExistingImages = await _db.AdImages.Where(i => i.AdId == model.Id).ToListAsync();
                        return View(model);
                    }
                    if (img.Length > 0)
                    {
                        var fileName = $"{Guid.NewGuid()}{extEdit}";
                        var dir = Path.Combine(_env.WebRootPath, "uploads", "ads");
                        Directory.CreateDirectory(dir);
                        using var stream = new FileStream(Path.Combine(dir, fileName), FileMode.Create);
                        await img.CopyToAsync(stream);
                        _db.AdImages.Add(new AdImage { AdId = ad.Id, ImageUrl = $"/uploads/ads/{fileName}", IsMain = currentCount == 0 });
                        currentCount++;
                    }
                }
            }

            if (ad.Status == AdStatus.Pending)
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                foreach (var admin in admins)
                    _db.Notifications.Add(new Notification { Title = "إعلان معدّل بانتظار المراجعة", Message = $"تم تعديل الإعلان: {ad.Title}", UserId = admin.Id, Link = $"/Admin/ReviewAd/{ad.Id}" });
            }

            await _db.SaveChangesAsync();
            return RedirectToAction("MyAds");
        }

        // GET: Promote
        [Authorize]
        public async Task<IActionResult> Promote(int id)
        {
            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId && a.Status == AdStatus.Approved);
            if (ad == null) return NotFound();
            return View(new PromoteAdViewModel { AdId = id, AdTitle = ad.Title });
        }

        // POST: Promote - محاكاة دفع حقيقية عبر جدول "البنك" (BankCards)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Promote(PromoteAdViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);
            var ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == model.AdId && a.UserId == userId);
            if (ad == null) return NotFound();

            // تنظيف رقم البطاقة من الفراغات (يُرسل بصيغة "0000 0000 0000 0000")
            var cleanCardNumber = (model.CardNumber ?? "").Replace(" ", "").Trim();

            // البحث عن البطاقة في جدول البنك (محاكاة بنك حقيقي)
            var bankCard = await _db.BankCards.FirstOrDefaultAsync(c => c.CardNumber == cleanCardNumber);

            if (bankCard == null)
            {
                ModelState.AddModelError("CardNumber", "رقم البطاقة غير مسجل لدى البنك");
                return View(model);
            }

            // التحقق من تطابق باقي بيانات البطاقة (الاسم، تاريخ الانتهاء، CVV)
            bool dataMatches =
                string.Equals(bankCard.CardHolder.Trim(), (model.CardHolder ?? "").Trim(), StringComparison.OrdinalIgnoreCase)
                && bankCard.ExpiryDate.Trim() == (model.ExpiryDate ?? "").Trim()
                && bankCard.CVV.Trim() == (model.CVV ?? "").Trim();

            if (!dataMatches)
            {
                ModelState.AddModelError(string.Empty, "بيانات البطاقة (الاسم / تاريخ الانتهاء / CVV) غير متطابقة مع سجلات البنك");
                return View(model);
            }

            // محاكاة معالجة طلب الدفع لدى البنك
            await Task.Delay(500);

            // التحقق من كفاية الرصيد قبل الخصم
            if (bankCard.Balance < model.Amount)
            {
                // نسجل المعاملة كفاشلة لأغراض السجل والإحصائيات، بدون خصم أي رصيد
                _db.PaymentTransactions.Add(new PaymentTransaction
                {
                    UserId = userId!,
                    AdId = model.AdId,
                    Amount = model.Amount,
                    PromotionDays = model.Days,
                    Status = PaymentStatus.Failed,
                    CardNumber = "****" + cleanCardNumber[^4..],
                    CardHolder = model.CardHolder
                });
                await _db.SaveChangesAsync();

                ModelState.AddModelError(string.Empty, $"لا يوجد رصيد كافٍ في الحساب. الرصيد الحالي: {bankCard.Balance:N2} {bankCard.Currency}");
                return View(model);
            }

            // خصم المبلغ من رصيد البطاقة (تماماً كما يفعل بنك حقيقي)
            bankCard.Balance -= model.Amount;

            var transaction = new PaymentTransaction
            {
                UserId = userId!,
                AdId = model.AdId,
                Amount = model.Amount,
                PromotionDays = model.Days,
                Status = PaymentStatus.Success,
                CardNumber = "****" + cleanCardNumber[^4..],
                CardHolder = model.CardHolder
            };
            _db.PaymentTransactions.Add(transaction);

            // تمديد الترويج من نهاية المدة الحالية لو كان مروَّجاً، وإلا من الآن
            var promotionStart = (ad.IsPromoted && ad.PromotedUntil > DateTime.UtcNow)
                ? ad.PromotedUntil.Value
                : DateTime.UtcNow;
            ad.IsPromoted = true;
            ad.PromotedUntil = promotionStart.AddDays(model.Days);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"تم تفعيل ترويج الإعلان لمدة {model.Days} أيام بنجاح! الرصيد المتبقي في البطاقة: {bankCard.Balance:N2} {bankCard.Currency}";
            return RedirectToAction("MyAds");
        }

        private async Task LoadCategoriesAsync()
        {
            var categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync();
            ViewBag.Categories = new SelectList(categories.Select(c => new { c.Id, Name = c.ParentCategoryId == null ? c.NameAr : $"-- {c.NameAr}" }), "Id", "Name");
        }
    }
}
