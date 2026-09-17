using Microsoft.AspNetCore.Mvc;
using School_Management_System.Data;

namespace School_Management_System.Controllers
{
    public class ParentPortalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ParentPortalController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Grades()
        {
            return View();
        }

        public IActionResult Attendance()
        {
            return View();
        }

        public IActionResult Timetable()
        {
            return View();
        }

      public IActionResult Announcements(string searchTerm)
{
    var announcements = _context.Announcements.AsQueryable();

    if (!string.IsNullOrWhiteSpace(searchTerm))
    {
        announcements = announcements.Where(a =>
            a.Title.Contains(searchTerm) ||
            a.Content.Contains(searchTerm) ||
            a.Category.Contains(searchTerm));
    }

    ViewBag.SearchTerm = searchTerm;

    return View(
        announcements
            .OrderByDescending(a => a.CreatedAt)
            .ToList()
    );
}

public IActionResult AnnouncementDetails(int id)
{
    var announcement = _context.Announcements
        .FirstOrDefault(a => a.Id == id);

    if (announcement == null)
        return NotFound();

    return View(announcement);
}


        public IActionResult Profile()
        {
            return View();
        }
    }
}  


