using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using HRManagementSystems.Models.ViewModels;
using HRManagementSystems.Service.Attendance;
using HRManagementSystems.Service.Shift;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AttendanceSummary = HRManagementSystems.Models.ViewModels.AttendanceSummary;

namespace HRManagementSystems.Service.Report
{
    public class ReportService : IReport
    {
        private readonly DatabaseConnection _context;
        private readonly IShiftService _shiftService;
        private readonly IAttendanceService _attendanceService;
        private readonly ILogger<ReportService> _logger;

        public ReportService(
            DatabaseConnection context,
            IShiftService shiftService,
            IAttendanceService attendanceService,
            ILogger<ReportService> logger)
        {
            _context = context;
            _shiftService = shiftService;
            _attendanceService = attendanceService;
            _logger = logger;
        }

        // ================= ATTENDANCE REPORTS =================
        public async Task<AttendanceReportViewModel> GenerateAttendanceReportAsync(
            DateTime fromDate, DateTime toDate, int? shiftId = null, string? department = null)
        {
            try
            {
                var employeeShiftsDict = await _context.EmployeeShifts
                    .Include(es => es.Shift)
                    .Where(es => es.IsCurrent)
                    .Select(es => new
                    {
                        es.EmployeeId,
                        ShiftName = es.Shift.ShiftName,
                        ShiftId = es.ShiftId
                    })
                    .ToDictionaryAsync(x => x.EmployeeId, x => new
                    {
                        x.ShiftName,
                        x.ShiftId
                    });

                var query = _context.Attendances
                    .Include(a => a.Employee)
                    .Where(a => a.PunchTime.Date >= fromDate.Date && a.PunchTime.Date <= toDate.Date)
                    .AsQueryable();

                if (shiftId.HasValue && shiftId > 0)
                {
                    var employeeIdsInShift = await _context.EmployeeShifts
                        .Where(es => es.ShiftId == shiftId && es.IsCurrent)
                        .Select(es => es.EmployeeId)
                        .ToListAsync();
                    query = query.Where(a => employeeIdsInShift.Contains(a.EmployeeId));
                }

                if (!string.IsNullOrEmpty(department))
                {
                    query = query.Where(a => a.Employee.Department == department);
                }

                var attendanceRecords = await query.ToListAsync();

                var reportData = attendanceRecords
                    .GroupBy(a => new { a.EmployeeId, Date = a.PunchTime.Date })
                    .Select(g =>
                    {
                        var employee = g.First().Employee;
                        string shiftName = "Not Assigned";
                        if (employeeShiftsDict.TryGetValue(g.Key.EmployeeId, out var shiftInfo))
                        {
                            shiftName = shiftInfo.ShiftName;
                        }

                        var inTime = g.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault()?.PunchTime;
                        var outTime = g.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault()?.PunchTime;
                        var workingHours = CalculateWorkingHours(g.ToList());
                        var lateBy = CalculateLateTime(g.ToList());
                        var earlyBy = CalculateEarlyOut(g.ToList());
                        var overtime = CalculateOvertime(g.ToList());
                        var status = DetermineAttendanceStatus(g.ToList());
                        var remarks = GetAttendanceRemarks(g.ToList());

                        return new AttendanceReportItem
                        {
                            EmployeeId = g.Key.EmployeeId,
                            EmployeeCode = employee?.EmployeeCode ?? "",
                            EmployeeName = employee?.FullName ?? "",
                            Department = employee?.Department ?? "",
                            Designation = employee?.Designation ?? "",
                            ShiftName = shiftName,
                            Date = g.Key.Date,
                            InTime = inTime,
                            OutTime = outTime,
                            WorkingHours = workingHours,
                            LateBy = lateBy,
                            EarlyBy = earlyBy,
                            Overtime = overtime,
                            Status = status,
                            Remarks = remarks
                        };
                    })
                    .OrderBy(r => r.Date)
                    .ThenBy(r => r.EmployeeCode)
                    .ToList();

                string selectedShiftName = "All";
                if (shiftId.HasValue && shiftId > 0)
                {
                    var shift = await _context.shifts.FindAsync(shiftId.Value);
                    if (shift != null)
                    {
                        selectedShiftName = shift.ShiftName;
                    }
                }

                var summary = CalculateAttendanceSummary(reportData);

                return new AttendanceReportViewModel
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    ShiftId = shiftId,
                    Department = department,
                    ShiftName = selectedShiftName,
                    ReportItems = reportData,
                    ReportDate = DateTime.Now,
                    TotalEmployees = reportData.Select(r => r.EmployeeId).Distinct().Count(),
                    TotalWorkingDays = (toDate.Date - fromDate.Date).Days + 1,
                    TotalRecords = reportData.Count,
                    PresentCount = summary.TotalPresent,
                    AbsentCount = summary.TotalAbsent,
                    HalfDayCount = summary.TotalHalfDay,
                    Summary = summary
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating attendance report");
                throw;
            }
        }

        public async Task<EmployeeAttendanceReport> GenerateEmployeeAttendanceReportAsync(
            int employeeId, DateTime fromDate, DateTime toDate)
        {
            try
            {
                var employee = await _context.Employees
                    .Include(e => e.Shift)
                    .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

                if (employee == null)
                    throw new ArgumentException("Employee not found");

                var attendances = await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId &&
                               a.PunchTime.Date >= fromDate.Date &&
                               a.PunchTime.Date <= toDate.Date)
                    .OrderBy(a => a.PunchTime)
                    .ToListAsync();

                var attendanceDays = attendances
                    .GroupBy(a => a.PunchTime.Date)
                    .Select(g => new EmployeeAttendanceDay
                    {
                        Date = g.Key,
                        InTime = g.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                        OutTime = g.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                        WorkingHours = CalculateWorkingHours(g.ToList()),
                        LateMinutes = CalculateLateMinutes(g.ToList()),
                        EarlyMinutes = CalculateEarlyMinutes(g.ToList()),
                        Status = DetermineAttendanceStatus(g.ToList()),
                        Remarks = GetDailyRemarks(g.ToList())
                    })
                    .ToList();

                var summary = CalculateEmployeeSummary(attendanceDays);

                return new EmployeeAttendanceReport
                {
                    EmployeeId = employeeId,
                    EmployeeCode = employee.EmployeeCode,
                    EmployeeName = employee.FullName,
                    Department = employee.Department,
                    Designation = employee.Designation,
                    ShiftName = employee.Shift?.ShiftName ?? "Not Assigned",
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    AttendanceDays = attendanceDays,
                    Summary = summary
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating employee attendance report for {employeeId}");
                throw;
            }
        }

