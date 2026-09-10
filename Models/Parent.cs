namespace School_Management_System.Models
{
    public class Parent
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public User User { get; set; }

        public ICollection<Student> Students { get; set; }
    }
}