namespace School_Management_System.ViewModels
{
    public class StudentDetailsViewModel
    {
        // Personal Data
        public int Id { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string NationalId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? BirthDate { get; set; }
        public string? PhotoUrl { get; set; }
        public bool IsActive { get; set; }

        // Guardian Data
        public string GuardianName { get; set; } = string.Empty;
        public string GuardianPhone { get; set; } = string.Empty;

        // Class Info
        public string ClassName { get; set; } = "Unassigned";
        public string GradeLevel { get; set; } = "N/A";

        // Attendance Stats
        public int TotalDays { get; set; }
        public int DaysPresent { get; set; }
        public int DaysAbsent { get; set; }
        public double AttendancePercentage { get; set; }

        // Grades History
        public List<SubjectGradeItem> Grades { get; set; } = new();
        public double OverallGpa { get; set; }

        // Behavioral / Teacher Notes
        public List<TeacherNoteItem> Notes { get; set; } = new();
    }

    public class SubjectGradeItem
    {
        public string SubjectName { get; set; } = string.Empty;
        public string ExamName { get; set; } = string.Empty; // <-- Add this line here
        public double ExamScore { get; set; }
        public double MaxScore { get; set; } = 100;
        public string GradeLetter { get; set; } = "N/A";
    }

    public class TeacherNoteItem
    {
        public int Id { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string NoteText { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}