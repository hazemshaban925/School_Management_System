namespace School_Management_System.Models
{
    public class Teacher
    {
        public int Id { get; set; }

        public string Specialization { get; set; } = string.Empty;

        public string? ProfilePictureUrl { get; set; }

        public int UserId { get; set; }

        public User User { get; set; } = null!;

        public ICollection<Subject> Subjects { get; set; }
            = new List<Subject>();
    }
}