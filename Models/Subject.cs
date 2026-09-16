namespace School_Management_System.Models
{
    public class Subject
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Course code e.g. MATH-101 (shown next to the subject name in the design)
        public string? Code { get; set; }

        // Credits used for the credits stat card in the design
        public int Credits { get; set; } = 3;

        public string? Description { get; set; }

        // Nullable: a subject can exist before a teacher is assigned to it.
        public int? TeacherId { get; set; }

        public Teacher? Teacher { get; set; }

        // Many-to-many: classes that receive this subject
        public ICollection<Class> Classes { get; set; } = new List<Class>();

        // Relationships

        public ICollection<Grade> Grades { get; set; } = new List<Grade>();

        public ICollection<Exam> Exams { get; set; } = new List<Exam>();

        public ICollection<Timetable> Timetables { get; set; } = new List<Timetable>();

        public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    }
}