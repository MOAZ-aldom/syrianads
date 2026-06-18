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

        public ComplaintsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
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
