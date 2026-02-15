using System;
using System.Collections.Generic;

namespace HRManagementSystems.Models.ViewModels
{
    // Filter Models
    public class AttendanceReportFilter
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? ShiftId { get; set; }
        public string? Department { get; set; }
    }

    public class EmployeeReportFilter
    {
        public int EmployeeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }

    public class ShiftReportFilter
    {
        public int ShiftId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }

    // Attendance Report Item
    public class AttendanceReportItem
    {
        public int EmployeeId { get; set; }
        public DateTime Date { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string ShiftName { get; set; }
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public double WorkingHours { get; set; }
        public string LateBy { get; set; }
        public string EarlyBy { get; set; }
        public string Overtime { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
    }

    // Attendance Report ViewModel
    public class AttendanceReportViewModel : AttendanceReportFilter
    {
        public IEnumerable<AttendanceReportItem> ReportItems { get; set; }
        public string ShiftName { get; set; }
        public DateTime ReportDate { get; set; }
        public int TotalEmployees { get; set; }
        public int TotalWorkingDays { get; set; }

        // Summary properties
        public int TotalRecords { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int HalfDayCount { get; set; }
        public int LateCount { get; set; }
        public int EarlyCount { get; set; }

        public AttendanceSummary Summary { get; set; } = new AttendanceSummary();
    }

    // Attendance Summary
    public class AttendanceSummary
    {
        public int TotalPresent { get; set; }
        public int TotalAbsent { get; set; }
        public int TotalHalfDay { get; set; }
        public int TotalLate { get; set; }
        public int TotalEarly { get; set; }
        public int TotalOvertime { get; set; }
        public double AverageWorkingHours { get; set; }
        public double TotalWorkingHours { get; set; }
    }

    // Employee Attendance Report
    public class EmployeeAttendanceReport
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public string Designation { get; set; } = "";
        public string ShiftName { get; set; } = "";
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public List<EmployeeAttendanceDay> AttendanceDays { get; set; } = new List<EmployeeAttendanceDay>();
        public EmployeeAttendanceSummary Summary { get; set; } = new EmployeeAttendanceSummary();
    }

    public class EmployeeAttendanceDay
    {
        public DateTime Date { get; set; }
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public double WorkingHours { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyMinutes { get; set; }
        public string Status { get; set; } = "";
        public string Remarks { get; set; } = "";
    }

    public class EmployeeAttendanceSummary
    {
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int HalfDays { get; set; }
        public int LateDays { get; set; }
        public double TotalWorkingHours { get; set; }
        public double AverageWorkingHours { get; set; }
        public int TotalLateMinutes { get; set; }
        public int TotalEarlyMinutes { get; set; }
    }

    // Daily Attendance Report
    public class DailyAttendanceReport
    {
        public DateTime Date { get; set; }
        public DateTime ReportDate { get; set; }
        public int TotalEmployees { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LateCount { get; set; }
        public List<DailyAttendanceItem> AttendanceItems { get; set; } = new List<DailyAttendanceItem>();
    }

    public class DailyAttendanceItem
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public string ShiftName { get; set; } = "";
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public double WorkingHours { get; set; }
        public string LateBy { get; set; } = "";
        public string Status { get; set; } = "";
        public string Remarks { get; set; } = "";
    }

    // Monthly Attendance Report
    public class MonthlyAttendanceReport
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string MonthName { get; set; } = "";
        public DateTime GeneratedDate { get; set; }
        public int TotalEmployees { get; set; }
        public int TotalPresentDays { get; set; }
        public int TotalAbsentDays { get; set; }
        public int TotalLateDays { get; set; }
        public List<EmployeeMonthlyAttendance> EmployeeReports { get; set; } = new List<EmployeeMonthlyAttendance>();
    }

    public class EmployeeMonthlyAttendance
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int LateDays { get; set; }
        public double TotalWorkingHours { get; set; }
        public double AverageWorkingHours { get; set; }
    }

    // Shift Report Models
    public class ShiftReportViewModel
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = "";
        public string ShiftCode { get; set; } = "";
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public int GraceIn { get; set; }
        public int GraceOut { get; set; }
        public bool IsActive { get; set; }
        public int TotalEmployees { get; set; }
        public List<ShiftAttendanceItem> ShiftItems { get; set; } = new List<ShiftAttendanceItem>();
    }

    public class ShiftAttendanceItem
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsCurrent { get; set; }
        public List<ShiftAttendanceDay> AttendanceDays { get; set; } = new List<ShiftAttendanceDay>();
        public int TotalPresentDays { get; set; }
        public int TotalLateDays { get; set; }
    }

    public class ShiftAttendanceDay
    {
        public DateTime Date { get; set; }
        public DateTime? InTime { get; set; }
        public DateTime? OutTime { get; set; }
        public double WorkingHours { get; set; }
        public int LateMinutes { get; set; }
        public string Status { get; set; } = "";
    }

    public class ShiftEmployeeReport
    {
        public DateTime GeneratedDate { get; set; }
        public int TotalShifts { get; set; }
        public int TotalEmployees { get; set; }
        public List<ShiftDetail> ShiftDetails { get; set; } = new List<ShiftDetail>();
    }

    public class ShiftDetail
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = "";
        public string ShiftCode { get; set; } = "";
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public double TotalHours { get; set; }
        public int EmployeeCount { get; set; }
        public bool IsActive { get; set; }
    }

    public class ShiftChangeReport
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public int TotalChanges { get; set; }
        public int PermanentChanges { get; set; }
        public int TemporaryChanges { get; set; }
        public List<ShiftChangeItem> ChangeItems { get; set; } = new List<ShiftChangeItem>();
    }

    public class ShiftChangeItem
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public int? OldShiftId { get; set; }
        public int NewShiftId { get; set; }
        public string NewShiftName { get; set; } = "";
        public DateTime ChangeDate { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsTemporary { get; set; }
        public string Reason { get; set; } = "";
        public DateTime ChangeTime { get; set; }
    }

    // Summary Reports
    public class AttendanceSummaryReport
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public int TotalEmployees { get; set; }
        public int TotalPresent { get; set; }
        public int TotalAbsent { get; set; }
        public int TotalLate { get; set; }
        public double OverallAttendancePercentage { get; set; }
        public List<DepartmentSummary> DepartmentSummaries { get; set; } = new List<DepartmentSummary>();
    }

    public class DepartmentSummary
    {
        public string DepartmentName { get; set; } = "";
        public int EmployeeCount { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LateCount { get; set; }
        public double AttendancePercentage { get; set; }
    }

    public class LateEarlyReport
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public int TotalLateRecords { get; set; }
        public int TotalEarlyRecords { get; set; }
        public int? MostLateEmployee { get; set; }
        public List<LateEarlyRecord> LateRecords { get; set; } = new List<LateEarlyRecord>();
        public List<LateEarlyRecord> EarlyRecords { get; set; } = new List<LateEarlyRecord>();
    }

    public class LateEarlyRecord
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public DateTime Date { get; set; }
        public DateTime Time { get; set; }
        public string Type { get; set; } = "";
        public int MinutesLate { get; set; }
        public string ShiftName { get; set; } = "";
        public string Remarks { get; set; } = "";
    }

    public class AbsentReport
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedDate { get; set; }
        public int TotalAbsentDays { get; set; }
        public int TotalEmployeesAbsent { get; set; }
        public EmployeeAbsentSummary? MostAbsentEmployee { get; set; }
        public List<AbsentRecord> AbsentRecords { get; set; } = new List<AbsentRecord>();
        public List<EmployeeAbsentSummary> EmployeeAbsentSummaries { get; set; } = new List<EmployeeAbsentSummary>();
    }

    public class AbsentRecord
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public DateTime Date { get; set; }
        public string Day { get; set; } = "";
        public string Remarks { get; set; } = "";
    }

    public class EmployeeAbsentSummary
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Department { get; set; } = "";
        public int TotalAbsentDays { get; set; }
        public List<DateTime> AbsentDates { get; set; } = new List<DateTime>();
        public DateTime? LastAbsentDate { get; set; }
    }

    // Dashboard Models
    public class DashboardStats
    {
        public int TotalEmployees { get; set; }
        public int PresentToday { get; set; }
        public int LateToday { get; set; }
        public int TotalShifts { get; set; }
        public double AttendancePercentage { get; set; }
    }
}