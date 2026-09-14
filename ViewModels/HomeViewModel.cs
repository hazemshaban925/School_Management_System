using System.Collections.Generic;
using School_Management_System.Models;

namespace School_Management_System.ViewModels
{
    public class HomeViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalSubjects { get; set; }
        public List<Teacher> Teachers { get; set; } = new List<Teacher>();
        public List<Announcement> Announcements { get; set; } = new List<Announcement>();
    }
}