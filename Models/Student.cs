using System;
using System.Collections.Generic;

namespace School_Management_System.Models
{
    public class Student
    {
        public int Id { get; set; }

        public string StudentCode { get; set; }

        public DateTime DateOfBirth { get; set; }

        public int UserId { get; set; }

        public User User { get; set; }

        // Added foreign key and navigation property for Parent relationship
        public int? ParentId { get; set; }

        public Parent? Parent { get; set; }

        public int? ClassId { get; set; }
        public Class? Class { get; set; }

        public ICollection<Grade> Grades { get; set; }

        public ICollection<Attendance> Attendances { get; set; }
    }
}