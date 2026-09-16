using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace School_Management_System.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? classId, DateTime? date)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            string userRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();

            // Redirect students/parents to their dedicated history view
            if (userRole == "student" || userRole == "parent")
            {
                return RedirectToAction("StudentAttendance");
            }

            var selectedDate = date ?? DateTime.Today;
            var classes = await _context.Classes.ToListAsync();
            var defaultClassId = classId ?? (classes.FirstOrDefault()?.Id ?? 0);

            var viewModel = new AttendanceViewModel
            {
                SelectedClassId = defaultClassId,
                SelectedDate = selectedDate,
                Classes = classes
            };

            if (defaultClassId > 0)
            {
                var studentsInClass = await _context.Students
                    .Include(s => s.User)
                    .Where(s => s.ClassId == defaultClassId)
                    .ToListAsync();

                viewModel.TotalStudents = studentsInClass.Count;

                var existingAttendance = await _context.Attendances
                    .Where(a => a.Date.Date == selectedDate.Date && studentsInClass.Select(s => s.Id).Contains(a.StudentId))
                    .ToListAsync();

                foreach (var student in studentsInClass)
                {
                    var record = existingAttendance.FirstOrDefault(a => a.StudentId == student.Id);
                    var isPresent = record?.IsPresent ?? true; // Default to present if unrecorded

                    viewModel.Students.Add(new StudentAttendanceItemViewModel
                    {
                        StudentId = student.Id,
                        FullName = student.User?.FullName ?? "Unknown",
                        StudentCode = student.StudentCode ?? $"STU-{student.Id:D3}",
                        IsPresent = isPresent
                    });

                    if (isPresent) viewModel.TotalPresent++;
                    else viewModel.TotalAbsent++;
                }
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttendance(AttendanceViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (model.SelectedClassId <= 0)
            {
                TempData["Error"] = "Please select a valid class.";
                return RedirectToAction(nameof(Index));
            }

            var studentsInClassIds = await _context.Students
                .Where(s => s.ClassId == model.SelectedClassId)
                .Select(s => s.Id)
                .ToListAsync();

            if (model.Students != null)
            {
                foreach (var item in model.Students)
                {
                    var existingRecord = await _context.Attendances
                        .FirstOrDefaultAsync(a => a.StudentId == item.StudentId && a.Date.Date == model.SelectedDate.Date);

                    if (existingRecord != null)
                    {
                        existingRecord.IsPresent = item.IsPresent;
                        _context.Attendances.Update(existingRecord);
                    }
                    else
                    {
                        _context.Attendances.Add(new Attendance
                        {
                            StudentId = item.StudentId,
                            Date = model.SelectedDate.Date,
                            IsPresent = item.IsPresent
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Attendance saved successfully!";
            return RedirectToAction(nameof(Index), new { classId = model.SelectedClassId, date = model.SelectedDate.ToString("yyyy-MM-dd") });
        }

        // GET: /Attendance/StudentAttendance
        public async Task<IActionResult> StudentAttendance()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            int currentUserId = userId.Value;
            string currentRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();

            Student student = null;
            if (currentRole == "parent")
            {
                student = await _context.Students.Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.Parent != null && s.Parent.UserId == currentUserId);
            }
            else
            {
                student = await _context.Students.Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.UserId == currentUserId);
            }

            if (student == null)
            {
                ViewBag.Records = new List<Attendance>();
                ViewBag.StudentName = "Student";
                return View();
            }

            var records = await _context.Attendances
                .Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            ViewBag.StudentName = student.User?.FullName;
            ViewBag.Records = records;

            return View();
        }
    }
}