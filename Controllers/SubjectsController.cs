using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;

namespace School_Management_System.Controllers
{
    public class SubjectsController : Controller
    {
        private const int PageSize = 8;

        private readonly ApplicationDbContext _context;

        public SubjectsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }

        // GET: Subjects
        public async Task<IActionResult> Index(string? searchTerm, string? teacherFilter, string? sortBy, int page = 1)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            page = Math.Max(1, page);

            var query = _context.Subjects
                .AsNoTracking()
                .Include(s => s.Teacher)
                    .ThenInclude(t => t!.User)
                .Include(s => s.Classes)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = $"%{searchTerm.Trim()}%";
                query = query.Where(s =>
                    EF.Functions.Like(s.Name, term) ||
                    (s.Code != null && EF.Functions.Like(s.Code, term)));
            }

            if (!string.IsNullOrWhiteSpace(teacherFilter))
            {
                query = teacherFilter == "__none__"
                    ? query.Where(s => s.TeacherId == null)
                    : query.Where(s => s.Teacher != null && s.Teacher.User.FullName == teacherFilter);
            }

            query = sortBy switch
            {
                "name_desc" => query.OrderByDescending(s => s.Name),
                "credits" => query.OrderBy(s => s.Credits),
                "credits_desc" => query.OrderByDescending(s => s.Credits),
                "teacher" => query.OrderBy(s => s.Teacher != null ? s.Teacher.User.FullName : ""),
                _ => query.OrderBy(s => s.Name)
            };

            int totalFiltered = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)PageSize);
            if (totalPages < 1) totalPages = 1;
            page = Math.Min(page, totalPages);

            var subjectItems = await query
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var rowViewModels = subjectItems.Select(s => new SubjectRowViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Code = s.Code,
                Credits = s.Credits,
                TeacherId = s.TeacherId,
                TeacherName = s.Teacher != null ? s.Teacher.User.FullName : null,
                TeacherImage = s.Teacher != null
                    ? (!string.IsNullOrEmpty(s.Teacher.ProfilePictureUrl) ? s.Teacher.ProfilePictureUrl : "/images/default-avatar.png")
                    : null,
                ClassNames = s.Classes.OrderBy(c => c.Name).Select(c => c.Name).ToList()
            }).ToList();

            // Stat banner values (computed across ALL subjects)
            var viewModel = new SubjectListViewModel
            {
                Subjects = rowViewModels,
                TotalSubjects = await _context.Subjects.CountAsync(),
                TotalCredits = await _context.Subjects.SumAsync(s => s.Credits),
                AssignedTeachers = await _context.Teachers.CountAsync(t => t.Subjects.Any()),
                ClassAssignments = await _context.Classes.SelectMany(c => c.Subjects).CountAsync(),
                SearchTerm = searchTerm,
                TeacherFilter = teacherFilter,
                SortBy = sortBy,
                CurrentPage = page,
                TotalPages = totalPages,
                TeacherNames = await _context.Teachers
                    .AsNoTracking()
                    .Include(t => t.User)
                    .OrderBy(t => t.User.FullName)
                    .Select(t => t.User.FullName)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: Subjects/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var subject = await _context.Subjects
                .AsNoTracking()
                .Include(s => s.Teacher)
                    .ThenInclude(t => t!.User)
                .Include(s => s.Classes)
                .Include(s => s.Grades)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subject == null)
            {
                TempData["ErrorMessage"] = "Subject not found.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AverageScore = subject.Grades.Any()
                ? Math.Round(subject.Grades.Average(g => g.Score), 1)
                : (double?)null;
            ViewBag.GradesCount = subject.Grades.Count;

            return View(subject);
        }

        // GET: Subjects/Create
        public async Task<IActionResult> Create()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            await PopulateTeacherDropdownAsync();

            return View(new SubjectFormViewModel());
        }

        // POST: Subjects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SubjectFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var normalized = model.Name?.Trim() ?? string.Empty;
            if (await _context.Subjects.AnyAsync(s => s.Name.ToLower() == normalized.ToLower()))
            {
                ModelState.AddModelError("Name", "A subject with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateTeacherDropdownAsync();
                TempData["ErrorMessage"] = "Please fix the errors in the form.";
                return View(model);
            }

            var newSubject = new Subject
            {
                Name = normalized,
                Code = string.IsNullOrWhiteSpace(model.Code) ? null : model.Code!.Trim().ToUpper(),
                Credits = model.Credits,
                Description = model.Description?.Trim(),
                TeacherId = model.TeacherId
            };

            _context.Subjects.Add(newSubject);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Subject \"{newSubject.Name}\" created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Subjects/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var subject = await _context.Subjects
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subject == null)
                return NotFound();

            await PopulateTeacherDropdownAsync();

            return View(new SubjectFormViewModel
            {
                Id = subject.Id,
                Name = subject.Name,
                Code = subject.Code,
                Credits = subject.Credits,
                Description = subject.Description,
                TeacherId = subject.TeacherId
            });
        }

        // POST: Subjects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SubjectFormViewModel model)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id != model.Id)
                return NotFound();

            var normalized = model.Name?.Trim() ?? string.Empty;
            if (await _context.Subjects.AnyAsync(s => s.Id != id && s.Name.ToLower() == normalized.ToLower()))
            {
                ModelState.AddModelError("Name", "A subject with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateTeacherDropdownAsync();
                TempData["ErrorMessage"] = "Please fix the errors in the form.";
                return View(model);
            }

            var subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Id == id);
            if (subject == null)
                return NotFound();

            subject.Name = normalized;
            subject.Code = string.IsNullOrWhiteSpace(model.Code) ? null : model.Code!.Trim().ToUpper();
            subject.Credits = model.Credits;
            subject.Description = model.Description?.Trim();
            subject.TeacherId = model.TeacherId;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Subject updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Subjects/Delete/5 (confirmation page)
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var subject = await _context.Subjects
                .AsNoTracking()
                .Include(s => s.Teacher)
                    .ThenInclude(t => t!.User)
                .Include(s => s.Classes)
                .Include(s => s.Grades)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subject == null)
                return NotFound();

            return View(subject);
        }

        // POST: Subjects/DeleteConfirmed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var subject = await _context.Subjects
                .Include(s => s.Classes)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subject == null)
            {
                TempData["ErrorMessage"] = "Subject not found.";
                return RedirectToAction(nameof(Index));
            }

            // Safety: never break grade records that reference the subject.
            if (await _context.Grades.AnyAsync(g => g.SubjectId == id))
            {
                TempData["ErrorMessage"] = $"Cannot delete \"{subject.Name}\" - student grades are linked to it.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            // Remove timetable slots that reference the subject
            var slots = await _context.Timetables
                .Where(t => t.SubjectId == id)
                .ToListAsync();
            _context.Timetables.RemoveRange(slots);

            // Detach from classes (many-to-many join rows are removed automatically)
            subject.Classes.Clear();

            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Subject \"{subject.Name}\" deleted successfully!";
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private async Task PopulateTeacherDropdownAsync()
        {
            ViewBag.AvailableTeachers = await _context.Teachers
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
