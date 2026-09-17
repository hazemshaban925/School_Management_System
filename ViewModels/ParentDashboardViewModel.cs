using School_Management_System.Models;

namespace School_Management_System.ViewModels
{
    public class ParentDashboardViewModel
    {
        public string StudentName { get; set; } = "";

        public string StudentCode { get; set; } = "";

        public string ParentName { get; set; } = "";

        public double AverageScore { get; set; }

        public double AttendanceRate { get; set; }

        public int SubjectsCount { get; set; }

        public int TotalGrades { get; set; }

        public List<Grade> RecentGrades { get; set; } = new();
    }
}