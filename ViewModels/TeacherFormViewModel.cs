using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http;

namespace School_Management_System.ViewModels
{
    public class TeacherFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization / Department is required")]
        public string Specialization { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        public string? Password { get; set; }

        public int? YearsOfExperience { get; set; }

        public DateTime? HireDate { get; set; }

        public string? PrimarySubject { get; set; }

        public string? SecondarySubject { get; set; }

        public string? ClassAssignment1 { get; set; }

        public string? ClassAssignment2 { get; set; }

        public string? Notes { get; set; }

        public IFormFile? ProfilePhoto { get; set; }

        public string? ExistingPhotoPath { get; set; }

        // Multi-subject assignment: checked subjects from the grid
        public List<int> SelectedSubjectIds { get; set; } = new List<int>();

        // Optional: type a brand-new subject name to create & assign it on save
        [StringLength(60, ErrorMessage = "Subject name cannot exceed 60 characters.")]
        [RegularExpression(@"^[^<>]*$", ErrorMessage = "Subject name contains invalid characters.")]
        [Display(Name = "Add New Subject")]
        public string? NewSubjectName { get; set; }
    }
}