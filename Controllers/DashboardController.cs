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
            return View();
        }


    }
}