using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyrianAds.Data;
using SyrianAds.Models;
using SyrianAds.ViewModels;

namespace SyrianAds.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        [Route("Home/Error/{statusCode}")]
        public IActionResult HttpStatusHandler(int statusCode)
        {
            if (statusCode == 404)
                return View("NotFound");
            return View("Error");
        }

        public async Task<IActionResult> Index()
        {
            var mainCategories = await _db.Categories
                .Where(c => c.ParentCategoryId == null && c.IsActive)
                .Include(c => c.SubCategories)
                .OrderBy(c => c.SortOrder)
                .ToListAsync();

            // Featured/Promoted ads
            var promotedAds = await _db.Ads
                .Where(a => a.Status == AdStatus.Approved && a.IsPromoted && a.PromotedUntil > DateTime.UtcNow)
                .Include(a => a.Images)
                .Include(a => a.Category)
                .Include(a => a.Likes)
                .OrderByDescending(a => a.Likes.Count)
                .Take(6)
                .ToListAsync();

            // Recent ads � �������� ����� �� ������ ������� �� ������
            var recentAds = await _db.Ads
                .Where(a => a.Status == AdStatus.Approved)
                .Include(a => a.Images)
                .Include(a => a.Category)
                .Include(a => a.Likes)
                .OrderByDescending(a => a.IsPromoted)
                .ThenByDescending(a => a.Likes.Count)
                .ThenByDescending(a => a.CreatedAt)
                .Take(12)
                .ToListAsync();

            ViewBag.MainCategories = mainCategories;
            ViewBag.PromotedAds = promotedAds;
            ViewBag.RecentAds = recentAds;
            ViewBag.TotalAds = await _db.Ads.CountAsync(a => a.Status == AdStatus.Approved);
            ViewBag.TotalUsers = await _db.Users.CountAsync();

            return View();
        }

        public async Task<IActionResult> Search([FromQuery] AdSearchViewModel model)
        {
            model.Categories = await _db.Categories
                .Where(c => c.ParentCategoryId == null)
                .Include(c => c.SubCategories)
                .ToListAsync();

            var query = _db.Ads
                .Where(a => a.Status == AdStatus.Approved)
                .Include(a => a.Images)
                .Include(a => a.Category)
                .Include(a => a.Likes)
                .AsQueryable();

            if (!string.IsNullOrEmpty(model.Query))
                query = query.Where(a => a.Title.Contains(model.Query) || a.Description.Contains(model.Query));

            if (model.CategoryId.HasValue)
            {
                var subCategoryIds = await _db.Categories
                    .Where(c => c.Id == model.CategoryId || c.ParentCategoryId == model.CategoryId)
                    .Select(c => c.Id)
                    .ToListAsync();
                query = query.Where(a => subCategoryIds.Contains(a.CategoryId));
            }

            if (!string.IsNullOrEmpty(model.City))
                query = query.Where(a => a.City == model.City);

            if (model.MinPrice.HasValue)
                query = query.Where(a => a.Price >= model.MinPrice);

            if (model.MaxPrice.HasValue)
                query = query.Where(a => a.Price <= model.MaxPrice);

            query = model.SortBy switch
            {
                "price_asc" => query.OrderBy(a => a.Price),
                "price_desc" => query.OrderByDescending(a => a.Price),
                "newest" => query.OrderByDescending(a => a.IsPromoted).ThenByDescending(a => a.CreatedAt),
                // ���������: �������� ����� �� ������ ������� �� ������
                _ => query.OrderByDescending(a => a.IsPromoted)
                          .ThenByDescending(a => a.Likes.Count)
                          .ThenByDescending(a => a.CreatedAt)
            };

            model.TotalCount = await query.CountAsync();
            model.Results = await query
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .ToListAsync();

            return View(model);
        }

        public async Task<IActionResult> Category(int id, int page = 1)
        {
            const int pageSize = 12;

            var category = await _db.Categories
                .Include(c => c.SubCategories)
                .Include(c => c.ParentCategory)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null) return NotFound();

            var subIds = category.SubCategories.Select(s => s.Id).ToList();
            subIds.Add(id);

            var query = _db.Ads
                .Where(a => a.Status == AdStatus.Approved && subIds.Contains(a.CategoryId))
                .Include(a => a.Images)
                .Include(a => a.Likes)
                .Include(a => a.Category)
                .OrderByDescending(a => a.IsPromoted)
                .ThenByDescending(a => a.Likes.Count)
                .ThenByDescending(a => a.CreatedAt);

            var totalCount = await query.CountAsync();
            var ads = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.Category = category;
            ViewBag.Ads = ads;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.TotalCount = totalCount;
            return View();
        }
    }
}
