namespace HRManagementSystems.Models.ViewModels
{
    public class TemporaryShiftViewModel
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public int ShiftId { get; set; }
        public string ShiftName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? ReturnToShiftId { get; set; }
        public string ReturnShiftName { get; set; }
        public bool IsActive { get; set; }
        public int DaysLeft { get; set; }
        public string Status { get; set; }
    }

    public class EmployeeTemporaryShiftInfo
    {
        public bool HasTemporaryShift { get; set; }
        public TemporaryShiftViewModel CurrentTemporaryShift { get; set; }
        public List<TemporaryShiftViewModel> History { get; set; }
    }
}
