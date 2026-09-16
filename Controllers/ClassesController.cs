using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;

namespace School_Management_System.Controllers
{
    public class ClassesController : Controller
    {
        private const int PageSize = 6; // 3-column card grid => 2 rows per page

        private readonly ApplicationDbContext _context;

        public ClassesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }

        // GET: Classes
        public async Task<IActionResult> Index(string? searchTerm, string? gradeLevelFilter, string? sortBy, int page = 1)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            page = Math.Max(1, page);

            var query = _context.Classes
                .AsNoTracking()
                .Include(c => c.Students)
                .Include(c => c.Subjects)
                    .ThenInclude(s => s.Teacher)
                        .ThenInclude(t => t!.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = $"%{searchTerm.Trim()}%";
                query = query.Where(c =>
                    EF.Functions.Like(c.Name, term) ||
                    EF.Functions.Like(c.GradeLevel, term) ||
                    (c.Room != null && EF.Functions.Like(c.Room, term)));
            }

            if (!string.IsNullOrWhiteSpace(gradeLevelFilter))
            {
                query = query.Where(c => c.GradeLevel == gradeLevelFilter);
            }

            query = sortBy switch
            {
                "name_desc" => query.OrderByDescending(c => c.Name),
                "students" => query.OrderBy(c => c.Students.Count),
                "students_desc" => query.OrderByDescending(c => c.Students.Count),
                "subjects" => query.OrderBy(c => c.Subjects.Count),
                "subjects_desc" => query.OrderByDescending(c => c.Subjects.Count),
                _ => query.OrderBy(c => c.Name)
            };

