using School_Management_System.Models;

namespace SchoolMvc.ViewModels
{
    public class TimetableViewModel
    {
        public int SelectedClassId { get; set; }
        public IEnumerable<Class> Classes { get; set; } = new List<Class>();
        public Class? CurrentClass { get; set; }

        // Defines the periods down the side (Period number, start time, end time)
        public List<TimetablePeriodSlot> TimeSlots { get; set; } = new()
        {
            new(1, new TimeSpan(8, 0, 0), new TimeSpan(8, 50, 0)),
            new(2, new TimeSpan(8, 55, 0), new TimeSpan(9, 45, 0)),
            new(3, new TimeSpan(9, 50, 0), new TimeSpan(10, 40, 0)),
            new(4, new TimeSpan(10, 45, 0), new TimeSpan(11, 35, 0)),
            new(5, new TimeSpan(11, 40, 0), new TimeSpan(12, 30, 0)),
            new(6, new TimeSpan(12, 35, 0), new TimeSpan(13, 25, 0))
        };

        // Days across: Monday to Friday
        public List<string> Days { get; set; } = new() { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };

        // Dictionary to look up timetable entries by [DayOfWeek][PeriodSlotIndex] or match by time
        public Dictionary<string, Dictionary<int, Timetable>> WeeklySchedule { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class TimetablePeriodSlot
    {
        public int PeriodNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public TimetablePeriodSlot(int number, TimeSpan start, TimeSpan end)
        {
            PeriodNumber = number;
            StartTime = start;
            EndTime = end;
        }

        public string FormattedTime => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    }
}