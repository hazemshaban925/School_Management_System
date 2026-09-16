using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace School_Management_System.ViewModels
{
    // ------------------------------------------------------------------
    // CLASSES
    // ------------------------------------------------------------------

    // Avatar render item (image with graceful initials fallback)
    public class TeacherAvatarItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
    }

    // Card grid row model (Classes Index)
    public class ClassCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string? Room { get; set; }
        public int StudentsCount { get; set; }
        public int SubjectsCount { get; set; }
        public List<string> SubjectNames { get; set; } = new();
        public List<TeacherAvatarItem> Teachers { get; set; } = new();
    }

    // Index container (stats + filters + paging)
    public class ClassListViewModel
    {
        public List<ClassCardViewModel> Classes { get; set; } = new();

        // Top summary metric cards
        public int TotalClasses { get; set; }
        public int TotalStudents { get; set; }
        public int UniqueSubjects { get; set; }
        public double AvgClassSize { get; set; }

        // Search / filter / sort / paging
        public string? SearchTerm { get; set; }
        public string? GradeLevelFilter { get; set; }
        public string? SortBy { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;

        public List<string> GradeLevels { get; set; } = new();
    }

    // Create / Edit form
    public class ClassFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Class name is required.")]
        [StringLength(50, ErrorMessage = "Class name cannot exceed 50 characters.")]
        [Display(Name = "Class Name")]
        [RegularExpression(@"^[^<>]+$", ErrorMessage = "Class name contains invalid characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Grade level is required.")]
        [StringLength(30, ErrorMessage = "Grade level cannot exceed 30 characters.")]
        [Display(Name = "Grade Level")]
        public string GradeLevel { get; set; } = string.Empty;

        [StringLength(30, ErrorMessage = "Room cannot exceed 30 characters.")]
        [Display(Name = "Room")]
        public string? Room { get; set; }

        [Range(1, 100, ErrorMessage = "Capacity must be between 1 and 100.")]
        [Display(Name = "Capacity")]
        public int Capacity { get; set; } = 30;

        [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        // Subjects attached to this class
        [Display(Name = "Subjects")]
        public List<int> SelectedSubjectIds { get; set; } = new();

        public List<School_Management_System.Models.Subject> AvailableSubjects { get; set; } = new();
    }

    // Details page: class info + students + subject/teacher rows
    public class ClassDetailsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string? Room { get; set; }
        public string? Description { get; set; }

        public int StudentsCount { get; set; }
        public int SubjectsCount { get; set; }

        public List<StudentRowItem> Students { get; set; } = new();
        public List<ClassSubjectRowItem> ClassSubjects { get; set; } = new();
    }

    public class StudentRowItem
    {
        public int Id { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class ClassSubjectRowItem
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string? SubjectCode { get; set; }
        public int? TeacherId { get; set; }
        public string? TeacherName { get; set; }
        public string? TeacherImageUrl { get; set; }
    }

    // Attach-subject form (Classes/AssignSubject)
    public class ClassAssignSubjectViewModel
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; } = string.Empty;

        [Display(Name = "Existing Subject")]
        public int? SubjectId { get; set; }

        [Display(Name = "New Subject Name")]
        [StringLength(60, ErrorMessage = "Subject name cannot exceed 60 characters.")]
        [RegularExpression(@"^[^<>]*$", ErrorMessage = "Subject name contains invalid characters.")]
        public string? NewSubjectName { get; set; }

        [Display(Name = "Assigned Teacher")]
        public int? TeacherId { get; set; }

        public List<School_Management_System.Models.Subject> AvailableSubjects { get; set; } = new();
        public List<TeacherOptionItem> AvailableTeachers { get; set; } = new();
    }

    public class TeacherOptionItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
    }

    // ------------------------------------------------------------------
    // SUBJECTS
    // ------------------------------------------------------------------

    // Table row model (Subjects Index)
    public class SubjectRowViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public int Credits { get; set; }
        public int? TeacherId { get; set; }
        public string? TeacherName { get; set; }
        public string? TeacherImage { get; set; }
        public List<string> ClassNames { get; set; } = new();
    }

    // Index container (stats + filters + paging)
    public class SubjectListViewModel
    {
        public List<SubjectRowViewModel> Subjects { get; set; } = new();

        // Top summary metric cards
        public int TotalSubjects { get; set; }
        public int TotalCredits { get; set; }
        public int AssignedTeachers { get; set; }
        public int ClassAssignments { get; set; }

        // Search / filter / sort / paging
        public string? SearchTerm { get; set; }
        public string? TeacherFilter { get; set; }
        public string? SortBy { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;

        public List<string> TeacherNames { get; set; } = new();
    }

    // Create / Edit form
    public class SubjectFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(60, ErrorMessage = "Subject name cannot exceed 60 characters.")]
        [RegularExpression(@"^[^<>]+$", ErrorMessage = "Subject name contains invalid characters.")]
        [Display(Name = "Subject Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Code cannot exceed 20 characters.")]
        [RegularExpression(@"^[A-Za-z0-9\-]*$", ErrorMessage = "Code can only contain letters, numbers and dashes (e.g. MATH-101).")]
        [Display(Name = "Course Code")]
        public string? Code { get; set; }

        [Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
        [Display(Name = "Credits")]
        public int Credits { get; set; } = 3;

        [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Assigned Teacher")]
        public int? TeacherId { get; set; }

        public List<School_Management_System.Models.Teacher> AvailableTeachers { get; set; } = new();
    }
}
