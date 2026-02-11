using HRManagementSystems.Models.ViewModels;
using System;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.Report
{
    public interface IReport
    {
        // Attendance Reports
        Task<AttendanceReportViewModel> GenerateAttendanceReportAsync(
            DateTime fromDate, DateTime toDate, int? shiftId = null, string? department = null);

        Task<EmployeeAttendanceReport> GenerateEmployeeAttendanceReportAsync(
            int employeeId, DateTime fromDate, DateTime toDate);

        Task<DailyAttendanceReport> GenerateDailyAttendanceReportAsync(DateTime date);

        Task<MonthlyAttendanceReport> GenerateMonthlyAttendanceReportAsync(int month, int year);

        // Shift Reports
        Task<ShiftReportViewModel> GenerateShiftWiseReportAsync(
            int shiftId, DateTime fromDate, DateTime toDate);

        Task<ShiftEmployeeReport> GenerateShiftEmployeeReportAsync();

        Task<ShiftChangeReport> GenerateShiftChangeReportAsync(DateTime fromDate, DateTime toDate);

        // Summary Reports
        Task<AttendanceSummaryReport> GenerateAttendanceSummaryReportAsync(
            DateTime fromDate, DateTime toDate);

        Task<LateEarlyReport> GenerateLateEarlyReportAsync(DateTime fromDate, DateTime toDate);

        Task<AbsentReport> GenerateAbsentReportAsync(DateTime fromDate, DateTime toDate);

        // PDF Generation
        Task<byte[]> GenerateAttendancePDFReportAsync(AttendanceReportViewModel reportData);

        Task<byte[]> GenerateShiftPDFReportAsync(ShiftReportViewModel reportData);

        Task<byte[]> GenerateSummaryPDFReportAsync(AttendanceSummaryReport reportData);

        // Excel Export
        Task<byte[]> ExportAttendanceToExcelAsync(AttendanceReportViewModel reportData);

        Task<byte[]> ExportShiftToExcelAsync(ShiftReportViewModel reportData);
    }
}