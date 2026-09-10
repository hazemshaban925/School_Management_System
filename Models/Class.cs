namespace School_Management_System.Models
{
    public class Class
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string GradeLevel { get; set; }

        public ICollection<Student> Students { get; set; }

        public ICollection<Timetable> Timetables { get; set; }
    }
}