using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;

namespace SyrianAds.Controllers
{
    [Authorize]
    public class ComplaintsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SyrianAds.Services.EmailService _emailService;

        public ComplaintsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
            SyrianAds.Services.EmailService emailService)
        {
            _db = db;
            _userManager = userManager;
            _emailService = emailService;
        }

        // GET: صفحة التواصل مع الإدارة (متاحة للجميع حتى المحظورين)
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ContactAdmin(string? reason = null)
        {
            ViewBag.Reason = reason;
            return View();
        }

        // POST: إرسال رسالة تواصل مع الإدارة (بدون تسجيل دخول)
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ContactAdmin(string senderName, string senderEmail, string subject, string messageText)
        {
            if (string.IsNullOrWhiteSpace(senderName) || string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(messageText))
            {
                TempData["Error"] = "يرجى ملء جميع الحقول المطلوبة";
                return View();
            }

            // إشعار جميع الأدمنات
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins)
            {
                _db.Notifications.Add(new Notification
                {
                    Title   = $"رسالة تواصل من: {senderName}",
                    Message = $"الموضوع: {subject}\nالمرسل: {senderEmail}\n\n{messageText}",
                    UserId  = admin.Id,
                    Link    = "/Admin/Complaints"
                });
            }

            // إذا كان المستخدم مسجلاً، نسجل الشكوى في قاعدة البيانات
            var userId = _userManager.GetUserId(User);
            if (userId != null)
            {
                _db.Complaints.Add(new Complaint
                {
                    Title   = subject,
                    Message = messageText,
                    Type    = ComplaintType.Other,
                    Status  = ComplaintStatus.Open,
                    UserId  = userId
                });
            }

            await _db.SaveChangesAsync();

            // إرسال إيميل تأكيد للمرسل
            try
            {
                await _emailService.SendContactConfirmationEmailAsync(senderEmail, senderName, subject);
            }
            catch { /* لا نوقف العملية إذا فشل الإيميل */ }

            TempData["Success"] = "تم إرسال رسالتك إلى الإدارة بنجاح. سنرد عليك في أقرب وقت.";
            return View();
        }

        // GET: قائمة شكاوى المستخدم
        public async Task<IActionResult> MyComplaints()
        {
            var userId = _userManager.GetUserId(User);
            var complaints = await _db.Complaints
                .Where(c => c.UserId == userId)
                .Include(c => c.Ad)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(complaints);
        }

        // GET: نموذج شكوى جديدة
        public async Task<IActionResult> Create(int? adId)
        {
            var model = new CreateComplaintViewModel { AdId = adId };
            if (adId.HasValue)
                ViewBag.Ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == adId);
            return View(model);
        }

        // POST: إرسال شكوى
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateComplaintViewModel model)
        {
            if (!ModelState.IsValid)
            {
                if (model.AdId.HasValue)
                    ViewBag.Ad = await _db.Ads.FirstOrDefaultAsync(a => a.Id == model.AdId);
                return View(model);
            }

            var userId = _userManager.GetUserId(User)!;
            var complaint = new Complaint
            {
                Title   = model.Title,
                Message = model.Message,
                Type    = model.Type,
                AdId    = model.AdId,
                UserId  = userId,
                Status  = ComplaintStatus.Open
            };
            _db.Complaints.Add(complaint);

            // إشعار الأدمن
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins)
            {
                _db.Notifications.Add(new Notification
                {
                    Title   = "شكوى جديدة بانتظار المراجعة",
                    Message = $"شكوى جديدة: {complaint.Title}",
                    UserId  = admin.Id,
                    Link    = "/Admin/Complaints"
                });
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "تم إرسال شكواك بنجاح. سيتم الرد عليها في أقرب وقت.";
            return RedirectToAction("MyComplaints");
        }

        // GET: تفاصيل شكوى
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var complaint = await _db.Complaints
                .Include(c => c.Ad)
                .Include(c => c.Admin)
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (complaint == null) return NotFound();
            return View(complaint);
        }
    }
}
