using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Linq;

namespace School_Management_System.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Attendance
        public IActionResult Index(int? classId, DateTime? date)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            string userRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();

            // Students and Parents view read-only history
            if (userRole == "student" || userRole == "parent")
            {
                return RedirectToAction("StudentAttendance");
            }

            ViewBag.Classes = new SelectList(_context.Classes, "Id", "Name", classId);
            DateTime selectedDate = date ?? DateTime.Today;

            var model = new AttendanceSheetViewModel
            {
                ClassId = classId ?? 0,
                Date = selectedDate
            };

            if (classId.HasValue && classId.Value > 0)
            {
                var students = _context.Students
                    .Include(s => s.User)
                    .Where(s => s.ClassId == classId.Value)
                    .ToList();

                var existingRecords = _context.Attendances
                    .Where(a => a.Date.Date == selectedDate.Date && students.Select(s => s.Id).Contains(a.StudentId))
                    .ToDictionary(a => a.StudentId, a => a.IsPresent);

                model.Students = students.Select(s => new StudentAttendanceItemViewModel
                {
                    StudentId = s.Id,
                    StudentCode = s.StudentCode ?? "",
                    FullName = s.User?.FullName ?? "Unknown",
                    IsPresent = existingRecords.ContainsKey(s.Id) ? existingRecords[s.Id] : true
                }).ToList();
            }

            return View(model);
        }

        // POST: /Attendance/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(AttendanceSheetViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (model.ClassId <= 0 || model.Students == null || !model.Students.Any())
            {
                TempData["Error"] = "Please select a class with enrolled students.";
                return RedirectToAction(nameof(Index), new { classId = model.ClassId, date = model.Date.ToString("yyyy-MM-dd") });
            }

            foreach (var item in model.Students)
            {
                var existingRecord = _context.Attendances
                    .FirstOrDefault(a => a.StudentId == item.StudentId && a.Date.Date == model.Date.Date);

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
                        Date = model.Date.Date,
                        IsPresent = item.IsPresent
                    });
                }
            }

            _context.SaveChanges();
            TempData["Success"] = "Attendance saved successfully!";

            return RedirectToAction(nameof(Index), new { classId = model.ClassId, date = model.Date.ToString("yyyy-MM-dd") });
        }

        // GET: /Attendance/StudentAttendance
        public IActionResult StudentAttendance()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            int currentUserId = userId.Value;
            string currentRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();

            Student? student = null;
            if (currentRole == "parent")
            {
                student = _context.Students.Include(s => s.User)
                    .FirstOrDefault(s => s.Parent != null && s.Parent.UserId == currentUserId);
            }
            else
            {
                student = _context.Students.Include(s => s.User)
                    .FirstOrDefault(s => s.UserId == currentUserId);
            }

            if (student == null)
            {
                ViewBag.Records = new List<Attendance>();
                return View();
            }

            var records = _context.Attendances
                .Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.Date)
                .ToList();

            ViewBag.StudentName = student.User?.FullName;
            ViewBag.Records = records;

            return View();
        }
    }
}