using System;
using System.Collections.Generic;

namespace School_Management_System.ViewModels
{
    public class AttendanceSheetViewModel
    {
        public int ClassId { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public List<StudentAttendanceItemViewModel> Students { get; set; } = new();
    }

    public class StudentAttendanceItemViewModel
    {
        public int StudentId { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsPresent { get; set; } = true;
    }
}