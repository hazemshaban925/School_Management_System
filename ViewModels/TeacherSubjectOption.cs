namespace School_Management_System.ViewModels
{
    // Checkbox-grid item for multi-subject assignment on the teacher form
    public class TeacherSubjectOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public int? TeacherId { get; set; }
        public bool IsChecked { get; set; }
    }
}
