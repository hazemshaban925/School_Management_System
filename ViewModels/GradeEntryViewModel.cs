using System.Collections.Generic;

namespace School_Management_System.ViewModels
{
    public class GradeEntryViewModel
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public List<StudentGradeRow> Students { get; set; } = new();

        // Metrics and Filters supporting exam-specific selection (Midterm/Final)
        public int SelectedClassId { get; set; }
        public string SelectedExamName { get; set; } = "Midterm";
        public int TotalStudents => Students.Count;
        public double AverageScore { get; set; }
        public int PassRatePercentage { get; set; }
        public string TopGrade { get; set; } = "-";
    }

    public class StudentGradeRow
    {
        public int StudentId { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public double Score { get; set; }
        public string LetterGrade { get; set; } = string.Empty;
    }
}