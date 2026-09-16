using System;
using System.Collections.Generic;
using School_Management_System.Models;

namespace School_Management_System.ViewModels
{
    public class AttendanceViewModel
    {
        public int SelectedClassId { get; set; }
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public List<Class> Classes { get; set; } = new List<Class>();
        public List<StudentAttendanceItemViewModel> Students { get; set; } = new List<StudentAttendanceItemViewModel>();

        public int TotalStudents { get; set; }
        public int TotalPresent { get; set; }
        public int TotalAbsent { get; set; }
    }

    public class StudentAttendanceItemViewModel
    {
        public int StudentId { get; set; }
        public string FullName { get; set; }
        public string StudentCode { get; set; }
        public string ProfilePicture { get; set; }
        public bool IsPresent { get; set; } = true;
    }
}