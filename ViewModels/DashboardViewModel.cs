using School_Management_System.Models;
using System;
using System.Collections.Generic;

namespace School_Management_System.ViewModels
{
    // Admin Dashboard ViewModel
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalClasses { get; set; }
        public int TotalSubjects { get; set; }
        public Dictionary<string, double> WeeklyAttendance { get; set; } = new Dictionary<string, double>();
    }

    // Teacher Dashboard ViewModel
    public class TeacherDashboardViewModel
    {
        public Teacher Teacher { get; set; } = null!;
        public List<Subject> TaughtSubjects { get; set; } = new List<Subject>();
        public List<Timetable> TodaysClasses { get; set; } = new List<Timetable>();
    }

    // Student / Parent Dashboard ViewModel
    public class StudentDashboardViewModel
    {
        public Student Student { get; set; } = null!;
        public double AttendancePercentage { get; set; }
        public Timetable? NextLesson { get; set; }
        public List<Grade> RecentGrades { get; set; } = new List<Grade>();
    }

    // Legacy fallback for backward compatibility
    public class DashboardViewModel : AdminDashboardViewModel
    {
    }
}