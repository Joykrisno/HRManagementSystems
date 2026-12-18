using System.Collections.Generic;

namespace HRManagementSystems.Models
{
    // Admin Dashboard ViewModel
    public class AdminDashboardVM
    {
        public int TotalEmployees { get; set; }
        public int PresentToday { get; set; }
        public int PendingLeaves { get; set; }
        public int ApprovedLeaves { get; set; }
        public List<LeaveApply> RecentLeaveRequests { get; set; }
        public Dictionary<string, int> Departments { get; set; } = new();
    }

    // Employee Dashboard ViewModel
    public class EmployeeDashboardVM
    {
        public string EmployeeName { get; set; }
        public string TodayDate { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LeaveCount { get; set; }
        public int PendingLeaveCount { get; set; }
        public List<string> HolidayList { get; set; }
    }

    // For Charts
    public class AttendanceSummaryVM
    {
        public string Month { get; set; }
        public int Present { get; set; }
        public int Absent { get; set; }
    }
}
