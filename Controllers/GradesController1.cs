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

        public async Task<IActionResult> Index(int? subjectId, int? classId, string? examName)
        {
            string userRole = HttpContext.Session.GetString("UserRole") ?? "";
            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            if (string.IsNullOrEmpty(userRole))
                return RedirectToAction("Login", "Account");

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

            if (userRole != "Admin" && userRole != "Teacher")
                return RedirectToAction("Login", "Account");

            var subjects = await _context.Subjects.Include(s => s.Teacher).ThenInclude(t => t.User).AsNoTracking().ToListAsync();
            ViewBag.Subjects = subjects;

            var classes = await _context.Classes.AsNoTracking().ToListAsync();
            ViewBag.Classes = classes;

            ViewBag.ExamNames = new List<string> { "Midterm", "Final" };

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

            string targetExamName = string.IsNullOrEmpty(examName) ? "Midterm" : examName;

            var studentsQuery = _context.Students.Include(s => s.User).AsNoTracking();
            if (classId.HasValue && classId.Value > 0)
            {
                studentsQuery = studentsQuery.Where(s => s.ClassId == classId.Value);
            }

            var studentsInSchool = await studentsQuery.ToListAsync();

            // Support both "Midterm" / "Midterm Exam" and "Final" / "Final Exam" database seed variations
            var existingGrades = await _context.Grades
                .Where(g => g.SubjectId == subjectId.Value && (g.ExamName == targetExamName || g.ExamName == targetExamName + " Exam"))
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
            double maxScoreLimit = targetExamName.Equals("Midterm", StringComparison.OrdinalIgnoreCase) ? 40.0 : 60.0;
            int passCount = rows.Count(r => r.Score >= (maxScoreLimit * 0.5));
            int passRate = rows.Any() ? (int)Math.Round((double)passCount / rows.Count * 100.0) : 0;

            string topGradeLetter = "-";
            if (rows.Any(r => r.Score > 0))
            {
                var maxScore = rows.Max(r => r.Score);
                double pct = (maxScore / maxScoreLimit) * 100.0;
                topGradeLetter = pct switch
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
                SelectedExamName = targetExamName,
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

            string targetExamName = string.IsNullOrEmpty(model.SelectedExamName) ? "Midterm" : model.SelectedExamName;
            double maxScoreForExam = targetExamName.Equals("Midterm", StringComparison.OrdinalIgnoreCase) ? 40.0 : 60.0;

            foreach (var item in model.Students)
            {
                double percentage = maxScoreForExam > 0 ? (item.Score / maxScoreForExam) * 100.0 : 0.0;
                string letter = percentage switch
                {
                    >= 90 => "A+",
                    >= 80 => "B",
                    >= 70 => "C",
                    >= 60 => "D",
                    _ => "F"
                };

                var existingGrade = await _context.Grades
                    .FirstOrDefaultAsync(g => g.StudentId == item.StudentId && g.SubjectId == model.SubjectId && (g.ExamName == targetExamName || g.ExamName == targetExamName + " Exam"));

                if (existingGrade != null)
                {
                    existingGrade.Score = item.Score;
                    existingGrade.LetterGrade = letter;
                    existingGrade.ExamName = targetExamName;
                    _context.Update(existingGrade);
                }
                else
                {
                    var newGrade = new Grade
                    {
                        StudentId = item.StudentId,
                        SubjectId = model.SubjectId,
                        ExamName = targetExamName,
                        Score = item.Score,
                        LetterGrade = letter
                    };
                    _context.Grades.Add(newGrade);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Grades updated successfully!";
            return RedirectToAction(nameof(Index), new { subjectId = model.SubjectId, classId = model.SelectedClassId, examName = targetExamName });
        }

        public async Task<IActionResult> ReportCardList(string searchString, int? classId)
        {
            string userRole = HttpContext.Session.GetString("UserRole") ?? "";
            if (userRole != "Admin" && userRole != "Teacher")
                return RedirectToAction("Login", "Account");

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
            string userRole = HttpContext.Session.GetString("UserRole") ?? "";
            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            if (string.IsNullOrEmpty(userRole))
                return RedirectToAction("Login", "Account");

            if (userRole == "Student")
            {
                var studentRecord = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);
                if (studentRecord == null) return NotFound();
                id = studentRecord.Id;
            }
            else if (userRole == "Parent")
            {
                var parent = await _context.Parents.Include(p => p.Students).FirstOrDefaultAsync(p => p.UserId == userId);
                var linkedStudentIds = parent?.Students.Select(s => s.Id).ToList() ?? new List<int>();

                if (!linkedStudentIds.Contains(id))
                {
                    var firstChild = parent?.Students.FirstOrDefault();
                    if (firstChild == null) return Content("No linked student found.");
                    id = firstChild.Id;
                }
            }
            else if (userRole != "Admin" && userRole != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var student = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .Include(s => s.Grades)
                    .ThenInclude(g => g.Subject)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null) return NotFound();

            // Sum Midterm (out of 40) + Final (out of 60) per subject to get true score out of 100
            var gradeDetails = student.Grades
                .GroupBy(g => g.SubjectId)
                .Select(group => {
                    double totalSubjectScore = group.Sum(g => g.Score);
                    string subName = group.First().Subject?.Name ?? "General";
                    string letter = totalSubjectScore >= 90 ? "A+" : totalSubjectScore >= 80 ? "B" : totalSubjectScore >= 70 ? "C" : totalSubjectScore >= 60 ? "D" : "F";

                    return new SubjectGradeDetail
                    {
                        SubjectName = subName,
                        Score = Math.Round(totalSubjectScore, 1),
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