using Microsoft.AspNetCore.Mvc;
using School_Management_System.Data;
using School_Management_System.Models;

namespace School_Management_System.Controllers
{
    public class AnnouncementsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AnnouncementsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Helper method to check if current session user is Admin
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role != null && role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
        }

        // =========================
        // LIST (Admin Management Panel)
        // =========================
        public IActionResult Index(string searchTerm)
        {
            // Optional: Block non-admins from viewing the management list
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            var announcements = _context.Announcements.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                announcements = announcements.Where(a =>
                    a.Title.Contains(searchTerm) ||
                    a.Content.Contains(searchTerm) ||
                    a.Category.Contains(searchTerm));
            }

            var result = announcements
                .OrderByDescending(a => a.CreatedAt)
                .ToList();

            ViewBag.SearchTerm = searchTerm;

            return View(result);
        }

        // =========================
        // CREATE
        // =========================
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Announcement announcement)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            if (!ModelState.IsValid)
                return View(announcement);

            announcement.CreatedAt = DateTime.Now;

            _context.Announcements.Add(announcement);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT, DELETE, etc. (Apply similar IsAdmin checks)
        // =========================
        // ...
    }
}