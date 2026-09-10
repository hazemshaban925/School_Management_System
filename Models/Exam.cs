namespace School_Management_System.Models
{
    public class Exam
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public DateTime ExamDate { get; set; }

        public double TotalMarks { get; set; }

        public int SubjectId { get; set; }

        public Subject Subject { get; set; }
    }
}