        public async Task<DailyAttendanceReport> GenerateDailyAttendanceReportAsync(DateTime date)
        {
            try
            {
                var attendances = await _context.Attendances
                    .Include(a => a.Employee)
                    .ThenInclude(e => e.Shift)
                    .Where(a => a.PunchTime.Date == date.Date)
                    .ToListAsync();

                var allEmployees = await _context.Employees
                    .Include(e => e.Shift)
                    .Where(e => e.IsActive)
                    .ToListAsync();

                var dailyReport = new List<DailyAttendanceItem>();

                foreach (var employee in allEmployees)
                {
                    var empAttendances = attendances
                        .Where(a => a.EmployeeId == employee.EmployeeId)
                        .ToList();

                    dailyReport.Add(new DailyAttendanceItem
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeCode = employee.EmployeeCode,
                        EmployeeName = employee.FullName,
                        Department = employee.Department,
                        ShiftName = employee.Shift?.ShiftName ?? "Not Assigned",
                        InTime = empAttendances.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                        OutTime = empAttendances.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                        WorkingHours = CalculateWorkingHours(empAttendances),
                        LateBy = CalculateLateTime(empAttendances),
                        Status = empAttendances.Any() ? "Present" : "Absent",
                        Remarks = GetDailyRemarks(empAttendances)
                    });
                }

                return new DailyAttendanceReport
                {
                    Date = date,
                    ReportDate = DateTime.Now,
                    TotalEmployees = allEmployees.Count,
                    PresentCount = dailyReport.Count(r => r.Status == "Present"),
                    AbsentCount = dailyReport.Count(r => r.Status == "Absent"),
                    LateCount = dailyReport.Count(r => !string.IsNullOrEmpty(r.LateBy)),
                    AttendanceItems = dailyReport.OrderBy(r => r.EmployeeCode).ToList()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating daily attendance report for {date}");
                throw;
            }
        }

        public async Task<MonthlyAttendanceReport> GenerateMonthlyAttendanceReportAsync(int month, int year)
        {
            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);

                var allEmployees = await _context.Employees
                    .Where(e => e.IsActive)
                    .ToListAsync();

                var report = new MonthlyAttendanceReport
                {
                    Month = month,
                    Year = year,
                    MonthName = startDate.ToString("MMMM"),
                    GeneratedDate = DateTime.Now,
                    EmployeeReports = new List<EmployeeMonthlyAttendance>()
                };

                foreach (var employee in allEmployees)
                {
                    var attendanceReport = await GenerateEmployeeAttendanceReportAsync(
                        employee.EmployeeId, startDate, endDate);

                    report.EmployeeReports.Add(new EmployeeMonthlyAttendance
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeCode = employee.EmployeeCode,
                        EmployeeName = employee.FullName,
                        Department = employee.Department,
                        PresentDays = attendanceReport.Summary.PresentDays,
                        AbsentDays = attendanceReport.Summary.AbsentDays,
                        LateDays = attendanceReport.Summary.LateDays,
                        TotalWorkingHours = attendanceReport.Summary.TotalWorkingHours,
                        AverageWorkingHours = attendanceReport.Summary.AverageWorkingHours
                    });
                }

