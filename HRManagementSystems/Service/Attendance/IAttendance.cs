using HRManagementSystems.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.Attendance
{
    public interface IAttendanceService
    {
        // Basic CRUD
        Task<Attendances> GetAttendanceByIdAsync(int id);
        Task<List<Attendances>> GetAllAttendanceAsync();
        Task<List<Attendances>> GetAttendanceByEmployeeAsync(int employeeId);
        Task<List<Attendances>> GetAttendanceByDateAsync(DateTime date);
        Task<bool> DeleteAttendanceAsync(int id);

        // Reports
        Task<List<AttendanceReport>> GetAttendanceReportAsync(string? employeeCode, DateTime? fromDate, DateTime? toDate);
        Task<TodaySummary> GetTodaySummaryAsync();
        Task<AttendanceSummary> GetEmployeeSummaryAsync(int employeeId, int month, int year);

        // ZKTeco Device Integration
        Task<SyncResult> SyncFromDeviceAsync(DateTime fromDate, DateTime toDate);
        Task<bool> TestDeviceConnectionAsync(string ipAddress, int port);

        // Manual Operations
        Task<OperationResult> CreateManualAttendanceAsync(string employeeCode, DateTime punchTime, string punchType, string? remarks);
        Task<OperationResult> UpdateAttendanceAsync(int attendanceId, DateTime punchTime, string punchType, string? remarks);

        // Utility
        Task<Attendances?> GetLastPunchAsync(int employeeId);
        Task<int> CalculateWorkingHoursAsync(int employeeId, DateTime date);
        Task<List<Attendances>> GetLateEmployeesAsync(DateTime date);
        Task<List<Attendances>> GetAbsentEmployeesAsync(DateTime date);

        // Batch Operations
        Task<int> BulkInsertAsync(List<Attendances> attendanceList);
        Task<OperationResult> RegularizeAttendanceAsync(int employeeId, DateTime date, DateTime inTime, DateTime outTime, string reason);

        Task<AttendanceSummary> GetEmployeeMonthlySummaryAsync(int employeeId, int month, int year);
    }

    // Supporting DTOs
    public class AttendanceReport
    {
        public string EmployeeCode { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public string? Status { get; set; }
        public int WorkingMinutes { get; set; }
        public string? LateBy { get; set; }
        public string? EarlyBy { get; set; }
        public string? Remarks { get; set; }
    }

    public class TodaySummary
    {
        public int TotalEmployees { get; set; }
        public int PresentToday { get; set; }
        public int AbsentToday { get; set; }
        public int LateToday { get; set; }
        public int OnLeave { get; set; }
        public int PendingRegularization { get; set; }
    }

    public class AttendanceSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int LateDays { get; set; }
        public int LeaveDays { get; set; }
        public int WorkingHours { get; set; }
        public int OvertimeHours { get; set; }
    }

    public class SyncResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int SyncedCount { get; set; }
        public DateTime SyncTime { get; set; }
    }

    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int RecordId { get; set; }
    }
}