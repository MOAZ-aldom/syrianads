using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;

namespace SyrianAds.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly SyrianAds.Services.EmailService _emailService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db,
            IWebHostEnvironment env,
            SyrianAds.Services.EmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _env = env;
            _emailService = emailService;
        }

        private static string GenerateVerificationCode()
        {
            return Random.Shared.Next(100000, 999999).ToString();
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مسجل مسبقاً");
                return View(model);
            }

            var code = GenerateVerificationCode();

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.Email,
                PhoneNumber = model.PhoneNumber,
                City = model.City,
                IsEmailVerified = false,
                EmailVerificationCode = code,
                VerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15)
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "User");

                HttpContext.Session.SetString("PendingVerifyUserId", user.Id);
                HttpContext.Session.SetString("PendingVerifyEmail", user.Email!);

                try
                {
                    await _emailService.SendVerificationEmailAsync(user.Email!, user.FullName, code);
                    TempData["Info"] = $"تم إرسال رمز التحقق إلى {user.Email}. تحقق من البريد الوارد والـ Spam.";
                }
                catch (Exception)
                {
                    TempData["VerificationCode"] = code;
                    TempData["Info"] = $"تعذر إرسال الإيميل. رمز التحقق: {code}";
                }

                return RedirectToAction("VerifyEmail");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        [HttpGet]
        public IActionResult VerifyEmail()
        {
            var email = HttpContext.Session.GetString("PendingVerifyEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Register");
            ViewBag.Email = email;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(string code)
        {
            var userId = HttpContext.Session.GetString("PendingVerifyUserId");
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "انتهت الجلسة. يرجى التسجيل مجدداً";
                return RedirectToAction("Register");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Register");

            if (user.EmailVerificationCode != code || user.VerificationCodeExpiry < DateTime.UtcNow)
            {
                if (user.VerificationCodeExpiry < DateTime.UtcNow)
                    TempData["Error"] = "انتهت صلاحية الرمز. اطلب رمزاً جديداً";
                else
                    TempData["Error"] = "رمز التحقق غير صحيح";

                ViewBag.Email = user.Email;
                return View();
            }

            user.IsEmailVerified = true;
            user.EmailVerificationCode = null;
            user.VerificationCodeExpiry = null;
            await _userManager.UpdateAsync(user);

            await _signInManager.SignInAsync(user, isPersistent: false);

            HttpContext.Session.Remove("PendingVerifyUserId");
            HttpContext.Session.Remove("PendingVerifyEmail");

            TempData["Success"] = $"مرحباً {user.FullName}! تم تفعيل حسابك بنجاح";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendVerificationCode()
        {
            var userId = HttpContext.Session.GetString("PendingVerifyUserId");
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Register");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Register");

            var newCode = GenerateVerificationCode();
            user.EmailVerificationCode = newCode;
            user.VerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15);
            await _userManager.UpdateAsync(user);

            try
            {
                await _emailService.SendVerificationEmailAsync(user.Email!, user.FullName, newCode);
                TempData["Info"] = "تم إرسال رمز تحقق جديد إلى بريدك الإلكتروني";
            }
            catch (Exception)
            {
                TempData["VerificationCode"] = newCode;
                TempData["Info"] = $"تعذر إرسال الإيميل. رمز التحقق: {newCode}";
            }

            ViewBag.Email = user.Email;
            return View("VerifyEmail");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user?.IsBlocked == true)
                {
                    await _signInManager.SignOutAsync();
                    ModelState.AddModelError("", "تم حظر حسابك. يرجى التواصل مع الإدارة.");
                    return View(model);
                }

                // التعديل هنا: استثناء إيميل المدير admin@syrianads.com من فحص التفعيل
                if (user != null && !user.IsEmailVerified && user.Email != "admin@syrianads.com")
                {
                    await _signInManager.SignOutAsync();

                    var newCode = GenerateVerificationCode();
                    user.EmailVerificationCode = newCode;
                    user.VerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15);
                    await _userManager.UpdateAsync(user);

                    HttpContext.Session.SetString("PendingVerifyUserId", user.Id);
                    HttpContext.Session.SetString("PendingVerifyEmail", user.Email!);

                    try
                    {
                        await _emailService.SendVerificationEmailAsync(user.Email!, user.FullName, newCode);
                        TempData["Info"] = "يجب تفعيل بريدك الإلكتروني أولاً. تم إرسال رمز جديد.";
                    }
                    catch
                    {
                        TempData["VerificationCode"] = newCode;
                        TempData["Info"] = $"تعذر إرسال الإيميل. رمز التحقق المؤقت: {newCode}";
                    }
                    return RedirectToAction("VerifyEmail");
                }

                // رسالة ترحيب بالمستخدم عند تسجيل الدخول بنجاح
                TempData["Success"] = $"مرحباً بعودتك، {user?.FullName}!";

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                if (await _userManager.IsInRoleAsync(user!, "Admin"))
                    return RedirectToAction("Index", "Admin");

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError("", "تم قفل الحساب مؤقتاً بسبب محاولات متعددة. حاول لاحقاً.");
            else
                ModelState.AddModelError("", "البريد الإلكتروني أو كلمة المرور غير صحيحة");

            return View(model);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var ads = await _db.Ads
                .Where(a => a.UserId == user.Id && a.Status != AdStatus.Deleted)
                .Include(a => a.Images)
                .Include(a => a.Likes)
                .Include(a => a.Category)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            var vm = new UserProfileViewModel
            {
                User = user,
                UserAds = ads,
                TotalLikes = ads.Sum(a => a.Likes.Count),
                TotalViews = ads.Sum(a => a.ViewsCount)
            };
            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string fullName, string? city, IFormFile? profileImage)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            user.FullName = fullName;
            user.City = city;

            if (profileImage != null && profileImage.Length > 0)
            {
                var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(profileImage.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext) || profileImage.Length > 3 * 1024 * 1024)
                {
                    TempData["Error"] = "صورة البروفايل يجب أن تكون JPG/PNG/WebP بحجم لا يتجاوز 3 ميغابايت";
                    return RedirectToAction("Profile");
                }
                var fileName = $"{Guid.NewGuid()}{ext}";
                var dir = Path.Combine(_env.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(dir);
                using var stream = new FileStream(Path.Combine(dir, fileName), FileMode.Create);
                await profileImage.CopyToAsync(stream);
                user.ProfileImageUrl = $"/uploads/profiles/{fileName}";
            }

            await _userManager.UpdateAsync(user);
            TempData["Success"] = "تم تحديث الملف الشخصي بنجاح";
            return RedirectToAction("Profile");
        }

        public async Task<IActionResult> Seller(string id)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            var ads = await _db.Ads
                .Where(a => a.UserId == id && a.Status == AdStatus.Approved)
                .Include(a => a.Images)
                .Include(a => a.Likes)
                .Include(a => a.Category)
                .OrderByDescending(a => a.IsPromoted)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            var vm = new UserProfileViewModel
            {
                User = user,
                UserAds = ads,
                TotalLikes = ads.Sum(a => a.Likes.Count),
                TotalViews = ads.Sum(a => a.ViewsCount)
            };
            return View(vm);
        }

        [Authorize]
        public async Task<IActionResult> Notifications()
        {
            var userId = _userManager.GetUserId(User);
            var notifications = await _db.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            var unread = notifications.Where(n => !n.IsRead).ToList();
            unread.ForEach(n => n.IsRead = true);
            await _db.SaveChangesAsync();

            return View(notifications);
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword() => View();

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "كلمة المرور الجديدة وتأكيدها غير متطابقين";
                return View();
            }

            if (newPassword.Length < 6)
            {
                TempData["Error"] = "كلمة المرور يجب أن تكون 6 أحرف على الأقل";
                return View();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "تم تغيير كلمة المرور بنجاح";
                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
            {
                if (error.Code == "PasswordMismatch")
                    TempData["Error"] = "كلمة المرور الحالية غير صحيحة";
                else
                    TempData["Error"] = error.Description;
            }

            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var userId = _userManager.GetUserId(User);
            var notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (notification != null)
            {
                _db.Notifications.Remove(notification);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Notifications");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearNotifications()
        {
            var userId = _userManager.GetUserId(User);
            var notifications = await _db.Notifications
                .Where(n => n.UserId == userId)
                .ToListAsync();

            _db.Notifications.RemoveRange(notifications);
            await _db.SaveChangesAsync();

            TempData["Success"] = "تم مسح جميع الإشعارات";
            return RedirectToAction("Notifications");
        }
    }
}