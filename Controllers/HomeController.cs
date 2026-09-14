using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System.Linq;

namespace School_Management_System.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var viewModel = new HomeViewModel
            {
                TotalStudents = _context.Students != null ? _context.Students.Count() : 0,

                Teachers = _context.Teachers != null
                    ? _context.Teachers
                        .Include(t => t.User)
                        .Take(4)
                        .ToList()
                    : new List<Teacher>(),

                Announcements = _context.Announcements != null
                    ? _context.Announcements
                        .OrderByDescending(a => a.CreatedAt)
                        .Take(3)
                        .ToList()
                    : new List<Announcement>()
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}