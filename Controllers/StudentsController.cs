using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.ViewModels;
using System.Linq;

namespace School_Management_System.Controllers
{
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string? searchTerm, int? selectedClassId)
        {
            var query = _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(s => s.User.FullName.Contains(searchTerm) || s.StudentCode.Contains(searchTerm));
            }

            if (selectedClassId.HasValue)
            {
                query = query.Where(s => s.ClassId == selectedClassId.Value);
            }

            var students = query.Select(s => new StudentItemViewModel
            {
                Id = s.Id,
                StudentCode = s.StudentCode,
                FullName = s.User.FullName,
                Email = s.User.Email,
                ClassName = s.Class != null ? s.Class.Name : "N/A",
                Phone = s.User.Phone
            }).ToList();

            var viewModel = new StudentListViewModel
            {
                Students = students,
                SearchTerm = searchTerm,
                SelectedClassId = selectedClassId
            };

            return View(viewModel);
        }
    }
}