using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace School_Management_System.Controllers
{
    public class GradesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GradesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? subjectId, int? classId)
        {
            string userRole = HttpContext.Session.GetString("UserRole") ?? "";
            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            if (userRole == "Student")
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);
                if (student == null) return NotFound();
                return RedirectToAction(nameof(ReportCard), new { id = student.Id });
            }

            if (userRole == "Parent")
            {
                var parent = await _context.Parents.Include(p => p.Students).FirstOrDefaultAsync(p => p.UserId == userId);
                var firstStudent = parent?.Students.FirstOrDefault();
                if (firstStudent == null) return Content("No linked student found for this parent account.");
                return RedirectToAction(nameof(ReportCard), new { id = firstStudent.Id });
            }

            var subjects = await _context.Subjects.Include(s => s.Teacher).ThenInclude(t => t.User).AsNoTracking().ToListAsync();
            ViewBag.Subjects = subjects;

            var classes = await _context.Classes.AsNoTracking().ToListAsync();
            ViewBag.Classes = classes;

            if (!subjectId.HasValue && subjects.Any())
            {
                subjectId = subjects.First().Id;
            }

            if (!subjectId.HasValue)
            {
                return View(new GradeEntryViewModel());
            }

            var selectedSubject = await _context.Subjects
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == subjectId.Value);

            if (selectedSubject == null) return NotFound();

            var studentsQuery = _context.Students.Include(s => s.User).AsNoTracking();
            if (classId.HasValue && classId.Value > 0)
            {
                studentsQuery = studentsQuery.Where(s => s.ClassId == classId.Value);
            }

            var studentsInSchool = await studentsQuery.ToListAsync();

            var existingGrades = await _context.Grades
                .Where(g => g.SubjectId == subjectId.Value)
                .ToListAsync();

            var rows = studentsInSchool.Select(s => {
                var grade = existingGrades.FirstOrDefault(g => g.StudentId == s.Id);
                return new StudentGradeRow
                {
                    StudentId = s.Id,
                    StudentCode = s.StudentCode,
                    FullName = s.User?.FullName ?? "N/A",
                    Score = grade?.Score ?? 0.0,
                    LetterGrade = grade?.LetterGrade ?? "-"
                };
            }).ToList();

            double avgScore = rows.Any(r => r.Score > 0) ? Math.Round(rows.Where(r => r.Score > 0).Average(r => r.Score), 1) : 0.0;
            int passCount = rows.Count(r => r.Score >= 50.0);
            int passRate = rows.Any() ? (int)Math.Round((double)passCount / rows.Count * 100.0) : 0;

            // Dynamically calculate Top Grade from current rows
            string topGradeLetter = "-";
            if (rows.Any(r => r.Score > 0))
            {
                var maxScore = rows.Max(r => r.Score);
                topGradeLetter = maxScore switch
                {
                    >= 90 => "A+",
                    >= 80 => "B",
                    >= 70 => "C",
                    >= 60 => "D",
                    _ => "F"
                };
            }

            var viewModel = new GradeEntryViewModel
            {
                SubjectId = selectedSubject.Id,
                SubjectName = selectedSubject.Name,
                Students = rows,
                SelectedClassId = classId ?? 0,
                AverageScore = avgScore,
                PassRatePercentage = passRate,
                TopGrade = topGradeLetter
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveGrades(GradeEntryViewModel model)
        {
            string userRole = HttpContext.Session.GetString("UserRole") ?? "";
            if (userRole != "Admin" && userRole != "Teacher")
                return RedirectToAction("Login", "Account");

            foreach (var item in model.Students)
            {
                var existingGrade = await _context.Grades
                    .FirstOrDefaultAsync(g => g.StudentId == item.StudentId && g.SubjectId == model.SubjectId);

                string letter = item.Score switch
                {
                    >= 90 => "A+",
                    >= 80 => "B",
                    >= 70 => "C",
                    >= 60 => "D",
                    _ => "F"
                };

                if (existingGrade != null)
                {
                    existingGrade.Score = item.Score;
                    existingGrade.LetterGrade = letter;
                    _context.Update(existingGrade);
                }
                else
                {
                    var newGrade = new Grade
                    {
                        StudentId = item.StudentId,
                        SubjectId = model.SubjectId,
                        Score = item.Score,
                        LetterGrade = letter
                    };
                    _context.Grades.Add(newGrade);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Grades updated successfully!";
            return RedirectToAction(nameof(Index), new { subjectId = model.SubjectId, classId = model.SelectedClassId });
        }

        public async Task<IActionResult> ReportCardList(string searchString, int? classId)
        {
            var classes = await _context.Classes.AsNoTracking().ToListAsync();
            ViewBag.Classes = classes;

            var studentsQuery = _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .AsNoTracking();

            if (!string.IsNullOrEmpty(searchString))
            {
                studentsQuery = studentsQuery.Where(s => (s.User != null && s.User.FullName.Contains(searchString)) || s.StudentCode.Contains(searchString));
            }

            if (classId.HasValue && classId.Value > 0)
            {
                studentsQuery = studentsQuery.Where(s => s.ClassId == classId.Value);
            }

            var students = await studentsQuery.ToListAsync();
            ViewBag.SelectedClassId = classId;
            ViewBag.SearchString = searchString;

            return View(students);
        }

        public async Task<IActionResult> ReportCard(int id)
        {
            var student = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .Include(s => s.Grades)
                    .ThenInclude(g => g.Subject)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null) return NotFound();

            var gradeDetails = student.Grades
                .GroupBy(g => g.SubjectId)
                .Select(group => {
                    double avgScore = group.Average(g => g.Score);
                    string subName = group.First().Subject?.Name ?? "General";
                    string letter = avgScore >= 90 ? "A+" : avgScore >= 80 ? "B" : avgScore >= 70 ? "C" : avgScore >= 60 ? "D" : "F";

                    return new SubjectGradeDetail
                    {
                        SubjectName = subName,
                        Score = Math.Round(avgScore, 1),
                        LetterGrade = letter
                    };
                }).ToList();

            double totalScore = gradeDetails.Sum(g => g.Score);
            double maxPossible = gradeDetails.Count * 100.0;
            double percentage = maxPossible > 0 ? Math.Round((totalScore / maxPossible) * 100.0, 1) : 0.0;
            bool isPassing = percentage >= 50.0;

            string overallLetter = percentage switch
            {
                >= 90 => "A+",
                >= 80 => "B",
                >= 70 => "C",
                >= 60 => "D",
                _ => "F"
            };

            var viewModel = new ReportCardViewModel
            {
                StudentName = student.User?.FullName ?? "N/A",
                StudentCode = student.StudentCode,
                ClassName = student.Class?.Name ?? "Unassigned",
                Subjects = gradeDetails,
                TotalScore = totalScore,
                MaxPossibleScore = maxPossible,
                Percentage = percentage,
                OverallGrade = overallLetter,
                IsPassing = isPassing
            };

            return View(viewModel);
        }
    }
}