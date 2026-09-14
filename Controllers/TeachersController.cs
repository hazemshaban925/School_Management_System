using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace School_Management_System.Controllers
{
    public class TeachersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TeachersController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }

        // GET: Teachers (Faculty Directory)
        public async Task<IActionResult> Index(string? searchTerm, string? departmentFilter)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var query = _context.Teachers
                .Include(t => t.User)
                .Include(t => t.Subjects)
                    .ThenInclude(s => s.Grades)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string lowerSearch = searchTerm.ToLower();
                query = query.Where(t => t.User.FullName.ToLower().Contains(lowerSearch)
                                      || t.Specialization.ToLower().Contains(lowerSearch)
                                      || t.Subjects.Any(s => s.Name.ToLower().Contains(lowerSearch)));
            }

            if (!string.IsNullOrWhiteSpace(departmentFilter))
            {
                query = query.Where(t => t.Specialization == departmentFilter);
            }

            var teachersList = await query.ToListAsync();

            var cardViewModels = teachersList.Select(t => new TeacherCardViewModel
            {
                Id = t.Id,
                FullName = t.User?.FullName ?? "N/A",
                Specialization = string.IsNullOrEmpty(t.Specialization) ? "Faculty Member" : t.Specialization,
                Email = t.User?.Email ?? "",
                Phone = t.User?.Phone ?? "",
                // استخدام الصورة الحقيقية المخزنة في قاعدة البيانات أو الصورة الافتراضية
                ProfileImageUrl = !string.IsNullOrEmpty(t.ProfilePictureUrl) ? t.ProfilePictureUrl : "/images/default-avatar.png",
                Subjects = t.Subjects.Select(s => s.Name).ToList(),
                SubjectsCount = t.Subjects.Count,
                ClassesCount = t.Subjects.SelectMany(s => s.Grades).Select(g => g.Id).Distinct().Count()
            }).ToList();

            var allDepartments = await _context.Teachers
                .Where(t => !string.IsNullOrEmpty(t.Specialization))
                .Select(t => t.Specialization)
                .Distinct()
                .ToListAsync();

            var viewModel = new TeacherDirectoryViewModel
            {
                Teachers = cardViewModels,
                TotalTeachers = await _context.Teachers.CountAsync(),
                TotalSubjects = await _context.Subjects.CountAsync(),
                TotalClasses = await _context.Classes.CountAsync(),
                AvgRating = 4.76,
                SearchTerm = searchTerm,
                DepartmentFilter = departmentFilter,
                Departments = allDepartments
            };

            return View(viewModel);
        }

        // GET: Teachers/Details/5 (Rich Profile View)
        public async Task<IActionResult> Details(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var teacher = await _context.Teachers
                .Include(t => t.User)
                .Include(t => t.Subjects)
                    .ThenInclude(s => s.Grades)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (teacher == null)
            {
                TempData["ErrorMessage"] = "Teacher not found.";
                return RedirectToAction(nameof(Index));
            }

            var cardViewModel = new TeacherCardViewModel
            {
                Id = teacher.Id,
                FullName = teacher.User?.FullName ?? "N/A",
                Specialization = string.IsNullOrEmpty(teacher.Specialization) ? "Ph.D. in Mathematics" : teacher.Specialization,
                Email = teacher.User?.Email ?? "",
                Phone = teacher.User?.Phone ?? "",
                ProfileImageUrl = !string.IsNullOrEmpty(teacher.ProfilePictureUrl) ? teacher.ProfilePictureUrl : "/images/default-avatar.png",
                Subjects = teacher.Subjects.Select(s => s.Name).ToList(),
                SubjectsCount = teacher.Subjects.Count,
                ClassesCount = teacher.Subjects.SelectMany(s => s.Grades).Select(g => g.Id).Distinct().Count()
            };
            
            // تصحيح بسيط لعدد المواد
            cardViewModel.SubjectsCount = teacher.Subjects.Count;

            return View(cardViewModel);
        }

        // GET: Teachers/Create
        public async Task<IActionResult> Create()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            ViewBag.Subjects = await _context.Subjects.ToListAsync();
            ViewBag.Classes = await _context.Classes.ToListAsync();

            return View();
        }

        // POST: Teachers/Create (مع دعم رفع الصورة)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TeacherFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                var newUser = new User
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    Phone = model.Phone,
                    PasswordHash = string.IsNullOrEmpty(model.Password) ? "DefaultPassword123!" : model.Password,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    RoleId = 2 // Teacher Role
                };

                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                string pictureUrl = null;

                // معالجة رفع الصورة عند إنشاء مدرس جديد
                if (model.ProfilePhoto != null && model.ProfilePhoto.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePhoto.FileName);
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ProfilePhoto.CopyToAsync(stream);
                    }

                    pictureUrl = "/uploads/" + fileName;
                }

                var newTeacher = new Teacher
                {
                    UserId = newUser.Id,
                    Specialization = model.Specialization,
                    ProfilePictureUrl = pictureUrl
                };

                _context.Teachers.Add(newTeacher);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Teacher added successfully!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Subjects = await _context.Subjects.ToListAsync();
            ViewBag.Classes = await _context.Classes.ToListAsync();
            TempData["ErrorMessage"] = "Please fix errors in the form.";
            return View(model);
        }

        // GET: Teachers/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var teacher = await _context.Teachers
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (teacher == null)
            {
                return NotFound();
            }

            var viewModel = new TeacherFormViewModel
            {
                Id = teacher.Id,
                FullName = teacher.User?.FullName,
                Email = teacher.User?.Email,
                Phone = teacher.User?.Phone,
                Specialization = teacher.Specialization,
                ExistingPhotoPath = teacher.ProfilePictureUrl
            };

            return View(viewModel);
        }

        // POST: Teachers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TeacherFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var teacher = await _context.Teachers
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == model.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            if (model.ProfilePhoto != null && model.ProfilePhoto.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePhoto.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfilePhoto.CopyToAsync(stream);
                }

                teacher.ProfilePictureUrl = "/uploads/" + fileName;
            }

            teacher.Specialization = model.Specialization;
            if (teacher.User != null)
            {
                teacher.User.FullName = model.FullName;
                teacher.User.Email = model.Email;
                teacher.User.Phone = model.Phone;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Teacher profile updated successfully!";

            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        // POST: Teachers/DeleteConfirmed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var teacher = await _context.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
            if (teacher != null)
            {
                _context.Teachers.Remove(teacher);
                if (teacher.User != null)
                {
                    _context.Users.Remove(teacher.User);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Teacher deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}