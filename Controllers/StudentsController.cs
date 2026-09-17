using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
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

            var baseQuery = _context.Students.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = $"%{searchTerm.Trim()}%";
                baseQuery = baseQuery.Where(s =>
                  EF.Functions.Like(s.User.FullName, term) ||
                  EF.Functions.Like(s.User.Email, term) ||
                  EF.Functions.Like(s.StudentCode, term));
            }

            if (selectedClassId.HasValue && selectedClassId.Value > 0)
            {
                baseQuery = baseQuery.Where(s => s.ClassId == selectedClassId.Value);
            }

            if (!string.IsNullOrWhiteSpace(selectedGradeLevel))
            {
                baseQuery = baseQuery.Where(s => s.Class != null && s.Class.GradeLevel == selectedGradeLevel);
            }

            if (!string.IsNullOrWhiteSpace(selectedStatus))
            {
                bool isActive = selectedStatus.Trim().Equals("active", StringComparison.OrdinalIgnoreCase);
                baseQuery = baseQuery.Where(s => s.User.IsActive == isActive);
            }

            baseQuery = sortBy switch
            {
                "code" => baseQuery.OrderBy(s => s.StudentCode),
                "code_desc" => baseQuery.OrderByDescending(s => s.StudentCode),
                "name_desc" => baseQuery.OrderByDescending(s => s.User.FullName),
                _ => baseQuery.OrderBy(s => s.User.FullName)
            };

            int totalFiltered = await baseQuery.CountAsync();
            int totalPages = (int)Math.Ceiling(totalFiltered / (double)pageSize);
            if (totalPages < 1) totalPages = 1;
            page = Math.Min(page, totalPages);

            var studentsFromDb = await baseQuery
              .Skip((page - 1) * pageSize)
              .Take(pageSize)
              .Include(s => s.Grades)
              .Include(s => s.Attendances)
              .Include(s => s.Class)
              .Include(s => s.User)
              .ToListAsync();

            var studentItems = studentsFromDb.Select(s => {
                double calculatedGpa = 0.0;
                if (s.Grades != null && s.Grades.Any())
                {
                    var subjectTotals = s.Grades.GroupBy(g => g.SubjectId).Select(g => g.Sum(x => (double)x.Score)).ToList();
                    if (subjectTotals.Any())
                    {
                        double avgSubjectScore = subjectTotals.Average();
                        calculatedGpa = Math.Round(avgSubjectScore / 25.0, 2);
                    }
                }

                double attendancePct = s.Attendances != null && s.Attendances.Any()
                  ? Math.Round((double)s.Attendances.Count(a => a.IsPresent) / s.Attendances.Count() * 100.0, 0)
                  : 0.0;

                return new StudentViewModel
                {
                    Id = s.Id,
                    StudentCode = s.StudentCode,
                    FullName = s.User?.FullName ?? "N/A",
                    Email = s.User?.Email ?? "N/A",
                    Phone = s.User?.Phone ?? "N/A",
                    ClassName = s.Class != null ? s.Class.Name : "Unassigned",
                    Gpa = calculatedGpa,
                    AttendancePercentage = attendancePct,
                    IsActive = s.User?.IsActive ?? true
                };
            }).ToList();

            int totalStudents = await _context.Students.CountAsync();
            int activeStudents = await _context.Students.CountAsync(s => s.User.IsActive);
            int inactiveStudents = totalStudents - activeStudents;

            double avgGpa = 0.0;
            var allGrades = await _context.Grades.AsNoTracking().ToListAsync();
            if (allGrades.Any())
            {
                var overallSubjectTotals = allGrades.GroupBy(g => new { g.StudentId, g.SubjectId })
                  .Select(g => g.Sum(x => (double)x.Score))
                  .ToList();
                if (overallSubjectTotals.Any())
                {
                    avgGpa = Math.Round(overallSubjectTotals.Average() / 25.0, 2);
                }
            }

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

            int totalDays = student.Attendances.Count;
            int daysPresent = student.Attendances.Count(a => a.IsPresent);
            int daysAbsent = totalDays - daysPresent;
            double attendancePct = totalDays > 0
              ? Math.Round((double)daysPresent / totalDays * 100.0, 1)
              : 100.0;

            var gradeItems = student.Grades
                .GroupBy(g => g.SubjectId)
                .Select(group => {
                    double totalScore = group.Sum(g => (double)g.Score);
                    string subName = group.First().Subject?.Name ?? "General Subject";
                    return new SubjectGradeItem
                    {
                        SubjectName = subName,
                        ExamName = "Combined (Mid 40 + Final 60)",
                        ExamScore = Math.Round(totalScore, 1),
                        MaxScore = 100,
                        GradeLetter = totalScore >= 90 ? "A+" : totalScore >= 80 ? "B" : totalScore >= 70 ? "C" : totalScore >= 60 ? "D" : "F"
                    };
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
                BirthDate = student.DateOfBirth,
                GuardianName = student.Parent?.User?.FullName ?? "N/A",
                GuardianPhone = student.Parent?.User?.Phone ?? "N/A",
                ClassName = student.Class?.Name ?? "Unassigned",
                GradeLevel = student.Class?.GradeLevel ?? "N/A",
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

        // GET: Students/Create
        public async Task<IActionResult> Create()
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            var availableClasses = await _context.Classes
              .AsNoTracking()
              .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
              .ToListAsync();

            var viewModel = new CreateStudentViewModel
            {
                AvailableClasses = availableClasses,
                DateOfBirth = DateTime.Today.AddYears(-15)
            };

            return View(viewModel);
        }
        // AJAX: Students/CheckEmail
        [HttpGet]
        public async Task<IActionResult> CheckEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Json(new { exists = false, validStudentCandidate = false, message = "Please enter an email address." });

            string trimmed = email.Trim().ToLower();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == trimmed);

            if (user == null)
            {
                return Json(new
                {
                    exists = false,
                    validStudentCandidate = false,
                    message = "This email is not registered in the system database."
                });
            }

            // RESTRICTION CHECK: Non-student role detected
            if (user.RoleId != 3)
            {
                string roleName = user.RoleId == 4 ? "Parent" : user.RoleId == 2 ? "Teacher" : user.RoleId == 1 ? "Admin" : "Non-student";
                return Json(new
                {
                    exists = true,
                    validStudentCandidate = false,
                    isWrongRole = true, // Flag for the frontend warning banner
                    message = $"Action blocked: This account belongs to a '{roleName}'. Only users registered with a Student role can be added here."
                });
            }

            // Check if already registered as a student
            bool isAlreadyStudent = await _context.Students.AnyAsync(s => s.UserId == user.Id);
            if (isAlreadyStudent)
            {
                return Json(new
                {
                    exists = true,
                    validStudentCandidate = false,
                    message = "This student is already registered in the students list!"
                });
            }

            return Json(new
            {
                exists = true,
                validStudentCandidate = true,
                fullName = user.FullName,
                phone = user.Phone,
                message = "Valid student account found and eligible to be added!"
            });
        }

        // POST: Students/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateStudentViewModel model)
        {
            if (!IsAdminLoggedIn())
                return RedirectToAction("Login", "Account");

            string trimmedEmail = model.Email?.Trim().ToLower() ?? string.Empty;

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == trimmedEmail);

            if (existingUser == null)
            {
                ModelState.AddModelError("Email", "This email is not registered in the system.");
            }
            else if (existingUser.RoleId != 3) // Enforce Student Role ID check on POST
            {
                ModelState.AddModelError("Email", "Only users with a Student role can be added to the students list.");
            }
            else
            {
                bool isAlreadyStudent = await _context.Students.AnyAsync(s => s.UserId == existingUser.Id);
                if (isAlreadyStudent)
                {
                    ModelState.AddModelError("Email", "This student is already registered in the students list!");
                }
            }

            if (ModelState.IsValid && existingUser != null)
            {
                int userId = existingUser.Id;
                int? parentId = null;

                // Optional Guardian creation if provided
                if (!string.IsNullOrWhiteSpace(model.GuardianName))
                {
                    var passwordHasher = new PasswordHasher<User>();
                    var parentUser = new User
                    {
                        FullName = model.GuardianName.Trim(),
                        Phone = model.GuardianPhone?.Trim() ?? string.Empty,
                        RoleId = 4, // Parent Role
                        Email = $"guardian_{Guid.NewGuid().ToString().Substring(0, 6)}@school.com",
                        CreatedAt = DateTime.Now,
                        IsActive = true
                    };
                    parentUser.PasswordHash = passwordHasher.HashPassword(parentUser, "DefaultPassword123!");

                    _context.Users.Add(parentUser);
                    await _context.SaveChangesAsync();

                    var parent = new Parent { UserId = parentUser.Id };
                    _context.Parents.Add(parent);
                    await _context.SaveChangesAsync();

                    parentId = parent.Id;
                }

                var student = new Student
                {
                    UserId = userId,
                    ClassId = model.ClassId,
                    DateOfBirth = model.DateOfBirth,
                    StudentCode = $"STU-{DateTime.Now.Year}-{userId:D3}",
                    ParentId = parentId
                };

                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Student added successfully!";
                return RedirectToAction(nameof(Index));
            }

            model.AvailableClasses = await _context.Classes
              .AsNoTracking()
              .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
              .ToListAsync();

            return View(model);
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
              .Include(s => s.Parent)
                .ThenInclude(p => p.User)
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
                GuardianName = student.Parent?.User?.FullName ?? string.Empty,
                GuardianPhone = student.Parent?.User?.Phone ?? string.Empty,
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
                      .Include(s => s.Parent)
                        .ThenInclude(p => p.User)
                      .FirstOrDefaultAsync(s => s.Id == id);

                    if (student == null)
                        return NotFound();

                    if (student.User != null)
                    {
                        student.User.FullName = model.FullName.Trim();
                        student.User.Email = model.Email.Trim();
                        student.User.Phone = model.Phone?.Trim() ?? string.Empty;
                        student.User.IsActive = model.IsActive;
                    }

                    student.ClassId = model.ClassId;
                    student.DateOfBirth = model.DateOfBirth;

                    if (student.Parent != null && student.Parent.User != null)
                    {
                        student.Parent.User.FullName = model.GuardianName?.Trim() ?? string.Empty;
                        student.Parent.User.Phone = model.GuardianPhone?.Trim() ?? string.Empty;
                    }
                    else if (!string.IsNullOrWhiteSpace(model.GuardianName))
                    {
                        var passwordHasher = new PasswordHasher<User>();
                        var parentUser = new User
                        {
                            FullName = model.GuardianName.Trim(),
                            Phone = model.GuardianPhone?.Trim() ?? string.Empty,
                            RoleId = 4,
                            Email = $"guardian_{Guid.NewGuid().ToString().Substring(0, 6)}@school.com",
                            CreatedAt = DateTime.Now,
                            IsActive = true
                        };
                        parentUser.PasswordHash = passwordHasher.HashPassword(parentUser, "DefaultPassword123!");

                        _context.Users.Add(parentUser);
                        await _context.SaveChangesAsync();

                        var parent = new Parent { UserId = parentUser.Id };
                        _context.Parents.Add(parent);
                        await _context.SaveChangesAsync();

                        student.ParentId = parent.Id;
                    }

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

            model.AvailableClasses = await _context.Classes
              .AsNoTracking()
              .Select(c => new ClassDropdownItem { Id = c.Id, Name = c.Name })
              .ToListAsync();

            return View(model);
        }
    }
}