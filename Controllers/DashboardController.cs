using Microsoft.AspNetCore.Mvc;
using School_Management_System.Data;
using School_Management_System.ViewModels;
using System.Linq;

namespace School_Management_System.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var model = new DashboardViewModel
            {
                TotalStudents = _context.Students.Count(),
                TotalTeachers = _context.Teachers.Count(),
                TotalClasses = _context.Classes.Count(),
                TotalSubjects = _context.Subjects.Count()
            };

            return View(model);
        }

        public IActionResult Admin()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleId = HttpContext.Session.GetInt32("RoleId");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (roleId != 3 && roleId != 4)
                return RedirectToAction("Login", "Account");

            ViewBag.UserName = HttpContext.Session.GetString("FullName");

            return View();
        }

        public IActionResult Student()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleId = HttpContext.Session.GetInt32("RoleId");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (roleId != 1)
                return RedirectToAction("Login", "Account");

            ViewBag.UserName = HttpContext.Session.GetString("FullName");

            return View();
        }

        public IActionResult Parent()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var roleId = HttpContext.Session.GetInt32("RoleId");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (roleId != 2)
                return RedirectToAction("Login", "Account");

            ViewBag.UserName = HttpContext.Session.GetString("FullName");

            return View();
        }
    }
}