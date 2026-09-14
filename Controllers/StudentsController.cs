using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.ViewModels;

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
            return HttpContext.Session.GetString("UserRole") == "Admin" || User.IsInRole("Admin");
        }

        public async Task<IActionResult> Index(
            string? searchTerm,
            int? selectedClassId,
            string? selectedGradeLevel,
            string? selectedStatus,
            string? sortBy,
            int page = 1)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            int pageSize = 8;
            page = Math.Max(1, page);

            // 1. Build Base Queryable (Deferred Execution)
            var baseQuery = _context.Students.AsNoTracking().AsQueryable();

            // 2. Search Filter (Name, Email, Student Code)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = $"%{searchTerm.Trim()}%";
                baseQuery = baseQuery.Where(s =>
                    EF.Functions.Like(s.User.FullName, term) ||
                    EF.Functions.Like(s.User.Email, term) ||
                    EF.Functions.Like(s.StudentCode, term));
            }

            // 3. Class Filter
            if (selectedClassId.HasValue && selectedClassId.Value > 0)
            {
                baseQuery = baseQuery.Where(s => s.ClassId == selectedClassId.Value);
            }

            // 4. Grade / Year Level Filter
            if (!string.IsNullOrWhiteSpace(selectedGradeLevel))
            {
                baseQuery = baseQuery.Where(s => s.Class != null && s.Class.GradeLevel == selectedGradeLevel);
            }

            // 5. Status Filter
            if (!string.IsNullOrWhiteSpace(selectedStatus))
            {
                bool isActive = selectedStatus.Trim().Equals("active", StringComparison.OrdinalIgnoreCase);
                baseQuery = baseQuery.Where(s => s.User.IsActive == isActive);
            }

            // 6. Sorting Options
            baseQuery = sortBy switch
            {
                "code" => baseQuery.OrderBy(s => s.StudentCode),
                "code_desc" => baseQuery.OrderByDescending(s => s.StudentCode),
                "name_desc" => baseQuery.OrderByDescending(s => s.User.FullName),
                _ => baseQuery.OrderBy(s => s.User.FullName)
            };

            // 7. Pagination Logic
            int totalFiltered = await baseQuery.CountAsync();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)pageSize);
            if (totalPages < 1) totalPages = 1;
            page = Math.Min(page, totalPages);

            // 8. Projection Directly in SQL Server
            var studentItems = await baseQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new StudentViewModel
                {
                    Id = s.Id,
                    StudentCode = s.StudentCode,
                    FullName = s.User.FullName,
                    Email = s.User.Email,
                    Phone = s.User.Phone,
                    ClassName = s.Class != null ? s.Class.Name : "Unassigned",
                    Gpa = s.Grades.Any()
                        ? Math.Round(s.Grades.Average(g => (double)g.Score) / 25.0, 2)
                        : 0.0,
                    AttendancePercentage = s.Attendances.Any()
                        ? Math.Round((double)s.Attendances.Count(a => a.IsPresent) / s.Attendances.Count() * 100.0, 0)
                        : 0.0,
                    IsActive = s.User.IsActive
                })
                .ToListAsync();

            // 9. Metric Summaries Calculated via DB Queries
            int totalStudents = await _context.Students.CountAsync();
            int activeStudents = await _context.Students.CountAsync(s => s.User.IsActive);
            int inactiveStudents = totalStudents - activeStudents;

            double avgGpa = await _context.Grades.AnyAsync()
                ? Math.Round(await _context.Grades.AverageAsync(g => (double)g.Score) / 25.0, 2)
                : 0.0;

            // 10. Fetch Dropdown Data
            var classesList = await _context.Classes
                .AsNoTracking()
                .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
                .ToListAsync();

            var availableGradeLevels = await _context.Classes
                .AsNoTracking()
                .Where(c => !string.IsNullOrEmpty(c.GradeLevel))
                .Select(c => c.GradeLevel!)
                .Distinct()
                .OrderBy(g => g)
                .ToListAsync();

            // 11. Populate View Model
            var viewModel = new StudentListViewModel
            {
                Students = studentItems,
                SearchTerm = searchTerm,
                SelectedClassId = selectedClassId,
                SelectedGradeLevel = selectedGradeLevel,
                SelectedStatus = selectedStatus,
                SortBy = sortBy,
                TotalStudents = totalStudents,
                ActiveStudents = activeStudents,
                InactiveStudents = inactiveStudents,
                AverageGpa = avgGpa,
                CurrentPage = page,
                TotalPages = totalPages,
                Classes = classesList,
                GradeLevels = availableGradeLevels
            };

            return View(viewModel);
        }

        // GET: Students/Details/5
        // GET: Students/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var student = await _context.Students
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.Class)
                .Include(s => s.Parent)
                    .ThenInclude(p => p.User)
                .Include(s => s.Grades)
                    .ThenInclude(g => g.Subject)
                .Include(s => s.Attendances)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            // Calculate Attendance Statistics
            int totalDays = student.Attendances.Count;
            int daysPresent = student.Attendances.Count(a => a.IsPresent);
            int daysAbsent = totalDays - daysPresent;
            double attendancePct = totalDays > 0
                ? Math.Round((double)daysPresent / totalDays * 100.0, 1)
                : 100.0;

            // Map Grades
            var gradeItems = student.Grades.Select(g => new SubjectGradeItem
            {
                SubjectName = g.Subject?.Name ?? "General Subject",
                ExamScore = (double)g.Score,
                MaxScore = 100,
                GradeLetter = g.Score >= 90 ? "A" : g.Score >= 80 ? "B" : g.Score >= 70 ? "C" : g.Score >= 60 ? "D" : "F"
            }).ToList();

            double avgGpa = gradeItems.Any()
                ? Math.Round(gradeItems.Average(g => g.ExamScore) / 25.0, 2)
                : 0.0;

            var viewModel = new StudentDetailsViewModel
            {
                Id = student.Id,
                StudentCode = student.StudentCode,
                FullName = student.User?.FullName ?? "N/A",
                Email = student.User?.Email ?? "N/A",
                Phone = student.User?.Phone ?? "N/A",
                IsActive = student.User?.IsActive ?? true,

                // Exact mapping from your Student model
                BirthDate = student.DateOfBirth,

                // Parent Navigation Mapping
                GuardianName = student.Parent?.User?.FullName ?? "N/A",
                GuardianPhone = student.Parent?.User?.Phone ?? "N/A",

                ClassName = student.Class?.Name ?? "Unassigned",
                GradeLevel = student.Class?.GradeLevel ?? "N/A",

                // Default fallbacks for schema properties not present in entities
                NationalId = "N/A",
                PhotoUrl = null,

                TotalDays = totalDays,
                DaysPresent = daysPresent,
                DaysAbsent = daysAbsent,
                AttendancePercentage = attendancePct,

                Grades = gradeItems,
                OverallGpa = avgGpa,
                Notes = new List<TeacherNoteItem>()
            };

            return View(viewModel);
        }


        // GET: Students/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var student = await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            var availableClasses = await _context.Classes
                .AsNoTracking()
                .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
                .ToListAsync();

            var viewModel = new EditStudentViewModel
            {
                Id = student.Id,
                UserId = student.UserId,
                FullName = student.User?.FullName ?? string.Empty,
                Email = student.User?.Email ?? string.Empty,
                Phone = student.User?.Phone ?? string.Empty,
                ClassId = student.ClassId,
                DateOfBirth = student.DateOfBirth,
                IsActive = student.User?.IsActive ?? true,
                AvailableClasses = availableClasses
            };

            return View(viewModel);
        }

        // POST: Students/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditStudentViewModel model)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            if (id != model.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var student = await _context.Students
                        .Include(s => s.User)
                        .FirstOrDefaultAsync(s => s.Id == id);

                    if (student == null)
                        return NotFound();

                    // 1. Update User Properties
                    if (student.User != null)
                    {
                        student.User.FullName = model.FullName.Trim();
                        student.User.Email = model.Email.Trim();
                        student.User.Phone = model.Phone?.Trim() ?? string.Empty;
                        student.User.IsActive = model.IsActive;
                    }

                    // 2. Update Student Properties
                    student.ClassId = model.ClassId;
                    student.DateOfBirth = model.DateOfBirth;

                    _context.Update(student);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Student profile updated successfully!";
                    return RedirectToAction(nameof(Details), new { id = student.Id });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Students.Any(e => e.Id == model.Id))
                        return NotFound();
                    else
                        throw;
                }
            }

            // Repopulate dropdown if validation fails
            model.AvailableClasses = await _context.Classes
                .AsNoTracking()
                .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
                .ToListAsync();

            return View(model);
        }
    }
}