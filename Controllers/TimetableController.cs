using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using SchoolMvc.ViewModels;

namespace School_Management_System.Controllers
{
    public class TimetableController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TimetableController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? classId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            int? userId = HttpContext.Session.GetInt32("UserId");

            // Restrict access: Only Admin, Teacher, and Student roles are allowed
            if (string.IsNullOrEmpty(userRole) ||
                (userRole != "Admin" && userRole != "Teacher" && userRole != "Student"))
            {
                TempData["ErrorMessage"] = "Please log in with an authorized account to view the timetable.";
                return RedirectToAction("Login", "Account");
            }

            // If a student is logged in, automatically resolve their class
            if (userRole == "Student" && userId.HasValue && !classId.HasValue)
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId.Value);
                if (student != null)
                {
                    classId = student.ClassId;
                }
            }

            var classes = await _context.Classes.OrderBy(c => c.Name).ToListAsync();
            if (!classes.Any())
            {
                TempData["ErrorMessage"] = "Please create a class first before viewing timetables.";
                return RedirectToAction("Index", "Admin");
            }

            int selectedId = classId ?? classes.First().Id;
            var currentClass = await _context.Classes
                .Include(c => c.Timetables)
                    .ThenInclude(t => t.Subject)
                        .ThenInclude(s => s.Teacher)
                            .ThenInclude(tr => tr.User)
                .FirstOrDefaultAsync(c => c.Id == selectedId);

            var viewModel = new TimetableViewModel
            {
                SelectedClassId = selectedId,
                Classes = classes,
                CurrentClass = currentClass
            };

            // Map timetables into the weekly schedule grid structure
            if (currentClass?.Timetables != null)
            {
                foreach (var day in viewModel.Days)
                {
                    viewModel.WeeklySchedule[day] = new Dictionary<int, Timetable>();
                }

                foreach (var entry in currentClass.Timetables)
                {
                    if (string.IsNullOrEmpty(entry.DayOfWeek)) continue;

                    var matchedSlot = viewModel.TimeSlots
                        .FirstOrDefault(s => s.StartTime <= entry.StartTime && s.EndTime >= entry.EndTime)
                                      ?? viewModel.TimeSlots.FirstOrDefault();

                    if (matchedSlot != null && viewModel.WeeklySchedule.ContainsKey(entry.DayOfWeek))
                    {
                        viewModel.WeeklySchedule[entry.DayOfWeek][matchedSlot.PeriodNumber] = entry;
                    }
                }
            }

            return View(viewModel);
        }
    }
}