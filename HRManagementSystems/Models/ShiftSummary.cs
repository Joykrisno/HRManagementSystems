namespace HRManagementSystems.Models
{
    public class ShiftSummary
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftCode { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public string TimeRange { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int TotalEmployees { get; set; }
    }
}
