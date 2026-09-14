using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Collections.Generic;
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

        // Main Router Endpoint
        public IActionResult Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string userRole = HttpContext.Session.GetString("UserRole") ?? "Student";

            return userRole.ToLower() switch
            {
                "student" or "parent" => RedirectToAction("Student"),
                "teacher" => RedirectToAction("Teacher"),
                "admin" or "administrator" => RedirectToAction("Admin"),
                _ => RedirectToAction("Login", "Account")
            };
        }

        public IActionResult Admin()
        {
            var authCheck = GuardUserAccess(new[] { "admin", "administrator" });
            if (authCheck != null) return authCheck;

            var weeklyAttendance = CalculateWeeklyAttendance();

            var model = new AdminDashboardViewModel
            {
                TotalStudents = _context.Students.Count(),
                TotalTeachers = _context.Teachers.Count(),
                TotalClasses = _context.Classes.Count(),
                TotalSubjects = _context.Subjects.Count(),
                WeeklyAttendance = weeklyAttendance
            };

            ViewData["RecentActivities"] = BuildRecentActivityFeed();

            return View(model);
        }

        // Teacher Dashboard Route: Today's Classes & Assigned Subjects
        public IActionResult Teacher()
        {
            var authCheck = GuardUserAccess(new[] { "teacher" });
            if (authCheck != null) return authCheck;

            int currentUserId = HttpContext.Session.GetInt32("UserId")!.Value;

            var teacher = _context.Teachers
                .Include(t => t.User)
                .Include(t => t.Subjects)
                .FirstOrDefault(t => t.UserId == currentUserId);

            if (teacher == null)
            {
                return RedirectToAction("Login", "Account");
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
            string todayName = DateTime.Today.DayOfWeek.ToString();

            var todaysClasses = _context.Timetables
                .Include(t => t.Class)
                .Include(t => t.Subject)
                .Where(t => t.Subject != null && t.Subject.TeacherId == teacher.Id && t.DayOfWeek == todayName)
                .OrderBy(t => t.StartTime)
                .ToList();

            var viewModel = new TeacherDashboardViewModel
            {
                Teacher = teacher,
                TaughtSubjects = teacher.Subjects?.ToList() ?? new List<Subject>(),
                TodaysClasses = todaysClasses
            };

            return View(viewModel);
        }

        // Student / Parent Dashboard Route
        public IActionResult Student()
        {
            var authCheck = GuardUserAccess(new[] { "student", "parent" });
            if (authCheck != null) return authCheck;

            int currentUserId = HttpContext.Session.GetInt32("UserId")!.Value;
            string currentRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();

            Student? student = null;

            if (currentRole == "parent")
            {
                student = _context.Students
                    .Include(s => s.User)
                    .Include(s => s.Class)
                    .Include(s => s.Grades)
                        .ThenInclude(g => g.Subject)
                    .Include(s => s.Attendances)
                    .FirstOrDefault(s => s.Parent != null && s.Parent.UserId == currentUserId);
            }
            else
            {
                student = _context.Students
                    .Include(s => s.User)
                    .Include(s => s.Class)
                    .Include(s => s.Grades)
                        .ThenInclude(g => g.Subject)
                    .Include(s => s.Attendances)
                    .FirstOrDefault(s => s.UserId == currentUserId);
            }

            if (student == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Calculate Attendance Percentage
            double attendancePercentage = 0;
            if (student.Attendances != null && student.Attendances.Any())
            {
                int totalLogs = student.Attendances.Count;
                int presentCount = student.Attendances.Count(a => a.IsPresent);
                attendancePercentage = Math.Round(((double)presentCount / totalLogs) * 100, 1);
            }

            // Find Next Lesson Today
            string todayName = DateTime.Today.DayOfWeek.ToString();
            TimeSpan currentTime = DateTime.Now.TimeOfDay;

            var nextLesson = _context.Timetables
                .Include(t => t.Subject)
                    .ThenInclude(s => s!.Teacher)
                        .ThenInclude(tr => tr!.User)
                .Where(t => t.ClassId == student.ClassId && t.DayOfWeek == todayName && t.StartTime >= currentTime)
                .OrderBy(t => t.StartTime)
                .FirstOrDefault();

            if (nextLesson == null)
            {
                nextLesson = _context.Timetables
                    .Include(t => t.Subject)
                        .ThenInclude(s => s!.Teacher)
                            .ThenInclude(tr => tr!.User)
                    .Where(t => t.ClassId == student.ClassId && t.DayOfWeek == todayName)
                    .OrderBy(t => t.StartTime)
                    .FirstOrDefault();
            }

            // Get Recent Grades
            var recentGrades = student.Grades?
                .OrderByDescending(g => g.Id)
                .Take(5)
                .ToList() ?? new List<Grade>();

            var viewModel = new StudentDashboardViewModel
            {
                Student = student,
                AttendancePercentage = attendancePercentage,
                NextLesson = nextLesson,
                RecentGrades = recentGrades
            };

            return View(viewModel);
        }

        // Helper: Authentication & Role Guard
        private IActionResult? GuardUserAccess(string[] allowedRoles)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string currentRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();
            if (!allowedRoles.Contains(currentRole))
            {
                return RedirectToAction("Index");
            }

            return null;
        }

        // Helper: Calculate attendance percentage per weekday for current week
        private Dictionary<string, double> CalculateWeeklyAttendance()
        {
            var result = new Dictionary<string, double>
            {
                { "Mon", 0 },
                { "Tue", 0 },
                { "Wed", 0 },
                { "Thu", 0 },
                { "Fri", 0 }
            };

            var today = DateTime.Today;
            int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            var startOfWeek = today.AddDays(-1 * diff).Date;
            var endOfWeek = startOfWeek.AddDays(5);

            var weekRecords = _context.Attendances
                .Where(a => a.Date >= startOfWeek && a.Date < endOfWeek)
                .ToList();

            var daysMap = new[] {
                (DayOfWeek.Monday, "Mon"),
                (DayOfWeek.Tuesday, "Tue"),
                (DayOfWeek.Wednesday, "Wed"),
                (DayOfWeek.Thursday, "Thu"),
                (DayOfWeek.Friday, "Fri")
            };

            foreach (var (dayOfWeek, dayKey) in daysMap)
            {
                var dayLogs = weekRecords.Where(a => a.Date.DayOfWeek == dayOfWeek).ToList();
                if (dayLogs.Any())
                {
                    double presentCount = dayLogs.Count(a => a.IsPresent);
                    result[dayKey] = Math.Round((presentCount / dayLogs.Count) * 100, 1);
                }
            }

            return result;
        }


        // Helper: Build a live activity feed from announcements + attendance
        private List<dynamic> BuildRecentActivityFeed()
        {
            var feed = new List<(DateTime When, string Description)>();

            var recentAnnouncements = _context.Announcements
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToList();

            foreach (var a in recentAnnouncements)
            {
                feed.Add((a.CreatedAt, $"New announcement posted: \"{a.Title}\""));
            }

            var recentAttendance = _context.Attendances
                .Include(at => at.Student).ThenInclude(s => s.User)
                .OrderByDescending(at => at.Date)
                .Take(5)
                .ToList();

            foreach (var at in recentAttendance)
            {
                string status = at.IsPresent ? "present" : "absent";
                string studentName = at.Student?.User?.FullName ?? "A student";
                feed.Add((at.Date, $"{studentName} marked {status} on {at.Date:MMM dd}"));
            }

            return feed
                .OrderByDescending(f => f.When)
                .Take(6)
                .Select(f => (dynamic)new { Description = f.Description, Timestamp = f.When.ToString("MMM dd, yyyy") })
                .ToList();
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