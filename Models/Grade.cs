namespace School_Management_System.Models
{
    public class Grade
    {
        public int Id { get; set; }

        public int StudentId { get; set; }

        public Student Student { get; set; }

        public int SubjectId { get; set; }

        public Subject Subject { get; set; }

        public double Score { get; set; }

        public string LetterGrade { get; set; }

    }
}