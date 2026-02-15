using HRManagementSystems.Models;
using HRManagementSystems.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.Shift
{
    public interface IShiftService
    {
        // ================= SHIFT CRUD =================
        Task<List<Models.Shift>> GetAllShiftsAsync();
        Task<Models.Shift?> GetShiftByIdAsync(int shiftId);
        Task<bool> CreateShiftAsync(Models.Shift shift);
        Task<bool> UpdateShiftAsync(Models.Shift shift);
        Task<bool> DeleteShiftAsync(int shiftId);
        Task<bool> ToggleShiftStatusAsync(int shiftId);

        // ================= EMPLOYEE SHIFT =================
        Task<List<EmployeeShift>> GetEmployeeShiftsAsync(int employeeId);
        Task<EmployeeShift?> GetCurrentEmployeeShiftAsync(int employeeId);
        Task<bool> AssignShiftToEmployeeAsync(EmployeeShift employeeShift);
        Task<bool> UpdateEmployeeShiftAsync(EmployeeShift employeeShift);
        Task<bool> RemoveEmployeeShiftAsync(int employeeShiftId);
        Task<bool> ChangeEmployeeShiftAsync(int employeeId, int newShiftId, DateTime effectiveFrom);

        // ================= CALCULATIONS =================
        Task<Models.Shift?> GetCurrentShiftAsync(int employeeId);
        Task<bool> IsEmployeeLateAsync(int employeeId, DateTime punchTime);
        Task<bool> IsEmployeeEarlyOutAsync(int employeeId, DateTime punchTime);
        Task<TimeSpan> CalculateWorkingHoursAsync(DateTime inTime, DateTime outTime);
        Task<TimeSpan> CalculateOvertimeAsync(int employeeId, DateTime inTime, DateTime outTime);
        Task<TimeSpan> CalculateLateTimeAsync(int employeeId, DateTime punchTime);
        Task<TimeSpan> CalculateEarlyOutTimeAsync(int employeeId, DateTime punchTime);

        // ================= REPORTS =================
        Task<List<EmployeeShift>> GetEmployeesByShiftAsync(int shiftId);
        Task<int> GetShiftEmployeeCountAsync(int shiftId);
        Task<List<Models.ShiftSummary>> GetShiftSummaryReportAsync(DateTime fromDate, DateTime toDate);

        Task<ShiftHistoryReportViewModel> GetShiftHistoryReportAsync(string? employeeCode, DateTime? fromDate, DateTime? toDate);

        Task<List<ShiftReportViewModel>> GetShiftReportAsync(string? shiftCode, DateTime? fromDate, DateTime? toDate);

        // ================= DASHBOARD & ASSIGNMENT =================
        Task<ShiftDashboardViewModel> GetShiftDashboardDataAsync();
        Task<List<Models.Employee>> GetEmployeesWithoutShiftAsync();
        Task<List<Models.Employee>> GetEmployeesByShiftIdAsync(int shiftId);
        Task<int> GetEmployeeCountByShiftAsync(int shiftId);
        Task<bool> AssignEmployeeToShiftAsync(int employeeId, int shiftId);
        Task<bool> RemoveEmployeeFromShiftAsync(int employeeShiftId);
        Task<Dictionary<string, int>> GetShiftWiseEmployeeCountAsync();

        Task<bool> AssignTemporaryShiftAsync(int employeeId, int shiftId, DateTime startDate, DateTime endDate, int? returnToShiftId);
        Task<bool> EndTemporaryShiftAsync(int employeeId, DateTime endDate);

        Task<EmployeeShift?> GetCurrentTemporaryShiftAsync(int employeeId);
        Task<int> ProcessDueTemporaryShiftsAsync();
    }
}