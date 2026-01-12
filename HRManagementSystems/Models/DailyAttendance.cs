namespace HRManagementSystems.Models
{
    public class DailyAttendance
    {
        public int DailyAttendanceId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public DateTime AttendanceDate { get; set; }
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public decimal? WorkingHours { get; set; }
        public int LateMinutes { get; set; } = 0;
        public int EarlyMinutes { get; set; } = 0;
        public int OvertimeMinutes { get; set; } = 0;
        public string Status { get; set; } = "Absent";
        public string? Remarks { get; set; }
        public bool IsHoliday { get; set; } = false;
        public bool IsWeeklyOff { get; set; } = false;
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public virtual Employee Employee { get; set; }
    }
}
