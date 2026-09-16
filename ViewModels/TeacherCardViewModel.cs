namespace School_Management_System.ViewModels
{
    public class TeacherCardViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string ProfileImageUrl { get; set; } = "/images/default-avatar.png";
        
        // List of subject names assigned to this teacher
        public List<string> Subjects { get; set; } = new List<string>();

        // Classes this teacher actually teaches in (via class-subject links)
        public List<ClassDropdownItem> TaughtClasses { get; set; } = new List<ClassDropdownItem>();

        // Average student score per taught subject (for the performance chart)
        public List<SubjectPerformanceItem> SubjectPerformance { get; set; } = new List<SubjectPerformanceItem>();
        
        // Number of classes/grades taught
        public int ClassesCount { get; set; }
        public int SubjectsCount { get; set; }
        
        public double Rating { get; set; } = 4.8; // Default value matching UI design
        public int YearsOfExperience { get; set; } = 8;
    }

    public class SubjectPerformanceItem
    {
        public string SubjectName { get; set; } = string.Empty;
        public double AverageScore { get; set; }
    }

    public class TeacherDirectoryViewModel
    {
        public List<TeacherCardViewModel> Teachers { get; set; } = new List<TeacherCardViewModel>();
        public int TotalTeachers { get; set; }
        public double AvgRating { get; set; } = 4.8;
        public int TotalSubjects { get; set; }
        public int TotalClasses { get; set; }
        
        // Filter & Search
        public string? SearchTerm { get; set; }
        public string? DepartmentFilter { get; set; }
        public List<string> Departments { get; set; } = new List<string>();

        // Paging
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
    }
}