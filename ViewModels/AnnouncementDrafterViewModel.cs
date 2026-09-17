namespace SchoolMvc.ViewModels
{
    public class AnnouncementDrafterViewModel
    {
        public string Language { get; set; } = "English";
        public string KeyPoints { get; set; }
        public string GeneratedAnnouncement { get; set; }
        public bool IsSuccess { get; set; }
    }
}