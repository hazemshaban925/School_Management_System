namespace School_Management_System.Models
{
    public class Class
    {
        public int Id { get; set; }

        // e.g. "Grade 10 - A" (shown as the card title in the design)
        public string Name { get; set; } = string.Empty;

        // e.g. "Grade 10" (badge in the design)
        public string GradeLevel { get; set; } = string.Empty;

        // e.g. "Room 201"
        public string? Room { get; set; }

        public int Capacity { get; set; } = 30;

        public string? Description { get; set; }

        public ICollection<Student> Students { get; set; } = new List<Student>();

        // Many-to-many: subjects taught in this class
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();

        public ICollection<Timetable> Timetables { get; set; } = new List<Timetable>();
    }
}