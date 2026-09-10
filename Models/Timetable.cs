namespace School_Management_System.Models
{
    public class Timetable
    {
        public int Id { get; set; }

        public string DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public string RoomNumber { get; set; }

        public int SubjectId { get; set; }

        public Subject Subject { get; set; }

        public int ClassId { get; set; }

        public Class Class { get; set; }
    }
}