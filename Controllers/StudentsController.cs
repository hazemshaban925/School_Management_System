using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace School_Management_System.Controllers
{
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsAdminLoggedIn()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            string userRole = (HttpContext.Session.GetString("UserRole") ?? "").ToLower();
            return userId.HasValue && (userRole == "admin" || userRole == "administrator");
        }

        public IActionResult Index(string? searchTerm, int? selectedClassId, string? selectedStatus, int page = 1)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            int pageSize = 8;

            var baseQuery = _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .Include(s => s.Grades)
                .Include(s => s.Attendances)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim().ToLower();
                baseQuery = baseQuery.Where(s => s.User.FullName.ToLower().Contains(term) ||
                                                 s.User.Email.ToLower().Contains(term) ||
                                                 s.StudentCode.ToLower().Contains(term));
            }

            if (selectedClassId.HasValue && selectedClassId.Value > 0)
            {
                baseQuery = baseQuery.Where(s => s.ClassId == selectedClassId.Value);
            }

            if (!string.IsNullOrWhiteSpace(selectedStatus))
            {
                bool isActive = selectedStatus.Trim().ToLower() == "active";
                baseQuery = baseQuery.Where(s => s.User.IsActive == isActive);
            }

            int totalFiltered = baseQuery.Count();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)pageSize);
            if (totalPages < 1) totalPages = 1;

            var pagedStudents = baseQuery
                .OrderBy(s => s.User.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var studentItems = pagedStudents.Select(s =>
            {
                double gpa = s.Grades != null && s.Grades.Any()
                    ? Math.Round(s.Grades.Average(g => g.Score) / 25.0, 2)
                    : 0.0;

                double attPct = 0;
                if (s.Attendances != null && s.Attendances.Any())
                {
                    int total = s.Attendances.Count;
                    int present = s.Attendances.Count(a => a.IsPresent);
                    attPct = Math.Round(((double)present / total) * 100, 0);
                }

                return new StudentViewModel
                {
                    Id = s.Id,
                    StudentCode = s.StudentCode,
                    FullName = s.User.FullName,
                    Email = s.User.Email,
                    Phone = s.User.Phone,
                    ClassName = s.Class != null ? s.Class.Name : "Unassigned",
                    Gpa = gpa,
                    AttendancePercentage = attPct,
                    IsActive = s.User.IsActive
                };
            }).ToList();

            int totalStudents = _context.Students.Count();
            int activeStudents = _context.Students.Count(s => s.User.IsActive);
            int inactiveStudents = totalStudents - activeStudents;
            var allGrades = _context.Grades.ToList();
            double avgGpa = allGrades.Any() ? Math.Round(allGrades.Average(g => g.Score) / 25.0, 2) : 0.0;

            var viewModel = new StudentListViewModel
            {
                Students = studentItems,
                SearchTerm = searchTerm,
                SelectedClassId = selectedClassId,
                SelectedStatus = selectedStatus,
                TotalStudents = totalStudents,
                ActiveStudents = activeStudents,
                InactiveStudents = inactiveStudents,
                AverageGpa = avgGpa,
                CurrentPage = page,
                TotalPages = totalPages,
                Classes = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList()
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            var viewModel = new CreateStudentViewModel
            {
                AvailableClasses = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        public IActionResult Create(CreateStudentViewModel model)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            if (_context.Users.Any(u => u.Email.ToLower() == model.Email.Trim().ToLower()))
            {
                ModelState.AddModelError("Email", "Email address already exists.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableClasses = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList();
                return View(model);
            }

            // Wrap in an explicit database transaction
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var user = new User
                {
                    FullName = model.FullName,
                    Email = model.Email.Trim().ToLower(),
                    Phone = model.Phone,
                    PasswordHash = HashPassword(model.Password),
                    CreatedAt = DateTime.Now,
                    IsActive = true,
                    RoleId = 3
                };

                _context.Users.Add(user);
                _context.SaveChanges();

                var student = new Student
                {
                    UserId = user.Id,
                    ClassId = model.ClassId,
                    DateOfBirth = model.DateOfBirth,
                    StudentCode = $"STU-{DateTime.Now.Year}-{user.Id:D3}"
                };

                _context.Students.Add(student);
                _context.SaveChanges();

                // Commit transaction after both models persist cleanly
                transaction.Commit();

                TempData["SuccessMessage"] = "Student created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception)
            {
                transaction.Rollback();
                ModelState.AddModelError("", "An error occurred while creating the student. Please try again.");
                model.AvailableClasses = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList();
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            var student = _context.Students
                .Include(s => s.User)
                .FirstOrDefault(s => s.Id == id);

            if (student == null)
                return NotFound();

            var viewModel = new EditStudentViewModel
            {
                Id = student.Id,
                UserId = student.UserId,
                FullName = student.User.FullName,
                Email = student.User.Email,
                Phone = student.User.Phone,
                ClassId = student.ClassId,
                DateOfBirth = student.DateOfBirth,
                IsActive = student.User.IsActive,
                AvailableClasses = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        public IActionResult Edit(EditStudentViewModel model)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                model.AvailableClasses = _context.Classes.Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name }).ToList();
                return View(model);
            }

            var student = _context.Students
                .Include(s => s.User)
                .FirstOrDefault(s => s.Id == model.Id);

            if (student == null)
                return NotFound();

            student.User.FullName = model.FullName;
            student.User.Email = model.Email.Trim().ToLower();
            student.User.Phone = model.Phone;
            student.User.IsActive = model.IsActive;
            student.ClassId = model.ClassId;
            student.DateOfBirth = model.DateOfBirth;

            _context.SaveChanges();

            TempData["SuccessMessage"] = "Student profile updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}