namespace HRManagementSystems.Models.ViewModels
{
    public class ShiftHistoryReportViewModel
    {
            public DateTime FromDate { get; set; }
            public DateTime ToDate { get; set; }
            public DateTime GeneratedDate { get; set; }
            public string? EmployeeCode { get; set; }
            public string? EmployeeName { get; set; }
            public int TotalEmployees { get; set; }
            public int TotalShiftChanges { get; set; }
            public List<EmployeeShiftHistory> EmployeeHistories { get; set; } = new();
        }

        public class EmployeeShiftHistory
        {
            public int EmployeeId { get; set; }
            public string EmployeeCode { get; set; } = "";
            public string EmployeeName { get; set; } = "";
            public string Department { get; set; } = "";
            public string Designation { get; set; } = "";
            public ShiftInfo? CurrentShift { get; set; }
            public List<ShiftHistoryItem> ShiftHistory { get; set; } = new();
            public ShiftInfo? NextShift { get; set; }
            public DateTime? NextShiftDate { get; set; }
        }

        public class ShiftHistoryItem
        {
            public int ShiftId { get; set; }
            public string ShiftCode { get; set; } = "";
            public string ShiftName { get; set; } = "";
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
            public DateTime EffectiveFrom { get; set; }
            public DateTime? EffectiveTo { get; set; }
            public bool IsCurrent { get; set; }
            public bool IsTemporary { get; set; }
            public string ShiftType => IsTemporary ? "Temporary" : "Permanent";
            public int? ReturnToShiftId { get; set; }
            public string? ReturnToShiftName { get; set; }
            public DateTime? ReturnDate { get; set; }
            public int DurationDays => EffectiveTo.HasValue
                ? (EffectiveTo.Value - EffectiveFrom).Days + 1
                : (DateTime.Today - EffectiveFrom).Days + 1;
        }

        public class ShiftInfo
        {
            public int ShiftId { get; set; }
            public string ShiftCode { get; set; } = "";
            public string ShiftName { get; set; } = "";
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
            public DateTime? EffectiveFrom { get; set; }
            public DateTime? EffectiveTo { get; set; }
        }
    }


