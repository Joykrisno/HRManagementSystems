namespace HRManagementSystems.Models
{
    public class TodaySummary
    {
        public int TotalEmployees { get; set; }
        public int PresentToday { get; set; }
        public int AbsentToday { get; set; }
        public int LateToday { get; set; }
        public int OnLeave { get; set; } // optional
        public int PendingRegularization { get; set; } // optional
    }
}
