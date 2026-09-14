using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace School_Management_System.ViewModels
{
    // Table Row Model
    public class StudentViewModel
    {
        public int Id { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public double Gpa { get; set; }
        public double AttendancePercentage { get; set; }
        public bool IsActive { get; set; }
    }

    // Index Container Model
    public class StudentListViewModel
    {
        public List<StudentViewModel> Students { get; set; } = new();

        // Filter & Sorting Controls
        public string? SearchTerm { get; set; }
        public int? SelectedClassId { get; set; }
        public string? SelectedGradeLevel { get; set; }
        public string? SelectedStatus { get; set; }
        public string? SortBy { get; set; }

        // Top Summary Metric Cards
        public int TotalStudents { get; set; }
        public int ActiveStudents { get; set; }
        public int InactiveStudents { get; set; }
        public double AverageGpa { get; set; }

        // Pagination & Dropdown Data
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public List<ClassDropdownItem> Classes { get; set; } = new();
        public List<string> GradeLevels { get; set; } = new();
    }

    public class ClassDropdownItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CreateStudentViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number format.")]
        public string Phone { get; set; } = string.Empty;

        // Admin creation still requires assigning a class per your project requirements
        [Required(ErrorMessage = "Class selection is required.")]
        [Display(Name = "Class")]
        public int ClassId { get; set; }

        [Required(ErrorMessage = "Birth date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-15);

        [Display(Name = "Guardian Name")]
        public string GuardianName { get; set; } = string.Empty;

        [Display(Name = "Guardian Phone")]
        [Phone(ErrorMessage = "Invalid phone number format.")]
        public string GuardianPhone { get; set; } = string.Empty;

        public List<ClassDropdownItem> AvailableClasses { get; set; } = new();
    }

    public class EditStudentViewModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full Name is required.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number format.")]
        public string Phone { get; set; } = string.Empty;

        // Made nullable (int?) and [Required] removed so unassigned students can be managed/edited
        [Display(Name = "Class")]
        public int? ClassId { get; set; }

        [Required(ErrorMessage = "Birth date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime DateOfBirth { get; set; }

        public bool IsActive { get; set; }

        [Display(Name = "Guardian Name")]
        public string GuardianName { get; set; } = string.Empty;

        [Display(Name = "Guardian Phone")]
        [Phone(ErrorMessage = "Invalid phone number format.")]
        public string GuardianPhone { get; set; } = string.Empty;

        public List<ClassDropdownItem> AvailableClasses { get; set; } = new();
    }
}