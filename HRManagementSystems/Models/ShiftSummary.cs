namespace HRManagementSystems.Models
{
    public class ShiftSummary
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftCode { get; set; } = string.Empty;
        public int TotalEmployees { get; set; }
        public int PresentCount { get; set; }
        public int LateCount { get; set; }
        public int EarlyOutCount { get; set; }
        public int AbsentCount { get; set; }
        public double AverageWorkingHours { get; set; }
        public double AverageOvertime { get; set; }
    }
}