                report.TotalEmployees = allEmployees.Count;
                report.TotalPresentDays = report.EmployeeReports.Sum(r => r.PresentDays);
                report.TotalAbsentDays = report.EmployeeReports.Sum(r => r.AbsentDays);
                report.TotalLateDays = report.EmployeeReports.Sum(r => r.LateDays);

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating monthly report for {month}/{year}");
                throw;
            }
        }

        // ================= SHIFT REPORTS =================
        public async Task<ShiftReportViewModel> GenerateShiftWiseReportAsync(
            int shiftId, DateTime fromDate, DateTime toDate)
        {
            try
            {
                var shift = await _context.shifts.FindAsync(shiftId);
                if (shift == null)
                    throw new ArgumentException("Shift not found");

                var employeeShifts = await _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Include(es => es.Shift)
                    .Where(es => es.ShiftId == shiftId &&
                                es.EffectiveFrom.Date <= toDate.Date &&
                                (!es.EffectiveTo.HasValue || es.EffectiveTo.Value.Date >= fromDate.Date))
                    .ToListAsync();

                var employeeIds = employeeShifts.Select(es => es.EmployeeId).Distinct().ToList();

                var attendances = await _context.Attendances
                    .Include(a => a.Employee)
                    .Where(a => employeeIds.Contains(a.EmployeeId) &&
                               a.PunchTime.Date >= fromDate.Date &&
                               a.PunchTime.Date <= toDate.Date)
                    .ToListAsync();

                var reportItems = new List<ShiftAttendanceItem>();

                foreach (var empShift in employeeShifts)
                {
                    var empAttendances = attendances
                        .Where(a => a.EmployeeId == empShift.EmployeeId)
                        .ToList();

                    var attendanceDays = empAttendances
                        .GroupBy(a => a.PunchTime.Date)
                        .Select(g => new ShiftAttendanceDay
                        {
                            Date = g.Key,
                            InTime = g.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                            OutTime = g.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault()?.PunchTime,
                            WorkingHours = CalculateWorkingHours(g.ToList()),
                            LateMinutes = CalculateLateMinutes(g.ToList()),
                            Status = DetermineAttendanceStatus(g.ToList())
                        })
                        .ToList();

                    reportItems.Add(new ShiftAttendanceItem
                    {
                        EmployeeId = empShift.EmployeeId,
                        EmployeeCode = empShift.Employee?.EmployeeCode ?? "",
                        EmployeeName = empShift.Employee?.FullName ?? "",
                        Department = empShift.Employee?.Department ?? "",
                        EffectiveFrom = empShift.EffectiveFrom,
                        EffectiveTo = empShift.EffectiveTo,
                        IsCurrent = empShift.IsCurrent,
                        AttendanceDays = attendanceDays,
                        TotalPresentDays = attendanceDays.Count(d => d.Status == "Present"),
                        TotalLateDays = attendanceDays.Count(d => d.LateMinutes > 0)
                    });
                }

                return new ShiftReportViewModel
                {
                    ShiftId = shiftId,
                    ShiftName = shift.ShiftName,
                    ShiftCode = shift.ShiftCode,
                    StartTime = shift.StartTime,
                    EndTime = shift.EndTime,
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    TotalEmployees = employeeIds.Count,
                    ShiftItems = reportItems.OrderBy(r => r.EmployeeCode).ToList()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating shift report for shift {shiftId}");
                throw;
            }
        }

        public async Task<ShiftEmployeeReport> GenerateShiftEmployeeReportAsync()
        {
            try
            {
                var shifts = await _context.shifts
                    .Where(s => s.IsActive)
                    .ToListAsync();

                var report = new ShiftEmployeeReport
                {
                    GeneratedDate = DateTime.Now,
                    ShiftDetails = new List<ShiftDetail>()
                };

                foreach (var shift in shifts)
                {
                    var employeeCount = await _context.EmployeeShifts
                        .CountAsync(es => es.ShiftId == shift.ShiftId && es.IsCurrent);

                    report.ShiftDetails.Add(new ShiftDetail
                    {
                        ShiftId = shift.ShiftId,
                        ShiftName = shift.ShiftName,
                        ShiftCode = shift.ShiftCode,
                        StartTime = shift.StartTime,
                        EndTime = shift.EndTime,
                        TotalHours = (shift.EndTime - shift.StartTime).TotalHours,
                        EmployeeCount = employeeCount,
                        IsActive = shift.IsActive
                    });
                }

                report.TotalShifts = shifts.Count;
                report.TotalEmployees = report.ShiftDetails.Sum(s => s.EmployeeCount);

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating shift employee report");
                throw;
            }
        }

        public async Task<ShiftChangeReport> GenerateShiftChangeReportAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var shiftChanges = await _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Include(es => es.Shift)
                    .Where(es => es.CreatedDate >= fromDate && es.CreatedDate <= toDate)
                    .OrderByDescending(es => es.CreatedDate)
                    .ToListAsync();

                var report = shiftChanges
                    .Select(es => new ShiftChangeItem
                    {
                        EmployeeId = es.EmployeeId,
                        EmployeeCode = es.Employee?.EmployeeCode ?? "",
                        EmployeeName = es.Employee?.FullName ?? "",
                        NewShiftId = es.ShiftId,
                        NewShiftName = es.Shift?.ShiftName ?? "",
                        ChangeDate = es.EffectiveFrom,
                        EffectiveFrom = es.EffectiveFrom,
                        EffectiveTo = es.EffectiveTo,
                        IsTemporary = es.IsTemporary,
                        ChangeTime = es.CreatedDate
                    })
                    .ToList();

                return new ShiftChangeReport
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    TotalChanges = report.Count,
                    PermanentChanges = report.Count(r => !r.IsTemporary),
                    TemporaryChanges = report.Count(r => r.IsTemporary),
                    ChangeItems = report
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating shift change report");
                throw;
            }
        }

        // ================= SUMMARY REPORTS =================
        public async Task<AttendanceSummaryReport> GenerateAttendanceSummaryReportAsync(
            DateTime fromDate, DateTime toDate)
        {
            try
            {
                var allEmployees = await _context.Employees
                    .Where(e => e.IsActive)
                    .ToListAsync();

                var attendances = await _context.Attendances
                    .Where(a => a.PunchTime.Date >= fromDate.Date &&
                               a.PunchTime.Date <= toDate.Date)
                    .ToListAsync();

                var summary = new AttendanceSummaryReport
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    TotalEmployees = allEmployees.Count,
                    DepartmentSummaries = new List<DepartmentSummary>()
                };

                var departments = allEmployees
                    .Select(e => e.Department)
                    .Distinct()
                    .Where(d => !string.IsNullOrEmpty(d))
                    .ToList();

                foreach (var dept in departments)
                {
                    var deptEmployees = allEmployees
                        .Where(e => e.Department == dept)
                        .Select(e => e.EmployeeId)
                        .ToList();

                    var deptAttendances = attendances
                        .Where(a => deptEmployees.Contains(a.EmployeeId))
                        .ToList();

                    var presentCount = deptAttendances
                        .GroupBy(a => new { a.EmployeeId, a.PunchTime.Date })
                        .Select(g => g.Key.EmployeeId)
                        .Distinct()
                        .Count();

                    var lateCount = deptAttendances
                        .Where(a => a.PunchType == "IN")
                        .GroupBy(a => new { a.EmployeeId, a.PunchTime.Date })
                        .Count(g => g.Any(x => x.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0)));

                    summary.DepartmentSummaries.Add(new DepartmentSummary
                    {
                        DepartmentName = dept,
                        EmployeeCount = deptEmployees.Count,
                        PresentCount = presentCount,
                        AbsentCount = deptEmployees.Count - presentCount,
                        LateCount = lateCount,
                        AttendancePercentage = deptEmployees.Count > 0 ?
                            (presentCount * 100.0 / deptEmployees.Count) : 0
                    });
                }

                var totalPresent = attendances
                    .GroupBy(a => new { a.EmployeeId, a.PunchTime.Date })
                    .Select(g => g.Key.EmployeeId)
                    .Distinct()
                    .Count();

                summary.TotalPresent = totalPresent;
                summary.TotalAbsent = allEmployees.Count - totalPresent;
                summary.TotalLate = attendances
                    .Where(a => a.PunchType == "IN")
                    .GroupBy(a => new { a.EmployeeId, a.PunchTime.Date })
                    .Count(g => g.Any(x => x.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0)));

                summary.OverallAttendancePercentage = allEmployees.Count > 0 ?
                    (totalPresent * 100.0 / allEmployees.Count) : 0;

                return summary;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating attendance summary report");
                throw;
            }
        }

        public async Task<LateEarlyReport> GenerateLateEarlyReportAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var attendances = await _context.Attendances
                    .Include(a => a.Employee)
                    .ThenInclude(e => e.Shift)
                    .Where(a => a.PunchTime.Date >= fromDate.Date &&
                               a.PunchTime.Date <= toDate.Date)
                    .ToListAsync();

                var lateRecords = new List<LateEarlyRecord>();
                var earlyRecords = new List<LateEarlyRecord>();

                var dailyGroups = attendances
                    .GroupBy(a => new { a.EmployeeId, Date = a.PunchTime.Date })
                    .ToList();

                foreach (var group in dailyGroups)
                {
                    var inRecords = group.Where(x => x.PunchType == "IN").ToList();
                    var outRecords = group.Where(x => x.PunchType == "OUT").ToList();

                    if (inRecords.Any())
                    {
                        var firstIn = inRecords.Min(x => x.PunchTime);
                        var employee = group.First().Employee;
                        var shift = employee?.Shift;

                        if (shift != null)
                        {
                            var shiftStart = firstIn.Date.Add(shift.StartTime);
                            var graceTime = shiftStart.AddMinutes(shift.GraceIn);

                            if (firstIn > graceTime)
                            {
                                lateRecords.Add(new LateEarlyRecord
                                {
                                    EmployeeId = group.Key.EmployeeId,
                                    EmployeeCode = employee?.EmployeeCode ?? "",
                                    EmployeeName = employee?.FullName ?? "",
                                    Date = group.Key.Date,
                                    Time = firstIn,
                                    Type = "Late",
                                    MinutesLate = (int)(firstIn - graceTime).TotalMinutes,
                                    ShiftName = shift.ShiftName,
                                    Remarks = "Late arrival"
                                });
                            }
                        }
                    }

                    if (outRecords.Any())
                    {
                        var lastOut = outRecords.Max(x => x.PunchTime);
                        var employee = group.First().Employee;
                        var shift = employee?.Shift;

                        if (shift != null)
                        {
                            var shiftEnd = lastOut.Date.Add(shift.EndTime);
                            var earlyOutTime = shiftEnd.AddMinutes(-shift.GraceOut);

                            if (lastOut < earlyOutTime)
                            {
                                earlyRecords.Add(new LateEarlyRecord
                                {
                                    EmployeeId = group.Key.EmployeeId,
                                    EmployeeCode = employee?.EmployeeCode ?? "",
                                    EmployeeName = employee?.FullName ?? "",
                                    Date = group.Key.Date,
                                    Time = lastOut,
                                    Type = "Early Out",
                                    MinutesLate = (int)(earlyOutTime - lastOut).TotalMinutes,
                                    ShiftName = shift.ShiftName,
                                    Remarks = "Early departure"
                                });
                            }
                        }
                    }
                }

                return new LateEarlyReport
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    TotalLateRecords = lateRecords.Count,
                    TotalEarlyRecords = earlyRecords.Count,
                    LateRecords = lateRecords.OrderByDescending(r => r.Date).ThenBy(r => r.MinutesLate).ToList(),
                    EarlyRecords = earlyRecords.OrderByDescending(r => r.Date).ThenBy(r => r.MinutesLate).ToList(),
                    MostLateEmployee = lateRecords.GroupBy(r => r.EmployeeId)
                        .Select(g => new { EmployeeId = g.Key, Count = g.Count() })
                        .OrderByDescending(x => x.Count)
                        .FirstOrDefault()?.EmployeeId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating late/early report");
                throw;
            }
        }

        public async Task<AbsentReport> GenerateAbsentReportAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var allEmployees = await _context.Employees
                    .Where(e => e.IsActive)
                    .ToListAsync();

                var attendances = await _context.Attendances
                    .Where(a => a.PunchTime.Date >= fromDate.Date &&
                               a.PunchTime.Date <= toDate.Date)
                    .ToListAsync();

                var absentRecords = new List<AbsentRecord>();

                for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
                {
                    var presentEmployeeIds = attendances
                        .Where(a => a.PunchTime.Date == date)
                        .Select(a => a.EmployeeId)
                        .Distinct()
                        .ToList();

                    var absentEmployeeIds = allEmployees
                        .Where(e => !presentEmployeeIds.Contains(e.EmployeeId))
                        .Select(e => e.EmployeeId)
                        .ToList();

                    foreach (var employeeId in absentEmployeeIds)
                    {
                        var employee = allEmployees.First(e => e.EmployeeId == employeeId);
                        absentRecords.Add(new AbsentRecord
                        {
                            EmployeeId = employeeId,
                            EmployeeCode = employee.EmployeeCode,
                            EmployeeName = employee.FullName,
                            Department = employee.Department,
                            Date = date,
                            Day = date.DayOfWeek.ToString(),
                            Remarks = "Absent"
                        });
                    }
                }

                var groupedAbsences = absentRecords
                    .GroupBy(a => a.EmployeeId)
                    .Select(g => new EmployeeAbsentSummary
                    {
                        EmployeeId = g.Key,
                        EmployeeCode = g.First().EmployeeCode,
                        EmployeeName = g.First().EmployeeName,
                        Department = g.First().Department,
                        TotalAbsentDays = g.Count(),
                        AbsentDates = g.Select(x => x.Date).OrderBy(d => d).ToList(),
                        LastAbsentDate = g.Max(x => x.Date)
                    })
                    .OrderByDescending(x => x.TotalAbsentDays)
                    .ThenBy(x => x.EmployeeCode)
                    .ToList();

                return new AbsentReport
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedDate = DateTime.Now,
                    TotalAbsentDays = absentRecords.Count,
                    TotalEmployeesAbsent = groupedAbsences.Count,
                    AbsentRecords = absentRecords.OrderBy(r => r.Date).ThenBy(r => r.EmployeeCode).ToList(),
                    EmployeeAbsentSummaries = groupedAbsences,
                    MostAbsentEmployee = groupedAbsences.FirstOrDefault()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating absent report");
                throw;
            }
        }

        // ================= PDF GENERATION (PdfSharpCore) =================
        public async Task<byte[]> GenerateAttendancePDFReportAsync(AttendanceReportViewModel reportData)
        {
            try
            {
                using var memoryStream = new MemoryStream();
                var document = new PdfDocument();
                var page = document.AddPage();
                page.Size = PdfSharpCore.PageSize.A4;
                var gfx = XGraphics.FromPdfPage(page);

                // Font setup - PdfSharpCore-এ XFontStyle.Bold ব্যবহার করুন
                var fontTitle = new XFont("Arial", 16, XFontStyle.Bold);
                var fontHeader = new XFont("Arial", 10, XFontStyle.Bold);
                var fontNormal = new XFont("Arial", 9);
                var fontSmall = new XFont("Arial", 8);

                // Colors
                var headerColor = XColor.FromArgb(79, 129, 189);
                var alternateColor = XColor.FromArgb(240, 240, 240);

                // Title
                gfx.DrawString("ATTENDANCE REPORT", fontTitle, XBrushes.Black,
                    new XRect(0, 30, page.Width, 30), XStringFormats.TopCenter);

                // Report Info
                int yPos = 70;
                gfx.DrawString($"Period: {reportData.FromDate:dd-MMM-yyyy} to {reportData.ToDate:dd-MMM-yyyy}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 20;

                if (!string.IsNullOrEmpty(reportData.Department))
                {
                    gfx.DrawString($"Department: {reportData.Department}",
                        fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                if (!string.IsNullOrEmpty(reportData.ShiftName) && reportData.ShiftName != "All")
                {
                    gfx.DrawString($"Shift: {reportData.ShiftName}",
                        fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                gfx.DrawString($"Generated: {reportData.ReportDate:dd-MMM-yyyy hh:mm tt}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 30;

                // Summary
                gfx.DrawString($"Employees: {reportData.TotalEmployees} | Days: {reportData.TotalWorkingDays} | Records: {reportData.TotalRecords}",
                    new XFont("Arial", 10, XFontStyle.Bold), XBrushes.Black,
                    new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 25;

                // Table Headers
                double tableWidth = page.Width - 100;
                double[] columnWidths = { 70, 60, 90, 70, 60, 60, 60, 50, 50, 50, 50, 50, 60 };
                string[] headers = {
                    "Date", "Emp Code", "Employee", "Department", "Designation",
                    "Shift", "In Time", "Out Time", "Late By", "Early By",
                    "Overtime", "Status", "Remarks"
                };

                // Draw header
                double xPos = 50;
                for (int i = 0; i < headers.Length; i++)
                {
                    gfx.DrawRectangle(new XSolidBrush(headerColor), new XRect(xPos, yPos, columnWidths[i], 25));
                    gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, columnWidths[i], 25));
                    gfx.DrawString(headers[i], fontHeader, XBrushes.White,
                        new XRect(xPos + 2, yPos, columnWidths[i] - 4, 25), XStringFormats.CenterLeft);
                    xPos += columnWidths[i];
                }
                yPos += 25;

                // Table Data
                if (reportData.ReportItems != null && reportData.ReportItems.Any())
                {
                    int rowCount = 0;
                    int pageNumber = 1;
                    int totalRows = reportData.ReportItems.Count();

                    foreach (var item in reportData.ReportItems)
                    {
                        if (yPos > page.Height - 50)
                        {
                            // Add new page
                            page = document.AddPage();
                            gfx = XGraphics.FromPdfPage(page);
                            pageNumber++;
                            yPos = 50;

                            // Redraw header
                            xPos = 50;
                            for (int i = 0; i < headers.Length; i++)
                            {
                                gfx.DrawRectangle(new XSolidBrush(headerColor), new XRect(xPos, yPos, columnWidths[i], 25));
                                gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, columnWidths[i], 25));
                                gfx.DrawString(headers[i], fontHeader, XBrushes.White,
                                    new XRect(xPos + 2, yPos, columnWidths[i] - 4, 25), XStringFormats.CenterLeft);
                                xPos += columnWidths[i];
                            }
                            yPos += 25;
                        }

                        // Row background
                        var rowBrush = rowCount % 2 == 0 ? XBrushes.White : new XSolidBrush(alternateColor);
                        xPos = 50;

                        // Draw row background
                        gfx.DrawRectangle(rowBrush, new XRect(xPos, yPos, tableWidth, 20));
                        gfx.DrawRectangle(XPens.LightGray, new XRect(xPos, yPos, tableWidth, 20));

                        // Fill cells
                        DrawTableCell(gfx, xPos, yPos, columnWidths[0], item.Date.ToString("dd-MMM-yyyy"), fontSmall);
                        xPos += columnWidths[0];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[1], item.EmployeeCode, fontSmall);
                        xPos += columnWidths[1];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[2], item.EmployeeName, fontSmall);
                        xPos += columnWidths[2];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[3], item.Department, fontSmall);
                        xPos += columnWidths[3];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[4], item.Designation, fontSmall);
                        xPos += columnWidths[4];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[5], item.ShiftName, fontSmall);
                        xPos += columnWidths[5];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[6], item.InTime?.ToString("hh:mm tt") ?? "-", fontSmall);
                        xPos += columnWidths[6];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[7], item.OutTime?.ToString("hh:mm tt") ?? "-", fontSmall);
                        xPos += columnWidths[7];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[8], item.LateBy ?? "-", fontSmall);
                        xPos += columnWidths[8];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[9], item.EarlyBy ?? "-", fontSmall);
                        xPos += columnWidths[9];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[10], item.Overtime ?? "-", fontSmall);
                        xPos += columnWidths[10];

                        // Status with color
                        XBrush statusBrush = XBrushes.Black;
                        if (item.Status?.ToLower() == "present")
                            statusBrush = XBrushes.Green;
                        else if (item.Status?.ToLower() == "absent")
                            statusBrush = XBrushes.Red;
                        else if (item.Status?.ToLower() == "half day")
                            statusBrush = XBrushes.Orange;

                        DrawTableCell(gfx, xPos, yPos, columnWidths[11], item.Status ?? "-", fontSmall, statusBrush);
                        xPos += columnWidths[11];

                        DrawTableCell(gfx, xPos, yPos, columnWidths[12], item.Remarks ?? "-", fontSmall);

                        yPos += 20;
                        rowCount++;
                    }

                    // Add footer
                    gfx.DrawString($"Page {pageNumber} | Total Records: {totalRows} | Generated on {DateTime.Now:dd-MMM-yyyy HH:mm}",
                        new XFont("Arial", 8), XBrushes.Gray,
                        new XRect(50, page.Height - 30, page.Width - 100, 20), XStringFormats.Center);
                }
                else
                {
                    gfx.DrawString("No attendance records found for the selected criteria.",
                        new XFont("Arial", 12), XBrushes.Red,
                        new XRect(50, yPos, tableWidth, 30), XStringFormats.Center);
                }

                document.Save(memoryStream, false);
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating PDF report");
                throw;
            }
        }

        private void DrawTableCell(XGraphics gfx, double x, double y, double width, string text, XFont font, XBrush brush = null)
        {
            gfx.DrawString(text, font, brush ?? XBrushes.Black,
                new XRect(x + 2, y, width - 4, 20), XStringFormats.CenterLeft);
        }

        public async Task<byte[]> GenerateShiftPDFReportAsync(ShiftReportViewModel reportData)
        {
            try
            {
                using var memoryStream = new MemoryStream();
                var document = new PdfDocument();
                var page = document.AddPage();
                page.Size = PdfSharpCore.PageSize.A4;
                var gfx = XGraphics.FromPdfPage(page);

                var fontTitle = new XFont("Arial", 16, XFontStyle.Bold);
                var fontNormal = new XFont("Arial", 10);

                // Title
                gfx.DrawString($"SHIFT REPORT - {reportData.ShiftName}", fontTitle, XBrushes.Black,
                    new XRect(0, 40, page.Width, 30), XStringFormats.TopCenter);

                // Report Info
                int yPos = 80;
                gfx.DrawString($"Period: {reportData.FromDate:dd-MMM-yyyy} to {reportData.ToDate:dd-MMM-yyyy}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 20;

                gfx.DrawString($"Shift Time: {reportData.StartTime:hh\\:mm} to {reportData.EndTime:hh\\:mm}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 20;

                gfx.DrawString($"Total Employees: {reportData.TotalEmployees}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 30;

                // Table Headers
                string[] headers = { "Emp Code", "Employee Name", "Department", "Present Days", "Late Days" };
                double[] widths = { 80, 150, 120, 80, 80 };
                double xPos = 50;

                for (int i = 0; i < headers.Length; i++)
                {
                    gfx.DrawRectangle(XBrushes.LightBlue, new XRect(xPos, yPos, widths[i], 25));
                    gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, widths[i], 25));
                    gfx.DrawString(headers[i], new XFont("Arial", 10, XFontStyle.Bold), XBrushes.Black,
                        new XRect(xPos + 2, yPos, widths[i] - 4, 25), XStringFormats.CenterLeft);
                    xPos += widths[i];
                }
                yPos += 25;

                // Table Data
                if (reportData.ShiftItems != null && reportData.ShiftItems.Any())
                {
                    foreach (var item in reportData.ShiftItems)
                    {
                        if (yPos > page.Height - 50)
                        {
                            page = document.AddPage();
                            gfx = XGraphics.FromPdfPage(page);
                            yPos = 50;

                            xPos = 50;
                            for (int i = 0; i < headers.Length; i++)
                            {
                                gfx.DrawRectangle(XBrushes.LightBlue, new XRect(xPos, yPos, widths[i], 25));
                                gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, widths[i], 25));
                                gfx.DrawString(headers[i], new XFont("Arial", 10, XFontStyle.Bold), XBrushes.Black,
                                    new XRect(xPos + 2, yPos, widths[i] - 4, 25), XStringFormats.CenterLeft);
                                xPos += widths[i];
                            }
                            yPos += 25;
                        }

                        xPos = 50;
                        DrawTableCell(gfx, xPos, yPos, widths[0], item.EmployeeCode, fontNormal);
                        xPos += widths[0];

                        DrawTableCell(gfx, xPos, yPos, widths[1], item.EmployeeName, fontNormal);
                        xPos += widths[1];

                        DrawTableCell(gfx, xPos, yPos, widths[2], item.Department, fontNormal);
                        xPos += widths[2];

                        DrawTableCell(gfx, xPos, yPos, widths[3], item.TotalPresentDays.ToString(), fontNormal);
                        xPos += widths[3];

                        DrawTableCell(gfx, xPos, yPos, widths[4], item.TotalLateDays.ToString(), fontNormal);

                        yPos += 20;
                    }
                }

                document.Save(memoryStream, false);
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating shift PDF report");
                throw;
            }
        }

        public async Task<byte[]> GenerateSummaryPDFReportAsync(AttendanceSummaryReport reportData)
        {
            try
            {
                using var memoryStream = new MemoryStream();
                var document = new PdfDocument();
                var page = document.AddPage();
                page.Size = PdfSharpCore.PageSize.A4;
                var gfx = XGraphics.FromPdfPage(page);

                var fontTitle = new XFont("Arial", 18, XFontStyle.Bold);
                var fontHeader = new XFont("Arial", 12, XFontStyle.Bold);
                var fontNormal = new XFont("Arial", 10);

                // Title
                gfx.DrawString("ATTENDANCE SUMMARY REPORT", fontTitle, XBrushes.Blue,
                    new XRect(0, 40, page.Width, 30), XStringFormats.TopCenter);

                // Report Info
                int yPos = 80;
                gfx.DrawString($"Period: {reportData.FromDate:dd-MMM-yyyy} to {reportData.ToDate:dd-MMM-yyyy}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 25;

                gfx.DrawString($"Generated: {reportData.GeneratedDate:dd-MMM-yyyy hh:mm tt}",
                    fontNormal, XBrushes.Black, new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 40;

                // Overall Summary
                gfx.DrawString("Overall Summary", fontHeader, XBrushes.Black,
                    new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                yPos += 30;

                string[] summaryLabels = { "Total Employees", "Present", "Absent", "Late Arrivals", "Attendance %" };
                string[] summaryValues = {
                    reportData.TotalEmployees.ToString(),
                    reportData.TotalPresent.ToString(),
                    reportData.TotalAbsent.ToString(),
                    reportData.TotalLate.ToString(),
                    $"{reportData.OverallAttendancePercentage:F1}%"
                };

                double boxWidth = 150;
                double boxHeight = 60;
                double xPos = 50;

                for (int i = 0; i < summaryLabels.Length; i++)
                {
                    gfx.DrawRectangle(XBrushes.LightGray, new XRect(xPos, yPos, boxWidth, boxHeight));
                    gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, boxWidth, boxHeight));

                    gfx.DrawString(summaryLabels[i], fontNormal, XBrushes.Black,
                        new XRect(xPos + 5, yPos + 5, boxWidth - 10, 20), XStringFormats.TopLeft);

                    gfx.DrawString(summaryValues[i], new XFont("Arial", 14, XFontStyle.Bold),
                        i == 4 ? XBrushes.Green : XBrushes.Blue,
                        new XRect(xPos + 5, yPos + 25, boxWidth - 10, 30), XStringFormats.TopLeft);

                    xPos += boxWidth + 10;

                    if (xPos + boxWidth > page.Width - 50)
                    {
                        xPos = 50;
                        //  yPos += boxHeight + 10;
                        yPos += (int)(boxHeight + 30);
                    }
                }

                yPos += (int)(boxHeight + 10);

                // Department Summary
                if (reportData.DepartmentSummaries != null && reportData.DepartmentSummaries.Any())
                {
                    gfx.DrawString("Department-wise Summary", fontHeader, XBrushes.Black,
                        new XRect(50, yPos, page.Width - 100, 20), XStringFormats.TopLeft);
                    yPos += 30;

                    string[] deptHeaders = { "Department", "Employees", "Present", "Absent", "Late", "%" };
                    double[] deptWidths = { 150, 80, 80, 80, 80, 80 };
                    xPos = 50;

                    // Table Header
                    for (int i = 0; i < deptHeaders.Length; i++)
                    {
                        gfx.DrawRectangle(XBrushes.LightBlue, new XRect(xPos, yPos, deptWidths[i], 25));
                        gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, deptWidths[i], 25));
                        gfx.DrawString(deptHeaders[i], new XFont("Arial", 10, XFontStyle.Bold), XBrushes.Black,
                            new XRect(xPos + 2, yPos, deptWidths[i] - 4, 25), XStringFormats.Center);
                        xPos += deptWidths[i];
                    }
                    yPos += 25;

                    // Table Data
                    foreach (var dept in reportData.DepartmentSummaries)
                    {
                        if (yPos > page.Height - 50)
                        {
                            page = document.AddPage();
                            gfx = XGraphics.FromPdfPage(page);
                            yPos = 50;

                            xPos = 50;
                            for (int i = 0; i < deptHeaders.Length; i++)
                            {
                                gfx.DrawRectangle(XBrushes.LightBlue, new XRect(xPos, yPos, deptWidths[i], 25));
                                gfx.DrawRectangle(XPens.Black, new XRect(xPos, yPos, deptWidths[i], 25));
                                gfx.DrawString(deptHeaders[i], new XFont("Arial", 10, XFontStyle.Bold), XBrushes.Black,
                                    new XRect(xPos + 2, yPos, deptWidths[i] - 4, 25), XStringFormats.Center);
                                xPos += deptWidths[i];
                            }
                            yPos += 25;
                        }

                        xPos = 50;
                        string[] deptValues = {
                            dept.DepartmentName,
                            dept.EmployeeCount.ToString(),
                            dept.PresentCount.ToString(),
                            dept.AbsentCount.ToString(),
                            dept.LateCount.ToString(),
                            $"{dept.AttendancePercentage:F1}%"
                        };

                        for (int i = 0; i < deptValues.Length; i++)
                        {
                            gfx.DrawString(deptValues[i], fontNormal, XBrushes.Black,
                                new XRect(xPos + 2, yPos, deptWidths[i] - 4, 20), XStringFormats.Center);
                            gfx.DrawRectangle(XPens.LightGray, new XRect(xPos, yPos, deptWidths[i], 20));
                            xPos += deptWidths[i];
                        }
                        yPos += 20;
                    }
                }

                // Footer
                gfx.DrawString($"Report generated by HR Management System on {DateTime.Now:dd-MMM-yyyy HH:mm}",
                    new XFont("Arial", 8), XBrushes.Gray,
                    new XRect(50, page.Height - 30, page.Width - 100, 20), XStringFormats.Center);

                document.Save(memoryStream, false);
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating summary PDF report");
                throw;
            }
        }

        // ================= EXCEL EXPORT =================
        public async Task<byte[]> ExportAttendanceToExcelAsync(AttendanceReportViewModel reportData)
        {
            try
            {
                ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Attendance Report");

                // Title
                worksheet.Cells[1, 1].Value = "Attendance Report";
                worksheet.Cells[1, 1].Style.Font.Bold = true;
                worksheet.Cells[1, 1].Style.Font.Size = 16;

                worksheet.Cells[2, 1].Value = $"Period: {reportData.FromDate:dd/MM/yyyy} to {reportData.ToDate:dd/MM/yyyy}";
                worksheet.Cells[3, 1].Value = $"Generated: {reportData.ReportDate:dd/MM/yyyy HH:mm}";

                if (!string.IsNullOrEmpty(reportData.Department))
                {
                    worksheet.Cells[4, 1].Value = $"Department: {reportData.Department}";
                }

                if (!string.IsNullOrEmpty(reportData.ShiftName) && reportData.ShiftName != "All")
                {
                    worksheet.Cells[5, 1].Value = $"Shift: {reportData.ShiftName}";
                }

                // Table headers
                int row = 7;
                string[] headers = { "Date", "Employee Code", "Employee Name", "Department", "Shift",
                                   "In Time", "Out Time", "Working Hours", "Late By", "Early By",
                                   "Overtime", "Status", "Remarks" };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[row, i + 1].Value = headers[i];
                    worksheet.Cells[row, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[row, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                    worksheet.Cells[row, i + 1].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                }

                // Table data
                row++;
                foreach (var item in reportData.ReportItems)
                {
                    worksheet.Cells[row, 1].Value = item.Date.ToString("dd/MM/yyyy");
                    worksheet.Cells[row, 2].Value = item.EmployeeCode;
                    worksheet.Cells[row, 3].Value = item.EmployeeName;
                    worksheet.Cells[row, 4].Value = item.Department;
                    worksheet.Cells[row, 5].Value = item.ShiftName;
                    worksheet.Cells[row, 6].Value = item.InTime?.ToString("HH:mm") ?? "-";
                    worksheet.Cells[row, 7].Value = item.OutTime?.ToString("HH:mm") ?? "-";
                    worksheet.Cells[row, 8].Value = item.WorkingHours;
                    worksheet.Cells[row, 8].Style.Numberformat.Format = "0.00";
                    worksheet.Cells[row, 9].Value = item.LateBy;
                    worksheet.Cells[row, 10].Value = item.EarlyBy;
                    worksheet.Cells[row, 11].Value = item.Overtime;
                    worksheet.Cells[row, 12].Value = item.Status;
                    worksheet.Cells[row, 13].Value = item.Remarks;

                    // Status color
                    if (item.Status?.ToLower() == "present")
                        worksheet.Cells[row, 12].Style.Font.Color.SetColor(System.Drawing.Color.Green);
                    else if (item.Status?.ToLower() == "absent")
                        worksheet.Cells[row, 12].Style.Font.Color.SetColor(System.Drawing.Color.Red);
                    else if (item.Status?.ToLower() == "half day")
                        worksheet.Cells[row, 12].Style.Font.Color.SetColor(System.Drawing.Color.Orange);

                    row++;
                }

                // Auto-fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                return package.GetAsByteArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting attendance to Excel");
                throw;
            }
        }

        public async Task<byte[]> ExportShiftToExcelAsync(ShiftReportViewModel reportData)
        {
            try
            {
                ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Shift Report");

                // Title
                worksheet.Cells[1, 1].Value = $"Shift Report - {reportData.ShiftName}";
                worksheet.Cells[1, 1].Style.Font.Bold = true;
                worksheet.Cells[1, 1].Style.Font.Size = 16;

                worksheet.Cells[2, 1].Value = $"Period: {reportData.FromDate:dd/MM/yyyy} to {reportData.ToDate:dd/MM/yyyy}";
                worksheet.Cells[3, 1].Value = $"Generated: {reportData.GeneratedDate:dd/MM/yyyy HH:mm}";
                worksheet.Cells[4, 1].Value = $"Shift Time: {reportData.StartTime:hh\\:mm} to {reportData.EndTime:hh\\:mm}";
                worksheet.Cells[5, 1].Value = $"Total Employees: {reportData.TotalEmployees}";

                // Table headers
                int row = 7;
                string[] headers = { "Employee Code", "Employee Name", "Department", "Shift Start",
                                   "Shift End", "Present Days", "Late Days" };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[row, i + 1].Value = headers[i];
                    worksheet.Cells[row, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[row, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                    worksheet.Cells[row, i + 1].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                }

                // Table data
                row++;
                foreach (var item in reportData.ShiftItems)
                {
                    worksheet.Cells[row, 1].Value = item.EmployeeCode;
                    worksheet.Cells[row, 2].Value = item.EmployeeName;
                    worksheet.Cells[row, 3].Value = item.Department;
                    worksheet.Cells[row, 4].Value = reportData.StartTime.ToString(@"hh\:mm");
                    worksheet.Cells[row, 5].Value = reportData.EndTime.ToString(@"hh\:mm");
                    worksheet.Cells[row, 6].Value = item.TotalPresentDays;
                    worksheet.Cells[row, 7].Value = item.TotalLateDays;
                    row++;
                }

                // Auto-fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                return package.GetAsByteArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting shift report to Excel");
                throw;
            }
        }

        // ================= HELPER METHODS =================
        private double CalculateWorkingHours(List<Attendances> attendances)
        {
            var inTime = attendances.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault();
            var outTime = attendances.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault();

            if (inTime == null || outTime == null)
                return 0;

            return (outTime.PunchTime - inTime.PunchTime).TotalHours;
        }

        private string CalculateLateTime(List<Attendances> attendances)
        {
            var firstIn = attendances.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault();
            if (firstIn == null) return "";

            var standardTime = new DateTime(firstIn.PunchTime.Year, firstIn.PunchTime.Month,
                firstIn.PunchTime.Day, 9, 30, 0);

            if (firstIn.PunchTime > standardTime)
            {
                var lateMinutes = (int)(firstIn.PunchTime - standardTime).TotalMinutes;
                return $"{lateMinutes}m";
            }

            return "";
        }

        private string CalculateEarlyOut(List<Attendances> attendances)
        {
            var lastOut = attendances.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault();
            if (lastOut == null) return "";

            var standardTime = new DateTime(lastOut.PunchTime.Year, lastOut.PunchTime.Month,
                lastOut.PunchTime.Day, 18, 0, 0);

            if (lastOut.PunchTime < standardTime)
            {
                var earlyMinutes = (int)(standardTime - lastOut.PunchTime).TotalMinutes;
                return $"{earlyMinutes}m";
            }

            return "";
        }

        private string CalculateOvertime(List<Attendances> attendances)
        {
            var outTime = attendances.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault();
            if (outTime == null) return "";

            var standardEnd = new DateTime(outTime.PunchTime.Year, outTime.PunchTime.Month,
                outTime.PunchTime.Day, 18, 0, 0);

            if (outTime.PunchTime > standardEnd)
            {
                var overtime = (int)(outTime.PunchTime - standardEnd).TotalMinutes;
                return $"{overtime}m";
            }

            return "";
        }

        private int CalculateLateMinutes(List<Attendances> attendances)
        {
            var firstIn = attendances.Where(x => x.PunchType == "IN").OrderBy(x => x.PunchTime).FirstOrDefault();
            if (firstIn == null) return 0;

            var standardTime = new DateTime(firstIn.PunchTime.Year, firstIn.PunchTime.Month,
                firstIn.PunchTime.Day, 9, 30, 0);

            if (firstIn.PunchTime > standardTime)
                return (int)(firstIn.PunchTime - standardTime).TotalMinutes;

            return 0;
        }

        private int CalculateEarlyMinutes(List<Attendances> attendances)
        {
            var lastOut = attendances.Where(x => x.PunchType == "OUT").OrderByDescending(x => x.PunchTime).FirstOrDefault();
            if (lastOut == null) return 0;

            var standardTime = new DateTime(lastOut.PunchTime.Year, lastOut.PunchTime.Month,
                lastOut.PunchTime.Day, 18, 0, 0);

            if (lastOut.PunchTime < standardTime)
                return (int)(standardTime - lastOut.PunchTime).TotalMinutes;

            return 0;
        }

        private string DetermineAttendanceStatus(List<Attendances> attendances)
        {
            if (!attendances.Any()) return "Absent";

            var hasIn = attendances.Any(x => x.PunchType == "IN");
            var hasOut = attendances.Any(x => x.PunchType == "OUT");

            if (hasIn && hasOut) return "Present";
            if (hasIn && !hasOut) return "Half Day";
            if (!hasIn && hasOut) return "Half Day";

            return "Absent";
        }

        private string GetAttendanceRemarks(List<Attendances> attendances)
        {
            var remarks = attendances
                .Select(a => a.Remarks)
                .Where(r => !string.IsNullOrEmpty(r))
                .Distinct()
                .ToList();

            return string.Join("; ", remarks);
        }

        private string GetDailyRemarks(List<Attendances> attendances)
        {
            if (!attendances.Any()) return "Absent";

            var lateMinutes = CalculateLateMinutes(attendances);
            var earlyMinutes = CalculateEarlyMinutes(attendances);

            var remarks = new List<string>();
            if (lateMinutes > 0) remarks.Add($"Late {lateMinutes}m");
            if (earlyMinutes > 0) remarks.Add($"Early {earlyMinutes}m");

            return string.Join(", ", remarks);
        }

        private AttendanceSummary CalculateAttendanceSummary(List<AttendanceReportItem> items)
        {
            if (items == null || !items.Any())
            {
                return new AttendanceSummary
                {
                    TotalPresent = 0,
                    TotalAbsent = 0,
                    TotalHalfDay = 0,
                    TotalLate = 0,
                    TotalEarly = 0,
                    TotalOvertime = 0,
                    AverageWorkingHours = 0,
                    TotalWorkingHours = 0
                };
            }

            return new AttendanceSummary
            {
                TotalPresent = items.Count(i => i.Status == "Present"),
                TotalAbsent = items.Count(i => i.Status == "Absent"),
                TotalHalfDay = items.Count(i => i.Status == "Half Day"),
                TotalLate = items.Count(i => !string.IsNullOrEmpty(i.LateBy)),
                TotalEarly = items.Count(i => !string.IsNullOrEmpty(i.EarlyBy)),
                TotalOvertime = items.Count(i => !string.IsNullOrEmpty(i.Overtime)),
                AverageWorkingHours = items.Any() ? items.Average(i => i.WorkingHours) : 0,
                TotalWorkingHours = items.Sum(i => i.WorkingHours)
            };
        }

        private EmployeeAttendanceSummary CalculateEmployeeSummary(List<EmployeeAttendanceDay> days)
        {
            return new EmployeeAttendanceSummary
            {
                PresentDays = days.Count(d => d.Status == "Present"),
                AbsentDays = days.Count(d => d.Status == "Absent"),
                HalfDays = days.Count(d => d.Status == "Half Day"),
                LateDays = days.Count(d => d.LateMinutes > 0),
                TotalWorkingHours = days.Sum(d => d.WorkingHours),
                AverageWorkingHours = days.Any() ? days.Average(d => d.WorkingHours) : 0,
                TotalLateMinutes = days.Sum(d => d.LateMinutes),
                TotalEarlyMinutes = days.Sum(d => d.EarlyMinutes)
            };
        }
    }
}