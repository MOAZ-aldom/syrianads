using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;
using System.Text.Json;

namespace SyrianAds.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminController> _logger;
        private readonly SyrianAds.Services.EmailService _emailService;
        private const string SuperAdminEmail = "admin@syrianads.com";

        public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
            ILogger<AdminController> logger, SyrianAds.Services.EmailService emailService)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
            _emailService = emailService;
        }

        // ============================================================
        // Helper: جلب صلاحيات المستخدم الحالي
        // ============================================================
        private async Task<AdminPermissions> GetCurrentPermissions()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return new AdminPermissions();

            // المدير الرئيسي له كل الصلاحيات دائماً
            if (user.Email == SuperAdminEmail)
                return new AdminPermissions
                {
                    CanApproveAds        = true,
                    CanDeleteAds         = true,
                    CanManageUsers       = true,
                    CanViewStatistics    = true,
                    CanBlockUsers        = true,
                    CanManageComplaints  = true
                };

            // باقي المديرين: نقرأ صلاحياتهم المخزنة
            if (string.IsNullOrEmpty(user.AdminPermissionsJson))
                return new AdminPermissions();

            return JsonSerializer.Deserialize<AdminPermissions>(user.AdminPermissionsJson)
                   ?? new AdminPermissions();
        }

        // إرجاع صفحة "ممنوع الوصول" مع رسالة واضحة
        private IActionResult AccessDenied(string permission)
        {
            TempData["Error"] = $"ليس لديك صلاحية: {permission}";
            return RedirectToAction("Index");
        }

        // Populate sidebar data for every admin page
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ViewBag.OpenComplaintsCount = await _db.Complaints
                .CountAsync(c => c.Status == ComplaintStatus.Open);
            ViewBag.Permissions = await GetCurrentPermissions();
            await next();
        }

        // ============================================================
        // DASHBOARD
        // ============================================================
        public async Task<IActionResult> Index()
        {
            var perms = await GetCurrentPermissions();
            ViewBag.Permissions = perms;

            var vm = new AdminDashboardViewModel
            {
                TotalUsers    = await _db.Users.CountAsync(),
                TotalAds      = await _db.Ads.CountAsync(a => a.Status != AdStatus.Deleted),
                PendingAds    = await _db.Ads.CountAsync(a => a.Status == AdStatus.Pending),
                ApprovedAds   = await _db.Ads.CountAsync(a => a.Status == AdStatus.Approved),
                TotalPromotions = await _db.PaymentTransactions.CountAsync(p => p.Status == PaymentStatus.Success),
                TotalRevenue  = await _db.PaymentTransactions
                                    .Where(p => p.Status == PaymentStatus.Success)
                                    .SumAsync(p => p.Amount),
                RecentPendingAds = perms.CanApproveAds
                    ? await _db.Ads
                        .Where(a => a.Status == AdStatus.Pending)
                        .Include(a => a.User).Include(a => a.Category).Include(a => a.Images)
                        .OrderByDescending(a => a.CreatedAt).Take(10).ToListAsync()
                    : new List<Ad>(),
                RecentUsers = await _db.Users
                    .OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync()
            };
            return View(vm);
        }

        // ============================================================
        // PENDING ADS — يتطلب CanApproveAds
        // ============================================================
        public async Task<IActionResult> PendingAds()
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanApproveAds) return AccessDenied("مراجعة الإعلانات");

            var ads = await _db.Ads
                .Where(a => a.Status == AdStatus.Pending)
                .Include(a => a.User).Include(a => a.Category).Include(a => a.Images)
                .OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View(ads);
        }

        public async Task<IActionResult> ReviewAd(int id)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanApproveAds) return AccessDenied("مراجعة الإعلانات");

            var ad = await _db.Ads
                .Include(a => a.User)
                .Include(a => a.Category).ThenInclude(c => c.ParentCategory)
                .Include(a => a.Images).Include(a => a.Attributes)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null) return NotFound();
            return View(ad);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAd(int id)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanApproveAds) return AccessDenied("قبول الإعلانات");

            var ad = await _db.Ads.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null) return NotFound();

            ad.Status    = AdStatus.Approved;
            ad.ExpiresAt = DateTime.UtcNow.AddDays(30);

            var adminNotifs = await _db.Notifications
                .Where(n => n.Link == $"/Admin/ReviewAd/{ad.Id}").ToListAsync();
            _db.Notifications.RemoveRange(adminNotifs);

            _db.Notifications.Add(new Notification
            {
                Title   = "تم قبول إعلانك ✓",
                Message = $"تم قبول إعلانك \'{ad.Title}\' ونشره. سيظل منشوراً لمدة 30 يوماً.",
                UserId  = ad.UserId,
                Link    = $"/Ads/Details/{ad.Id}"
            });

            _db.AuditLogs.Add(new AuditLog
            {
                Action = "ApproveAd", EntityType = "Ad", EntityId = ad.Id.ToString(),
                Details = ad.Title, AdminId = _userManager.GetUserId(User)!
            });

            await _db.SaveChangesAsync();
            _logger.LogInformation("Ad approved. AdId={AdId}, Title={Title}, AdminId={AdminId}",
                ad.Id, ad.Title, _userManager.GetUserId(User));
            TempData["Success"] = "تم قبول الإعلان ونشره";
            return RedirectToAction("PendingAds");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAd(int id, string reason)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanApproveAds) return AccessDenied("رفض الإعلانات");

            var ad = await _db.Ads.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id);
            if (ad == null) return NotFound();

            ad.Status = AdStatus.Rejected;
            ad.RejectionReason = reason;

            var adminNotifs = await _db.Notifications
                .Where(n => n.Link == $"/Admin/ReviewAd/{ad.Id}").ToListAsync();
            _db.Notifications.RemoveRange(adminNotifs);

            _db.Notifications.Add(new Notification
            {
                Title   = "تم رفض إعلانك ✗",
                Message = $"تم رفض إعلانك \'{ad.Title}\'. السبب: {reason}",
                UserId  = ad.UserId
            });

            _db.AuditLogs.Add(new AuditLog
            {
                Action = "RejectAd", EntityType = "Ad", EntityId = ad.Id.ToString(),
                Details = $"{ad.Title} — السبب: {reason}", AdminId = _userManager.GetUserId(User)!
            });

            await _db.SaveChangesAsync();
            _logger.LogInformation("Ad rejected. AdId={AdId}, Reason={Reason}, AdminId={AdminId}",
                ad.Id, reason, _userManager.GetUserId(User));
            TempData["Info"] = "تم رفض الإعلان";
            return RedirectToAction("PendingAds");
        }

        // ============================================================
        // ALL ADS — يتطلب CanApproveAds أو CanDeleteAds
        // ============================================================
        public async Task<IActionResult> AllAds(string? status, string? search)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanApproveAds && !perms.CanDeleteAds)
                return AccessDenied("عرض الإعلانات");

            ViewBag.Permissions = perms;

            var query = _db.Ads
                .Include(a => a.User).Include(a => a.Category)
                .Include(a => a.Images).Include(a => a.Likes)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(a => a.Title.Contains(search));
            if (Enum.TryParse<AdStatus>(status, out var s))
                query = query.Where(a => a.Status == s);

            var ads = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View(ads);
        }

        // ============================================================
        // USERS — يتطلب CanManageUsers
        // ============================================================
        public async Task<IActionResult> Users(string? search)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanManageUsers) return AccessDenied("إدارة المستخدمين");

            var query = _db.Users.AsQueryable();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(u => u.FullName.Contains(search) || u.Email!.Contains(search));
            var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();

            var userRoles = new Dictionary<string, IList<string>>();
            foreach (var user in users)
                userRoles[user.Id] = await _userManager.GetRolesAsync(user);

            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.UserRoles = userRoles;
            ViewBag.Permissions = perms;
            ViewBag.IsSuperAdmin = (currentUser?.Email == SuperAdminEmail);
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockUser(string id)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanBlockUsers) return AccessDenied("حظر المستخدمين");

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Email == SuperAdminEmail)
            {
                TempData["Error"] = "لا يمكن حظر المدير الرئيسي";
                return RedirectToAction("Users");
            }
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] = "لا يمكن حظر مدير. قم بسحب صلاحياته أولاً";
                return RedirectToAction("Users");
            }

            user.IsBlocked = !user.IsBlocked;
            await _userManager.UpdateAsync(user);

            if (user.IsBlocked)
            {
                // تحديث Security Stamp لإلغاء جلسة المستخدم المحظور فوراً (خلال دقيقة)
                await _userManager.UpdateSecurityStampAsync(user);
                // إشعار للمستخدم المحظور
                _db.Notifications.Add(new Notification
                {
                    Title   = "⛔ تم حظر حسابك",
                    Message = "تم حظر حسابك من قِبل الإدارة. إذا كنت تعتقد أن هذا خطأ، تواصل معنا.",
                    UserId  = user.Id,
                    Link    = null
                });
                await _db.SaveChangesAsync();
            }

            _db.AuditLogs.Add(new AuditLog
            {
                Action = user.IsBlocked ? "BlockUser" : "UnblockUser",
                EntityType = "User", EntityId = user.Id,
                Details = user.FullName, AdminId = _userManager.GetUserId(User)!
            });
            await _db.SaveChangesAsync();

            _logger.LogInformation("User block toggled. TargetUserId={UserId}, IsBlocked={IsBlocked}, AdminId={AdminId}",
                user.Id, user.IsBlocked, _userManager.GetUserId(User));
            TempData["Success"] = user.IsBlocked ? "تم حظر المستخدم" : "تم رفع الحظر عن المستخدم";
            return RedirectToAction("Users");
        }

        // ============================================================
        // ملاحظة: تمت إزالة ميزة "حذف الحساب نهائياً" بناءً على متطلبات المشروع
        // لمنع فكرة الحذف الفعلي للمستخدمين — الأداة الوحيدة المتاحة الآن للإدارة
        // هي حظر الحساب (BlockUser) والذي يحافظ على بيانات المستخدم وإعلاناته
        // مخزّنة بقاعدة البيانات، فقط بدون السماح له بالدخول أو نشر إعلانات جديدة
        // ============================================================

        // ============================================================
        // STATISTICS — يتطلب CanViewStatistics
        // ============================================================
        public async Task<IActionResult> Statistics()
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanViewStatistics) return AccessDenied("عرض الإحصائيات");

            var adsPerCategory = await _db.Ads
                .Where(a => a.Status == AdStatus.Approved)
                .GroupBy(a => a.Category.NameAr)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .ToListAsync();

            var revenueByMonth = await _db.PaymentTransactions
                .Where(p => p.Status == PaymentStatus.Success)
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
                .Select(g => new { Month = $"{g.Key.Month}/{g.Key.Year}", Revenue = g.Sum(p => p.Amount) })
                .ToListAsync();

            ViewBag.AdsPerCategory = adsPerCategory;
            ViewBag.RevenueByMonth = revenueByMonth;
            return View();
        }

        // ============================================================
        // NOTIFICATIONS (للأدمن نفسه - بدون قيود)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var adminId = _userManager.GetUserId(User);
            var notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == adminId);
            if (notification != null)
            {
                _db.Notifications.Remove(notification);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearNotifications()
        {
            var adminId = _userManager.GetUserId(User);
            var notifications = await _db.Notifications.Where(n => n.UserId == adminId).ToListAsync();
            _db.Notifications.RemoveRange(notifications);
            await _db.SaveChangesAsync();
            TempData["Success"] = "تم مسح جميع الإشعارات";
            return RedirectToAction("Index");
        }

        // ============================================================
        // PERMISSIONS MANAGEMENT — للمدير الرئيسي فقط
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> EditPermissions(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Email != SuperAdminEmail)
            {
                TempData["Error"] = "فقط المدير الرئيسي يمكنه إدارة الصلاحيات";
                return RedirectToAction("Users");
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null || !await _userManager.IsInRoleAsync(user, "Admin"))
                return NotFound();

            var perms = string.IsNullOrEmpty(user.AdminPermissionsJson)
                ? new AdminPermissions()
                : JsonSerializer.Deserialize<AdminPermissions>(user.AdminPermissionsJson)
                  ?? new AdminPermissions();

            ViewBag.TargetUser = user;
            return View(perms);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("EditPermissions")]
        public async Task<IActionResult> EditPermissionsPost(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Email != SuperAdminEmail)
            {
                TempData["Error"] = "فقط المدير الرئيسي يمكنه إدارة الصلاحيات";
                return RedirectToAction("Users");
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // قراءة الصلاحيات يدوياً من الـ Form
            // الـ hidden input يرسل "true" أو "false" دائماً
            var perms = new AdminPermissions
            {
                CanApproveAds       = Request.Form["CanApproveAds"]       == "true",
                CanDeleteAds        = Request.Form["CanDeleteAds"]        == "true",
                CanManageUsers      = Request.Form["CanManageUsers"]      == "true",
                CanViewStatistics   = Request.Form["CanViewStatistics"]   == "true",
                CanBlockUsers       = Request.Form["CanBlockUsers"]       == "true",
                CanManageComplaints = Request.Form["CanManageComplaints"] == "true",
            };

            user.AdminPermissionsJson = JsonSerializer.Serialize(perms);
            await _userManager.UpdateAsync(user);

            _db.Notifications.Add(new Notification
            {
                Title   = "تم تحديث صلاحياتك",
                Message = "قام المدير الرئيسي بتحديث صلاحياتك في لوحة التحكم.",
                UserId  = user.Id,
                Link    = "/Admin"
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"تم تحديث صلاحيات {user.FullName} بنجاح";
            return RedirectToAction("Users");
        }

        // ============================================================
        // PROMOTE / DEMOTE ADMIN — للمدير الرئيسي فقط
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromoteToAdmin(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Email != SuperAdminEmail)
            {
                TempData["Error"] = "فقط المدير الرئيسي يمكنه تعيين مديرين";
                return RedirectToAction("Users");
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Info"] = "هذا المستخدم أدمن مسبقاً";
                return RedirectToAction("Users");
            }

            await _userManager.AddToRoleAsync(user, "Admin");

            // صلاحيات افتراضية فارغة — يجب على المدير الرئيسي تحديدها
            user.AdminPermissionsJson = JsonSerializer.Serialize(new AdminPermissions
            {
                CanApproveAds     = false,
                CanDeleteAds      = false,
                CanManageUsers    = false,
                CanViewStatistics = false,
                CanBlockUsers     = false
            });
            await _userManager.UpdateAsync(user);

            _db.Notifications.Add(new Notification
            {
                Title   = "تمت ترقيتك لمدير",
                Message = "تم تعيينك مديراً على المنصة. راجع صلاحياتك مع المدير الرئيسي.",
                UserId  = user.Id,
                Link    = "/Admin"
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"تم تعيين {user.FullName} كمدير — لا تنسَ تحديد صلاحياته";
            return RedirectToAction("Users");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DemoteFromAdmin(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Email != SuperAdminEmail)
            {
                TempData["Error"] = "فقط المدير الرئيسي يمكنه سحب صلاحيات المديرين";
                return RedirectToAction("Users");
            }

            if (id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "لا يمكنك سحب صلاحياتك من نفسك";
                return RedirectToAction("Users");
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Email == SuperAdminEmail)
            {
                TempData["Error"] = "لا يمكن سحب صلاحيات المدير الرئيسي";
                return RedirectToAction("Users");
            }

            await _userManager.RemoveFromRoleAsync(user, "Admin");
            user.AdminPermissionsJson = null;
            await _userManager.UpdateAsync(user);
            // إلغاء جلسة المدير المسحوبة صلاحياته فوراً
            await _userManager.UpdateSecurityStampAsync(user);

            _db.Notifications.Add(new Notification
            {
                Title   = "تم سحب صلاحيات المدير",
                Message = "تم سحب صلاحيات المدير من حسابك من قبل المدير الرئيسي.",
                UserId  = user.Id
            });
            await _db.SaveChangesAsync();

            TempData["Info"] = $"تم سحب صلاحيات المدير من {user.FullName}";
            return RedirectToAction("Users");
        }

        private async Task<bool> IsSuperAdminAsync() =>
            (await _userManager.GetUserAsync(User))?.Email == SuperAdminEmail;

        // ============================================================
        // COMPLAINTS — يتطلب CanManageComplaints
        // ============================================================
        public async Task<IActionResult> Complaints(string? status, int page = 1)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanManageComplaints) return AccessDenied("إدارة الشكاوى");

            const int pageSize = 20;
            var query = _db.Complaints
                .Include(c => c.User)
                .Include(c => c.Ad)
                .AsQueryable();

            if (Enum.TryParse<ComplaintStatus>(status, out var s))
                query = query.Where(c => c.Status == s);

            query = query.OrderByDescending(c => c.CreatedAt);

            ViewBag.TotalCount  = await query.CountAsync();
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages  = (int)Math.Ceiling(ViewBag.TotalCount / (double)pageSize);
            ViewBag.OpenCount   = await _db.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open);
            ViewBag.CurrentStatus = status;

            var list = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> ComplaintDetails(int id)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanManageComplaints) return AccessDenied("إدارة الشكاوى");

            var complaint = await _db.Complaints
                .Include(c => c.User)
                .Include(c => c.Ad)
                .Include(c => c.Admin)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (complaint == null) return NotFound();

            if (complaint.Status == ComplaintStatus.Open)
            {
                complaint.Status = ComplaintStatus.InReview;
                await _db.SaveChangesAsync();
            }

            return View(complaint);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyComplaint(int id, string reply, string newStatus)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanManageComplaints) return AccessDenied("إدارة الشكاوى");

            var complaint = await _db.Complaints.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == id);
            if (complaint == null) return NotFound();

            complaint.AdminReply = reply;
            complaint.AdminId    = _userManager.GetUserId(User);
            complaint.RepliedAt  = DateTime.UtcNow;

            if (Enum.TryParse<ComplaintStatus>(newStatus, out var st))
                complaint.Status = st;

            var admin = await _userManager.GetUserAsync(User);

            _db.Notifications.Add(new Notification
            {
                Title   = "تم الرد على شكواك",
                Message = $"ردّ الإدارة على شكواك \"{complaint.Title}\"",
                UserId  = complaint.UserId,
                Link    = $"/Complaints/Details/{complaint.Id}"
            });

            _db.AuditLogs.Add(new AuditLog
            {
                Action     = "ReplyComplaint",
                EntityType = "Complaint",
                EntityId   = complaint.Id.ToString(),
                Details    = complaint.Title,
                AdminId    = admin!.Id
            });

            await _db.SaveChangesAsync();

            // إرسال إيميل إشعار للمستخدم
            if (complaint.User?.Email != null)
            {
                try
                {
                    await _emailService.SendComplaintReplyEmailAsync(
                        complaint.User.Email,
                        complaint.User.FullName,
                        complaint.Title,
                        reply,
                        complaint.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "فشل إرسال إيميل الرد على الشكوى {ComplaintId}", complaint.Id);
                }
            }

            TempData["Success"] = "تم إرسال الرد بنجاح وإشعار المستخدم";
            return RedirectToAction("Complaints");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseComplaint(int id)
        {
            var perms = await GetCurrentPermissions();
            if (!perms.CanManageComplaints) return AccessDenied("إدارة الشكاوى");

            var complaint = await _db.Complaints.FindAsync(id);
            if (complaint == null) return NotFound();
            complaint.Status = ComplaintStatus.Closed;
            await _db.SaveChangesAsync();
            TempData["Info"] = "تم إغلاق الشكوى";
            return RedirectToAction("Complaints");
        }

        public async Task<IActionResult> AuditLogs(int page = 1)
        {
            const int pageSize = 30;
            var query = _db.AuditLogs
                .Include(a => a.Admin)
                .OrderByDescending(a => a.CreatedAt);

            ViewBag.TotalCount = await query.CountAsync();
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(ViewBag.TotalCount / (double)pageSize);

            var logs = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return View(logs);
        }
    }
}
