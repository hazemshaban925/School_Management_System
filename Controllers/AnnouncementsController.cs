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
        // LIST
        // =========================
        public IActionResult Index(string searchTerm)
        {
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
        // DETAILS
        // =========================
        [HttpGet]
        public IActionResult Details(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            var announcement = _context.Announcements
                .FirstOrDefault(a => a.Id == id);

            if (announcement == null)
                return NotFound();

            return View(announcement);
        }

        // =========================
        // CREATE
        // =========================
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Announcement announcement)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
                return View(announcement);

            announcement.CreatedAt = DateTime.Now;

            _context.Announcements.Add(announcement);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT
        // =========================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            var announcement = _context.Announcements
                .FirstOrDefault(a => a.Id == id);

            if (announcement == null)
                return NotFound();

            return View(announcement);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Announcement announcement)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            if (id != announcement.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(announcement);

            _context.Announcements.Update(announcement);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE
        // =========================
        [HttpGet]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            var announcement = _context.Announcements
                .FirstOrDefault(a => a.Id == id);

            if (announcement == null)
                return NotFound();

            _context.Announcements.Remove(announcement);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }
    }
}