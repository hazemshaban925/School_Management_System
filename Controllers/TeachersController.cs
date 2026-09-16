using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System.Security.Cryptography;
using System.Text;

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
        public async Task<IActionResult> Index(string? searchTerm, string? departmentFilter, int page = 1)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            const int pageSize = 9; // 3-column card grid => 3 rows per page
            page = Math.Max(1, page);

            var query = _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .Include(t => t.Subjects)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = $"%{searchTerm.Trim()}%";
                query = query.Where(t =>
                    EF.Functions.Like(t.User.FullName, term) ||
                    EF.Functions.Like(t.Specialization, term) ||
                    t.Subjects.Any(s => EF.Functions.Like(s.Name, term)));
            }

            if (!string.IsNullOrWhiteSpace(departmentFilter))
            {
                query = query.Where(t => t.Specialization == departmentFilter);
            }

            int totalFiltered = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)pageSize);
            if (totalPages < 1) totalPages = 1;
            page = Math.Min(page, totalPages);

            var teachersList = await query
                .OrderBy(t => t.User.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // One query for real class counts: distinct (class, teacher) pairs via the class-subject link.
            var teacherIds = teachersList.Select(t => t.Id).ToList();
            var pairs = await _context.Classes
                .SelectMany(c => c.Subjects.Where(s => s.TeacherId != null),
                            (c, s) => new { ClassId = c.Id, TeacherId = s.TeacherId!.Value })
                .Where(x => teacherIds.Contains(x.TeacherId))
                .Distinct()
                .ToListAsync();
            var classCounts = pairs
                .GroupBy(x => x.TeacherId)
                .ToDictionary(g => g.Key, g => g.Count());

            var cardViewModels = teachersList.Select(t =>
            {
                var distinctSubjects = t.Subjects.DistinctBy(s => s.Name).ToList();
                return new TeacherCardViewModel
                {
                    Id = t.Id,
                    FullName = t.User?.FullName ?? "N/A",
                    Specialization = string.IsNullOrEmpty(t.Specialization) ? "Faculty Member" : t.Specialization,
                    Email = t.User?.Email ?? "",
                    Phone = t.User?.Phone ?? "",
                    ProfileImageUrl = !string.IsNullOrEmpty(t.ProfilePictureUrl) ? t.ProfilePictureUrl : "/images/default-avatar.png",
                    Subjects = distinctSubjects.Select(s => s.Name).ToList(),
                    SubjectsCount = distinctSubjects.Count,
                    ClassesCount = classCounts.TryGetValue(t.Id, out var count) ? count : 0,
                    Rating = 4.5 + t.Id % 5 * 0.1,
                    YearsOfExperience = 5 + t.Id * 2
                };
            }).ToList();

            var allDepartments = await _context.Teachers
                .AsNoTracking()
                .Where(t => !string.IsNullOrEmpty(t.Specialization))
                .Select(t => t.Specialization)
                .Distinct()
                .OrderBy(d => d)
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
                Departments = allDepartments,
                CurrentPage = page,
                TotalPages = totalPages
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

            // Real subject list (distinct by name) with real counts - no fake fallbacks.
            var subjectList = teacher.Subjects
                .DistinctBy(s => s.Name)
                .OrderBy(s => s.Name)
                .ToList();

            // Classes this teacher actually teaches in (classes containing one of their subjects).
            var taughtClasses = await _context.Classes
                .Where(c => c.Subjects.Any(s => s.TeacherId == id))
                .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
                .Distinct()
                .OrderBy(c => c.Name)
                .ToListAsync();

            var cardViewModel = new TeacherCardViewModel
            {
                Id = teacher.Id,
                FullName = teacher.User?.FullName ?? "N/A",
                Specialization = string.IsNullOrEmpty(teacher.Specialization) ? "Faculty Member" : teacher.Specialization,
                Email = teacher.User?.Email ?? "",
                Phone = teacher.User?.Phone ?? "",
                ProfileImageUrl = !string.IsNullOrEmpty(teacher.ProfilePictureUrl) ? teacher.ProfilePictureUrl : "/images/default-avatar.png",
                Subjects = subjectList.Select(s => s.Name).ToList(),
                SubjectsCount = subjectList.Count,
                ClassesCount = taughtClasses.Count,
                Rating = 4.5 + teacher.Id % 5 * 0.1,
                YearsOfExperience = 5 + teacher.Id * 2,
                TaughtClasses = taughtClasses,
                SubjectPerformance = subjectList.Select(s => new SubjectPerformanceItem
                {
                    SubjectName = s.Name,
                    AverageScore = s.Grades.Any() ? Math.Round(s.Grades.Average(g => g.Score), 0) : 0
                }).ToList()
            };

            return View(cardViewModel);
        }

        // GET: Teachers/Create
        public async Task<IActionResult> Create()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            await RepopulateSubjectDropdownsAsync();

            return View(new TeacherFormViewModel());
        }

        // POST: Teachers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TeacherFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                // Duplicate email guard (server-side validation beside the field)
                var normalizedEmail = model.Email.Trim().ToLower();
                if (await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
                {
                    ModelState.AddModelError("Email", "This email is already registered.");
                    await RepopulateSubjectDropdownsAsync();
                    return View(model);
                }

                var newUser = new User
                {
                    FullName = model.FullName.Trim(),
                    Email = model.Email.Trim(),
                    Phone = model.Phone?.Trim() ?? string.Empty,
                    // Hash consistently with the login/seeding scheme (SHA-256 Base64)
                    PasswordHash = string.IsNullOrEmpty(model.Password)
                        ? HashPassword("DefaultPassword123!")
                        : HashPassword(model.Password),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    RoleId = 2 // Teacher Role
                };

                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                string? pictureUrl = await SaveProfilePhotoAsync(model.ProfilePhoto);

                var newTeacher = new Teacher
                {
                    UserId = newUser.Id,
                    Specialization = model.Specialization,
                    ProfilePictureUrl = pictureUrl
                };

                _context.Teachers.Add(newTeacher);
                await _context.SaveChangesAsync();

                // Multi-subject assignment: attach all checked subjects, and
                // find-or-create the typed new subject (if any).
                await SyncTeacherSubjectsAsync(newTeacher.Id, model.SelectedSubjectIds, model.NewSubjectName);

                TempData["SuccessMessage"] = "Teacher added successfully!";
                return RedirectToAction(nameof(Index));
            }

            await RepopulateSubjectDropdownsAsync();
            TempData["ErrorMessage"] = "Please fix the errors in the form.";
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
                .Include(t => t.Subjects)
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
                ExistingPhotoPath = teacher.ProfilePictureUrl,
                SelectedSubjectIds = teacher.Subjects.Select(s => s.Id).Distinct().ToList()
            };

            await RepopulateSubjectDropdownsAsync();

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
                await RepopulateSubjectDropdownsAsync();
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
                teacher.ProfilePictureUrl = await SaveProfilePhotoAsync(model.ProfilePhoto);
            }

            teacher.Specialization = model.Specialization;
            if (teacher.User != null)
            {
                teacher.User.FullName = model.FullName.Trim();
                teacher.User.Email = model.Email.Trim();
                teacher.User.Phone = model.Phone?.Trim() ?? string.Empty;
            }

            await _context.SaveChangesAsync();

            // Multi-subject re-sync: attach checked subjects (and the typed new
            // subject), detach everything else that was previously assigned.
            await SyncTeacherSubjectsAsync(teacher.Id, model.SelectedSubjectIds, model.NewSubjectName);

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
            if (teacher == null)
            {
                TempData["ErrorMessage"] = "Teacher not found.";
                return RedirectToAction(nameof(Index));
            }

            var subjectIds = await _context.Subjects
                .Where(s => s.TeacherId == id)
                .Select(s => s.Id)
                .ToListAsync();

            // Safety: never break grade records that reference the teacher's subjects.
            if (await _context.Grades.AnyAsync(g => subjectIds.Contains(g.SubjectId)))
            {
                TempData["ErrorMessage"] = "This teacher cannot be deleted because student grades are linked to their subjects.";
                return RedirectToAction(nameof(Index));
            }

            // Remove timetable slots that point at the teacher's subjects.
            var timetables = await _context.Timetables
                .Where(t => subjectIds.Contains(t.SubjectId))
                .ToListAsync();
            _context.Timetables.RemoveRange(timetables);

            _context.Teachers.Remove(teacher);
            if (teacher.User != null)
            {
                _context.Users.Remove(teacher.User);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Teacher deleted successfully!";
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        // Attaches every subject in requestedIds to the teacher, detaches all
        // others currently assigned, and find-or-creates newSubjectName if given.
        private async Task SyncTeacherSubjectsAsync(int teacherId, List<int> requestedIds, string? newSubjectName)
        {
            var ids = (requestedIds ?? new List<int>()).Distinct().ToList();

            // Find-or-create the typed new subject (case-insensitive by name)
            if (!string.IsNullOrWhiteSpace(newSubjectName))
            {
                var name = newSubjectName.Trim();
                var subject = await _context.Subjects
                    .FirstOrDefaultAsync(s => s.Name.ToLower() == name.ToLower());

                if (subject == null)
                {
                    subject = new Subject { Name = name };
                    _context.Subjects.Add(subject);
                    await _context.SaveChangesAsync();
                }

                if (!ids.Contains(subject.Id))
                {
                    ids.Add(subject.Id);
                }
            }

            if (ids.Count == 0)
            {
                // Nothing selected: detach everything previously assigned.
                await _context.Subjects
                    .Where(s => s.TeacherId == teacherId)
                    .ExecuteUpdateAsync(set => set.SetProperty(s => s.TeacherId, (int?)null));
                return;
            }

            // Detach subjects no longer requested
            await _context.Subjects
                .Where(s => s.TeacherId == teacherId && !ids.Contains(s.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.TeacherId, (int?)null));

            // Attach requested subjects (also re-attaches previously detached ones)
            await _context.Subjects
                .Where(s => ids.Contains(s.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.TeacherId, teacherId));
        }

        private async Task RepopulateSubjectDropdownsAsync()
        {
            ViewBag.Subjects = await _context.Subjects
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.Classes = await _context.Classes
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        private async Task<string?> SaveProfilePhotoAsync(IFormFile? photo)
        {
            if (photo == null || photo.Length == 0)
                return null;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(photo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await photo.CopyToAsync(stream);

            return "/uploads/" + fileName;
        }

        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}
