namespace HRManagementSystems.Models.ViewModels
{
    public class LeaveReportVM
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int TotalDays { get; set; }
        public string Status { get; set; }
        public DateTime AppliedDate { get; set; }
    }

    public class EmployeeLeaveSummaryVM
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int TotalLeaves { get; set; }
        public int ApprovedLeaves { get; set; }
        public int PendingLeaves { get; set; }
        public int RejectedLeaves { get; set; }
    }

    public class ReportDashboardVM
    {
        public int PresentToday { get; set; }
        public int PendingLeaveRequests { get; set; }
        public int AttendanceThisMonth { get; set; }
        public int OvertimeThisMonth { get; set; }
    }
}
