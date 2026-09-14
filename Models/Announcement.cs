namespace School_Management_System.Models
{
    public class Announcement
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public string Category { get; set; } = "General";

        public DateTime CreatedAt { get; set; }
    }
}