            int totalFiltered = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)PageSize);
            if (totalPages < 1) totalPages = 1;
            page = Math.Min(page, totalPages);

            var classItems = await query
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var cardViewModels = classItems.Select(c => new ClassCardViewModel
            {
                Id = c.Id,
                Name = c.Name,
                GradeLevel = c.GradeLevel,
                Room = c.Room,
                StudentsCount = c.Students.Count,
                SubjectsCount = c.Subjects.Count,
                SubjectNames = c.Subjects.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                Teachers = c.Subjects
                    .Where(s => s.Teacher != null)
                    .Select(s => s.Teacher!)
                    .DistinctBy(t => t.Id)
                    .Select(t => new TeacherAvatarItem
                    {
                        Id = t.Id,
                        FullName = t.User.FullName,
                        ImageUrl = t.ProfilePictureUrl
                    })
                    .ToList()
            }).ToList();

            // Stat banner values (computed across ALL classes, not just the current page)
            var allStudentCount = await _context.Students.CountAsync();
            var allClassCount = await _context.Classes.CountAsync();

            var viewModel = new ClassListViewModel
            {
                Classes = cardViewModels,
                TotalClasses = allClassCount,
                TotalStudents = allStudentCount,
                UniqueSubjects = await _context.Subjects.CountAsync(),
                AvgClassSize = allClassCount > 0 ? Math.Round(allStudentCount / (double)allClassCount, 0) : 0,
                SearchTerm = searchTerm,
                GradeLevelFilter = gradeLevelFilter,
                SortBy = sortBy,
                CurrentPage = page,
                TotalPages = totalPages,
                GradeLevels = await _context.Classes
                    .AsNoTracking()
                    .Select(c => c.GradeLevel)
                    .Distinct()
                    .OrderBy(g => g)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: Classes/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .AsNoTracking()
                .Include(c => c.Students)
                    .ThenInclude(s => s.User)
                .Include(c => c.Subjects)
                    .ThenInclude(s => s.Teacher)
                        .ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
            {
                TempData["ErrorMessage"] = "Class not found.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new ClassDetailsViewModel
            {
                Id = classEntity.Id,
                Name = classEntity.Name,
                GradeLevel = classEntity.GradeLevel,
                Room = classEntity.Room,
                Description = classEntity.Description,
                StudentsCount = classEntity.Students.Count,
                SubjectsCount = classEntity.Subjects.Count,
                Students = classEntity.Students.OrderBy(s => s.User.FullName).Select(s => new StudentRowItem
                {
                    Id = s.Id,
                    StudentCode = s.StudentCode,
                    FullName = s.User.FullName,
                    Email = s.User.Email
                }).ToList(),
                ClassSubjects = classEntity.Subjects.OrderBy(s => s.Name).Select(s => new ClassSubjectRowItem
                {
                    SubjectId = s.Id,
                    SubjectName = s.Name,
                    SubjectCode = s.Code,
                    TeacherId = s.TeacherId,
                    TeacherName = s.Teacher != null ? s.Teacher.User.FullName : null,
                    TeacherImageUrl = s.Teacher?.ProfilePictureUrl
                }).ToList()
            };

            return View(viewModel);
        }

        // GET: Classes/Create
        public IActionResult Create()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            return View(new ClassFormViewModel
            {
                AvailableSubjects = GetAvailableSubjects()
            });
        }

        // POST: Classes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClassFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            // Server-side validation: class name must be unique per grade level
            var normalized = model.Name?.Trim() ?? string.Empty;
            if (await _context.Classes.AnyAsync(c => c.Name.ToLower() == normalized.ToLower()))
            {
                ModelState.AddModelError("Name", "A class with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableSubjects = GetAvailableSubjects();
                TempData["ErrorMessage"] = "Please fix the errors in the form.";
                return View(model);
            }

            var newClass = new Class
            {
                Name = normalized,
                GradeLevel = model.GradeLevel.Trim(),
                Room = model.Room?.Trim(),
                Capacity = model.Capacity,
                Description = model.Description?.Trim()
            };

            // Attach selected subjects
            if (model.SelectedSubjectIds.Any())
            {
                var subjects = await _context.Subjects
                    .Where(s => model.SelectedSubjectIds.Contains(s.Id))
                    .ToListAsync();
                newClass.Subjects = subjects;
            }

            _context.Classes.Add(newClass);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Class \"{newClass.Name}\" created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Classes/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            return View(new ClassFormViewModel
            {
                Id = classEntity.Id,
                Name = classEntity.Name,
                GradeLevel = classEntity.GradeLevel,
                Room = classEntity.Room,
                Capacity = classEntity.Capacity,
                Description = classEntity.Description,
                SelectedSubjectIds = classEntity.Subjects.Select(s => s.Id).ToList(),
                AvailableSubjects = GetAvailableSubjects()
            });
        }

        // POST: Classes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClassFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id != model.Id)
                return NotFound();

            var normalized = model.Name?.Trim() ?? string.Empty;
            if (await _context.Classes.AnyAsync(c => c.Id != id && c.Name.ToLower() == normalized.ToLower()))
            {
                ModelState.AddModelError("Name", "A class with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableSubjects = GetAvailableSubjects();
                TempData["ErrorMessage"] = "Please fix the errors in the form.";
                return View(model);
            }

            var classEntity = await _context.Classes
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            classEntity.Name = normalized;
            classEntity.GradeLevel = model.GradeLevel.Trim();
            classEntity.Room = model.Room?.Trim();
            classEntity.Capacity = model.Capacity;
            classEntity.Description = model.Description?.Trim();

            // Re-sync subject attachments
            var selectedSubjects = await _context.Subjects
                .Where(s => model.SelectedSubjectIds.Contains(s.Id))
                .ToListAsync();

            classEntity.Subjects = selectedSubjects;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Class updated successfully!";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Classes/AssignSubject/5 (attach a subject - existing or brand new - to the class)
        public async Task<IActionResult> AssignSubject(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .AsNoTracking()
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            var attachedIds = classEntity.Subjects.Select(s => s.Id).ToList();

            var viewModel = new ClassAssignSubjectViewModel
            {
                ClassId = classEntity.Id,
                ClassName = classEntity.Name,
                AvailableSubjects = await _context.Subjects
                    .AsNoTracking()
                    .Where(s => !attachedIds.Contains(s.Id))
                    .OrderBy(s => s.Name)
                    .ToListAsync(),
                AvailableTeachers = await GetTeacherOptionsAsync()
            };

            return View(viewModel);
        }

        // POST: Classes/AssignSubject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSubject(int id, ClassAssignSubjectViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id != model.ClassId)
                return NotFound();

            var classEntity = await _context.Classes
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            Subject? subject = null;

            // 1) Brand-new subject name takes precedence (find-or-create, case-insensitive)
            if (!string.IsNullOrWhiteSpace(model.NewSubjectName))
            {
                var name = model.NewSubjectName.Trim();
                subject = await _context.Subjects
                    .FirstOrDefaultAsync(s => s.Name.ToLower() == name.ToLower());

                if (subject == null)
                {
                    subject = new Subject { Name = name };
                    _context.Subjects.Add(subject);
                    await _context.SaveChangesAsync();
                }
            }
            else if (model.SubjectId.HasValue)
            {
                subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Id == model.SubjectId.Value);
            }

            if (subject == null)
            {
                ModelState.AddModelError("SubjectId", "Choose an existing subject or type a new subject name.");
            }
            else if (classEntity.Subjects.Any(s => s.Id == subject!.Id))
            {
                ModelState.AddModelError("SubjectId", $"\"{subject.Name}\" is already attached to this class.");
            }

            if (!ModelState.IsValid)
            {
                var attachedIds = classEntity.Subjects.Select(s => s.Id).ToList();

                model.ClassName = classEntity.Name;
                model.AvailableSubjects = await _context.Subjects
                    .AsNoTracking()
                    .Where(s => !attachedIds.Contains(s.Id))
                    .OrderBy(s => s.Name)
                    .ToListAsync();
                model.AvailableTeachers = await GetTeacherOptionsAsync();
                return View(model);
            }

            // Attach to the class (no-op-safe Add for a tracked many-to-many)
            classEntity.Subjects.Add(subject!);

            // Assign the teacher to the subject (if requested)
            if (model.TeacherId.HasValue && model.TeacherId.Value > 0)
            {
                subject!.TeacherId = model.TeacherId.Value;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Subject \"{subject!.Name}\" attached to {classEntity.Name} successfully!";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Classes/RemoveSubject/5 (detach a subject from the class)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSubject(int id, int subjectId)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            var subject = classEntity.Subjects.FirstOrDefault(s => s.Id == subjectId);
            if (subject == null)
            {
                TempData["ErrorMessage"] = "This subject is not attached to the class.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var subjectName = subject.Name;

            // Remove timetable slots that reference this exact class-subject pair
            var slots = await _context.Timetables
                .Where(t => t.ClassId == id && t.SubjectId == subjectId)
                .ToListAsync();
            _context.Timetables.RemoveRange(slots);

            classEntity.Subjects.Remove(subject);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Subject \"{subjectName}\" removed from {classEntity.Name}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Classes/Delete/5 (confirmation page)
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .AsNoTracking()
                .Include(c => c.Students)
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return NotFound();

            return View(classEntity);
        }

        // POST: Classes/DeleteConfirmed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var classEntity = await _context.Classes
                .Include(c => c.Students)
                .Include(c => c.Subjects)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
            {
                TempData["ErrorMessage"] = "Class not found.";
                return RedirectToAction(nameof(Index));
            }

            // Safety: unassign students first instead of silently breaking their profiles
            if (classEntity.Students.Any())
            {
                TempData["ErrorMessage"] = $"Cannot delete \"{classEntity.Name}\" - {classEntity.Students.Count} student(s) are still assigned to it. Reassign them first.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            // Remove timetable slots that reference this class
            var slots = await _context.Timetables
                .Where(t => t.ClassId == id)
                .ToListAsync();
            _context.Timetables.RemoveRange(slots);

            // Detach subjects (many-to-many join rows are removed automatically)
            classEntity.Subjects.Clear();

            _context.Classes.Remove(classEntity);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Class \"{classEntity.Name}\" deleted successfully!";
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private List<Subject> GetAvailableSubjects()
        {
            return _context.Subjects
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToList();
        }

        private async Task<List<TeacherOptionItem>> GetTeacherOptionsAsync()
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .OrderBy(t => t.User.FullName)
                .Select(t => new TeacherOptionItem
                {
                    Id = t.Id,
                    FullName = t.User.FullName,
                    Specialization = t.Specialization
                })
                .ToListAsync();
        }
    }
}
