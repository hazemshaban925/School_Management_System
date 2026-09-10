namespace School_Management_System.Models
{
    public class Subject
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public int TeacherId { get; set; }

        public Teacher Teacher { get; set; }

        // Relationships

        public ICollection<Grade> Grades { get; set; }

        public ICollection<Exam> Exams { get; set; }

        public ICollection<Timetable> Timetables { get; set; }

        public ICollection<Assignment> Assignments { get; set; }
    }
}