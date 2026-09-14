using System.Collections.Generic;

namespace School_Management_System.ViewModels
{
    public class ReportCardViewModel
    {
        public string StudentName { get; set; } = string.Empty;
        public string StudentCode { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public List<SubjectGradeDetail> Subjects { get; set; } = new();
        public double TotalScore { get; set; }
        public double MaxPossibleScore { get; set; }
        public double Percentage { get; set; }
        public string OverallGrade { get; set; } = string.Empty;
        public bool IsPassing { get; set; }
    }

    public class SubjectGradeDetail
    {
        public string SubjectName { get; set; } = string.Empty;
        public double Score { get; set; }
        public string LetterGrade { get; set; } = string.Empty;
        public bool IsPass => Score >= 50.0;
    }
}