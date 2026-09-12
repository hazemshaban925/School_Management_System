using System.Collections.Generic;

namespace School_Management_System.ViewModels
{
    public class StudentItemViewModel
    {
        public int Id { get; set; }
        public string StudentCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
    }

    public class StudentListViewModel
    {
        public List<StudentItemViewModel> Students { get; set; } = new();
        public string? SearchTerm { get; set; }
        public int? SelectedClassId { get; set; }
    }
}