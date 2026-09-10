namespace School_Management_System.Models
{
    public class AssignmentSubmission
    {
        public int Id { get; set; }

        public int AssignmentId { get; set; }

        public Assignment Assignment { get; set; }

        public int StudentId { get; set; }

        public Student Student { get; set; }

        public string SubmissionText { get; set; }

        public string? FileUrl { get; set; }

        public DateTime SubmittedAt { get; set; }

        public double? Grade { get; set; }

        public string? Feedback { get; set; }
    }
}