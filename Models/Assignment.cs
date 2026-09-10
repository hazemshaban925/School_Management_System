namespace School_Management_System.Models
{
    public class Assignment
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public DateTime DueDate { get; set; }

        public int SubjectId { get; set; }

        public Subject Subject { get; set; }

        public ICollection<AssignmentSubmission> Submissions { get; set; }
    }
}