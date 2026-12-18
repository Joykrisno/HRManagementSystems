using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Service.Dashboard
{
    public class DashboardService : IDashboardService
    {
        private readonly DatabaseConnection _context;

        public DashboardService(DatabaseConnection context)
        {
            _context = context;
        }

        public AdminDashboardVM GetAdminDashboardData()
        {
            var today = DateTime.Today;

            var model = new AdminDashboardVM
            {
                TotalEmployees = _context.Employees.Count(e => e.IsActive),
                PresentToday = _context.Attendances
                    .Where(a => a.PunchTime.Date == today && a.PunchType == "IN")
                    .Select(a => a.EmployeeId)
                    .Distinct()
                    .Count(),
                PendingLeaves = _context.LeaveApplications.Count(l => l.Status == "Pending"),
                ApprovedLeaves = _context.LeaveApplications.Count(l => l.Status == "Approved"),

                RecentLeaveRequests = _context.LeaveApplications
                    .Include(l => l.Employee)
                    .Where(l => l.Status == "Pending")
                    .OrderByDescending(l => l.AppliedDate)
                    .Take(5)
                    .ToList(),

                Departments = _context.Employees.AsNoTracking()
                    .Where(e => e.IsActive)
                    .GroupBy(e => e.Department == "" ? "Unassigned" : e.Department)
                    .Select(g => new { Name = g.Key, Count = g.Count() })
                    .OrderByDescending(d => d.Count).ThenBy(d => d.Name)
                    .ToDictionary(d => d.Name, d => d.Count)
            };

            return model;
        }

        public EmployeeDashboardVM GetEmployeeDashboardData(int employeeId)
        {
            var today = DateTime.Today;
            var currentMonth = DateTime.Today.Month;

            // Get employee info
            var emp = _context.Employees.FirstOrDefault(e => e.EmployeeId == employeeId);

            // Attendance counts for current month
            var attendanceRecords = _context.Attendances
                .Where(a => a.EmployeeId == employeeId && a.PunchTime.Month == currentMonth)
                .ToList();

            var presentDays = attendanceRecords
                .Where(a => a.PunchType == "IN")
                .Select(a => a.PunchTime.Date)
                .Distinct()
                .Count();

            // Leave counts
            var totalLeaves = _context.LeaveApplications
                .Where(l => l.EmployeeId == employeeId && l.Status == "Approved")
                .Sum(l => l.TotalDays);

            var pendingLeaves = _context.LeaveApplications
                .Count(l => l.EmployeeId == employeeId && l.Status == "Pending");

            var model = new EmployeeDashboardVM
            {
                EmployeeName = emp?.FullName ?? "Employee",
                TodayDate = DateTime.Now.ToString("dddd, MMM dd, yyyy"),
                PresentCount = presentDays,
                AbsentCount = 0, // Calculate based on working days if needed
                LeaveCount = totalLeaves,
                PendingLeaveCount = pendingLeaves,
                HolidayList = new List<string>
                {
                    "🎄 Christmas – Dec 25",
                    "🎉 New Year – Jan 01",
                    "🎇 Independence Day – Mar 26"
                }
            };

            return model;
        }
    }
}
