using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.Attendance
{
    public class AttendanceService : IAttendanceService
    {
        private readonly DatabaseConnection _context;
        private readonly ILogger<AttendanceService> _logger;

        public AttendanceService(DatabaseConnection context, ILogger<AttendanceService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Basic CRUD Operations
        public async Task<Attendances> GetAttendanceByIdAsync(int id)
        {
            try
            {
                return await _context.Attendances
                    .Include(a => a.Employee)
                    .Include(a => a.Device)
                    .FirstOrDefaultAsync(a => a.AttendanceId == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting attendance by ID: {id}");
                throw;
            }
        }

        public async Task<List<Attendances>> GetAllAttendanceAsync()
        {
            try
            {
                return await _context.Attendances
                    .Include(a => a.Employee)
                    .Include(a => a.Device)
                    .OrderByDescending(a => a.PunchTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all attendance");
                throw;
            }
        }

        public async Task<List<Attendances>> GetAttendanceByEmployeeAsync(int employeeId)
        {
            try
            {
                return await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId)
                    .Include(a => a.Employee)
                    .Include(a => a.Device)
                    .OrderByDescending(a => a.PunchTime)
                    .Take(100) // Last 100 records
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting attendance for employee: {employeeId}");
                throw;
            }
        }

        public async Task<List<Attendances>> GetAttendanceByDateAsync(DateTime date)
        {
            try
            {
                var startDate = date.Date;
                var endDate = startDate.AddDays(1);

                return await _context.Attendances
                    .Where(a => a.PunchTime >= startDate && a.PunchTime < endDate)
                    .Include(a => a.Employee)
                    .Include(a => a.Device)
                    .OrderBy(a => a.PunchTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting attendance for date: {date}");
                throw;
            }
        }

        public async Task<bool> DeleteAttendanceAsync(int id)
        {
            try
            {
                var attendance = await _context.Attendances.FindAsync(id);
                if (attendance == null)
                {
                    return false;
                }

                _context.Attendances.Remove(attendance);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting attendance ID: {id}");
                throw;
            }
        }

        // Reports
        public async Task<List<AttendanceReport>> GetAttendanceReportAsync(string? employeeCode, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var query = _context.Attendances
                    .Include(a => a.Employee)
                    .AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(employeeCode))
                {
                    query = query.Where(a => a.Employee.EmployeeCode == employeeCode);
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(a => a.PunchTime >= fromDate.Value.Date);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(a => a.PunchTime <= toDate.Value.Date.AddDays(1));
                }

                var attendanceList = await query
                    .OrderByDescending(a => a.PunchTime)
                    .ToListAsync();

                // Group by employee and date for report
                var report = attendanceList
                    .GroupBy(a => new { a.EmployeeId, Date = a.PunchTime.Date })
                    .Select(g => new AttendanceReport
                    {
                        EmployeeCode = g.First().Employee?.EmployeeCode ?? "N/A",
                        EmployeeName = g.First().Employee?.FullName ?? "N/A",
                        Date = g.Key.Date,
                        InTime = g.Where(x => x.PunchType == "IN").Min(x => (DateTime?)x.PunchTime),
                        OutTime = g.Where(x => x.PunchType == "OUT").Max(x => (DateTime?)x.PunchTime),
                        WorkingMinutes = CalculateWorkingMinutes(g.ToList()),
                        Status = GetAttendanceStatus(g.ToList()),
                        LateBy = CalculateLateBy(g.ToList()),
                        EarlyBy = CalculateEarlyBy(g.ToList()),
                        Remarks = string.Join("; ", g.Select(x => x.Remarks).Where(r => !string.IsNullOrEmpty(r)).Distinct())
                    })
                    .OrderByDescending(r => r.Date)
                    .ThenBy(r => r.EmployeeCode)
                    .ToList();

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating attendance report");
                throw;
            }
        }


        private int CalculateWorkingMinutes(List<Attendances> dailyAttendances)
        {
            var inTime = dailyAttendances.Where(x => x.PunchType == "IN").MinBy(x => x.PunchTime);
            var outTime = dailyAttendances.Where(x => x.PunchType == "OUT").MaxBy(x => x.PunchTime);

            if (inTime == null || outTime == null)
                return 0;

            return (int)(outTime.PunchTime - inTime.PunchTime).TotalMinutes;
        }

        private string GetAttendanceStatus(List<Attendances> dailyAttendances)
        {
            var hasIn = dailyAttendances.Any(x => x.PunchType == "IN");
            var hasOut = dailyAttendances.Any(x => x.PunchType == "OUT");

            if (!hasIn && !hasOut)
                return "Absent";
            else if (hasIn && !hasOut)
                return "Half Day";
            else
                return "Present";
        }

        private string CalculateLateBy(List<Attendances> dailyAttendances)
        {
            var firstIn = dailyAttendances.Where(x => x.PunchType == "IN").MinBy(x => x.PunchTime);
            if (firstIn == null) return null;

            var standardTime = new DateTime(firstIn.PunchTime.Year, firstIn.PunchTime.Month, firstIn.PunchTime.Day, 9, 30, 0);
            if (firstIn.PunchTime > standardTime)
            {
                var lateMinutes = (int)(firstIn.PunchTime - standardTime).TotalMinutes;
                return $"{lateMinutes} minutes";
            }
            return null;
        }

        private string CalculateEarlyBy(List<Attendances> dailyAttendances)
        {
            var lastOut = dailyAttendances.Where(x => x.PunchType == "OUT").MaxBy(x => x.PunchTime);
            if (lastOut == null) return null;

            var standardTime = new DateTime(lastOut.PunchTime.Year, lastOut.PunchTime.Month, lastOut.PunchTime.Day, 18, 0, 0);
            if (lastOut.PunchTime < standardTime)
            {
                var earlyMinutes = (int)(standardTime - lastOut.PunchTime).TotalMinutes;
                return $"{earlyMinutes} minutes";
            }
            return null;
        }

        public async Task<TodaySummary> GetTodaySummaryAsync()
        {
            try
            {
                var today = DateTime.Today;
                var employees = await _context.Employees.CountAsync();
                var todayAttendances = await GetAttendanceByDateAsync(today);

                var presentCount = todayAttendances
                    .GroupBy(a => a.EmployeeId)
                    .Count(g => g.Any(x => x.PunchType == "IN") || g.Any(x => x.PunchType == "OUT"));

                var lateCount = todayAttendances
                    .Where(a => a.PunchType == "IN" && a.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0))
                    .Select(a => a.EmployeeId)
                    .Distinct()
                    .Count();

                return new TodaySummary
                {
                    TotalEmployees = employees,
                    PresentToday = presentCount,
                    AbsentToday = employees - presentCount,
                    LateToday = lateCount,
                    OnLeave = 0,
                    PendingRegularization = 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting today summary");
                return new TodaySummary();
            }
        }

        public async Task<AttendanceSummary> GetEmployeeSummaryAsync(int employeeId, int month, int year)
        {
            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1);

                var attendances = await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId && a.PunchTime >= startDate && a.PunchTime < endDate)
                    .ToListAsync();

                var employee = await _context.Employees.FindAsync(employeeId);

                var summary = new AttendanceSummary
                {
                    EmployeeId = employeeId,
                    EmployeeName = employee?.FullName ?? "Unknown",
                    PresentDays = attendances
                        .GroupBy(a => a.PunchTime.Date)
                        .Count(g => g.Any(x => x.PunchType == "IN") && g.Any(x => x.PunchType == "OUT")),
                    LateDays = attendances
                        .Where(a => a.PunchType == "IN" && a.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0))
                        .Select(a => a.PunchTime.Date)
                        .Distinct()
                        .Count(),
                    WorkingHours = attendances
                        .GroupBy(a => a.PunchTime.Date)
                        .Sum(g => CalculateWorkingMinutes(g.ToList())) / 60
                };

                summary.AbsentDays = DateTime.DaysInMonth(year, month) - summary.PresentDays - summary.LateDays;

                return summary;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting employee summary for {employeeId}");
                throw;
            }
        }

        // ZKTeco Device Integration
        public async Task<SyncResult> SyncFromDeviceAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                // TODO: Implement actual ZKTeco device connection
                // For now, return mock data
                _logger.LogInformation($"Simulating sync from device from {fromDate} to {toDate}");

                // Simulate delay for device communication
                await Task.Delay(2000);

                return new SyncResult
                {
                    Success = true,
                    Message = "Sync completed successfully",
                    SyncedCount = 50,
                    SyncTime = DateTime.Now
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing from device");
                return new SyncResult
                {
                    Success = false,
                    Message = $"Error: {ex.Message}",
                    SyncedCount = 0,
                    SyncTime = DateTime.Now
                };
            }
        }

        public async Task<bool> TestDeviceConnectionAsync(string ipAddress, int port)
        {
            try
            {
                // TODO: Implement actual device connection test
                _logger.LogInformation($"Testing device connection to {ipAddress}:{port}");

                await Task.Delay(1000); // Simulate network delay

                // Simulate connection test
                var random = new Random();
                return random.Next(0, 10) > 2; // 80% success rate for demo
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error testing device connection");
                return false;
            }
        }

        // Manual Operations
        public async Task<OperationResult> CreateManualAttendanceAsync(
            string employeeCode, DateTime punchTime, string punchType, string? remarks)
        {
            try
            {
                var employee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.EmployeeCode == employeeCode);

                if (employee == null)
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "Employee not found"
                    };
                }

                if (punchType != "IN" && punchType != "OUT")
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "Punch type must be 'IN' or 'OUT'"
                    };
                }

                var attendance = new Models.Attendances
                {
                    EmployeeId = employee.EmployeeId,
                    EmployeeCode = employeeCode,
                    PunchTime = punchTime,
                    PunchType = punchType,
                    Remarks = remarks,
                    CreatedDate = DateTime.Now
                };

                _context.Attendances.Add(attendance);
                await _context.SaveChangesAsync();

                return new OperationResult
                {
                    Success = true,
                    Message = "Attendance record created successfully",
                    RecordId = attendance.AttendanceId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating manual attendance for {employeeCode}");
                return new OperationResult
                {
                    Success = false,
                    Message = $"Error: {ex.Message}"
                };
            }
        }

        public async Task<OperationResult> UpdateAttendanceAsync(
            int attendanceId, DateTime punchTime, string punchType, string? remarks)
        {
            try
            {
                var attendance = await _context.Attendances.FindAsync(attendanceId);
                if (attendance == null)
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "Attendance record not found"
                    };
                }

                attendance.PunchTime = punchTime;
                attendance.PunchType = punchType;
                attendance.Remarks = remarks;

                _context.Attendances.Update(attendance);
                await _context.SaveChangesAsync();

                return new OperationResult
                {
                    Success = true,
                    Message = "Attendance record updated successfully",
                    RecordId = attendance.AttendanceId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating attendance {attendanceId}");
                return new OperationResult
                {
                    Success = false,
                    Message = $"Error: {ex.Message}"
                };
            }
        }

        // Utility Methods
        public async Task<Attendances?> GetLastPunchAsync(int employeeId)
        {
            try
            {
                return await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId)
                    .OrderByDescending(a => a.PunchTime)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting last punch for employee {employeeId}");
                return null;
            }
        }

        public async Task<int> CalculateWorkingHoursAsync(int employeeId, DateTime date)
        {
            try
            {
                var attendances = await GetAttendanceByDateAsync(date);
                var employeeAttendances = attendances
                    .Where(a => a.EmployeeId == employeeId)
                    .ToList();

                return CalculateWorkingMinutes(employeeAttendances) / 60;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calculating working hours for employee {employeeId}");
                return 0;
            }
        }

        public async Task<List<Attendances>> GetLateEmployeesAsync(DateTime date)
        {
            try
            {
                var attendances = await GetAttendanceByDateAsync(date);

                return attendances
                    .Where(a => a.PunchType == "IN" && a.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0))
                    .GroupBy(a => a.EmployeeId)
                    .Select(g => g.OrderBy(x => x.PunchTime).First())
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting late employees for date {date}");
                return new List<Attendances>();
            }
        }

        public async Task<List<Attendances>> GetAbsentEmployeesAsync(DateTime date)
        {
            try
            {
                var allEmployees = await _context.Employees.ToListAsync();
                var presentEmployees = (await GetAttendanceByDateAsync(date))
                    .Select(a => a.EmployeeId)
                    .Distinct()
                    .ToList();

                var absentEmployeeIds = allEmployees
                    .Where(e => !presentEmployees.Contains(e.EmployeeId))
                    .Select(e => e.EmployeeId)
                    .ToList();

                // Create dummy attendance records for absentees
                return absentEmployeeIds.Select(id => new Attendances
                {
                    EmployeeId = id,
                    EmployeeCode = allEmployees.First(e => e.EmployeeId == id).EmployeeCode,
                    PunchTime = date,
                    PunchType = "ABSENT",
                    Remarks = "Absent",
                    CreatedDate = DateTime.Now
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting absent employees for date {date}");
                return new List<Attendances>();
            }
        }

        // Batch Operations
        public async Task<int> BulkInsertAsync(List<Attendances> attendanceList)
        {
            try
            {
                _context.Attendances.AddRange(attendanceList);
                return await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk insert attendance");
                throw;
            }
        }

        public async Task<OperationResult> RegularizeAttendanceAsync(
            int employeeId, DateTime date, DateTime inTime, DateTime outTime, string reason)
        {
            try
            {
                // Remove existing attendance for that date
                var existing = await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId &&
                               a.PunchTime.Date == date.Date)
                    .ToListAsync();

                if (existing.Any())
                {
                    _context.Attendances.RemoveRange(existing);
                }

                // Create new regularized records
                var newAttendances = new List<Attendances>
                {
                    new Attendances
                    {
                        EmployeeId = employeeId,
                        EmployeeCode = (await _context.Employees.FindAsync(employeeId))?.EmployeeCode ?? "",
                        PunchTime = inTime,
                        PunchType = "IN",
                        Remarks = $"Regularized: {reason}",
                        CreatedDate = DateTime.Now
                    },
                    new Attendances
                    {
                        EmployeeId = employeeId,
                        EmployeeCode = (await _context.Employees.FindAsync(employeeId))?.EmployeeCode ?? "",
                        PunchTime = outTime,
                        PunchType = "OUT",
                        Remarks = $"Regularized: {reason}",
                        CreatedDate = DateTime.Now
                    }
                };

                _context.Attendances.AddRange(newAttendances);
                await _context.SaveChangesAsync();

                return new OperationResult
                {
                    Success = true,
                    Message = "Attendance regularized successfully",
                    RecordId = employeeId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error regularizing attendance for employee {employeeId}");
                return new OperationResult
                {
                    Success = false,
                    Message = $"Error: {ex.Message}"
                };
            }
        }

        // AttendanceService.cs এ
        public async Task<AttendanceSummary> GetEmployeeMonthlySummaryAsync(int employeeId, int month, int year)
        {
            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1);

                var attendances = await _context.Attendances
                    .Where(a => a.EmployeeId == employeeId &&
                               a.PunchTime >= startDate && a.PunchTime < endDate)
                    .ToListAsync();

                // Calculate summary
                var days = Enumerable.Range(1, DateTime.DaysInMonth(year, month))
                    .Select(day => new DateTime(year, month, day))
                    .Where(d => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                    .ToList();

                var presentDays = days.Count(day =>
                    attendances.Any(a => a.PunchTime.Date == day &&
                                       (a.PunchType == "IN" || a.PunchType == "OUT")));

                var lateDays = days.Count(day =>
                    attendances.Any(a => a.PunchTime.Date == day &&
                                       a.PunchType == "IN" &&
                                       a.PunchTime.TimeOfDay > new TimeSpan(9, 30, 0)));

                return new AttendanceSummary
                {
                    EmployeeId = employeeId,
                    EmployeeName = (await _context.Employees.FindAsync(employeeId))?.FullName ?? "",
                    PresentDays = presentDays,
                    LateDays = lateDays,
                    AbsentDays = days.Count - presentDays,
                    WorkingHours = presentDays * 8 // Default 8 hours per day
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting monthly summary for employee {employeeId}");
                return new AttendanceSummary();
            }
        }

        public async Task<string> GetAutoPunchTypeAndRowAsync(int employeeId, DateTime punchTime)
        {
            var today = punchTime.Date;

            // আজকের সব attendance
            var todayRecords = await _context.Attendances
                .Where(a => a.EmployeeId == employeeId && a.PunchTime.Date == today)
                .OrderByDescending(a => a.PunchTime)
                .ToListAsync();

            if (!todayRecords.Any())
                return "IN"; // first punch today

            var lastPunch = todayRecords.First();

            // 10-minute rule
            if ((punchTime - lastPunch.PunchTime).TotalMinutes < 10)
                return null;

            // OUT punch এর duplicate হলে update করতে হবে
            if (lastPunch.PunchType == "OUT")
                return "UPDATE_OUT";

            // Toggle IN/OUT
            return lastPunch.PunchType == "IN" ? "OUT" : "IN";
        }


        public async Task UpdateDailyAttendanceAsync(
          int employeeId,
          string employeeCode,
          DateTime punchTime,
          string punchType)
        {
            var date = punchTime.Date;

            var daily = await _context.DailyAttendance.FirstOrDefaultAsync(d =>d.EmployeeId == employeeId && d.AttendanceDate == date);
            if (daily == null)
            {
                if (punchType != "IN")
                    return;

                daily = new DailyAttendance
                {
                    EmployeeId = employeeId,
                    EmployeeCode = employeeCode,
                    AttendanceDate = date,
                    InTime = punchTime,
                    OutTime = punchTime,
                    WorkingHours = 0,
                    LateMinutes = 0,
                    EarlyMinutes = 0,
                    OvertimeMinutes = 0,
                    Status = "Present",
                    Remarks = "Auto generated (first IN)",
                    IsHoliday = false,
                    IsWeeklyOff = false,
                    CreatedDate = DateTime.Now
                };

                _context.DailyAttendance.Add(daily);
                await _context.SaveChangesAsync();
                return;
            }

            // 🔹 OUT → update
            if (punchType == "OUT")
            {
                daily.OutTime = punchTime;

                if (daily.InTime.HasValue)
                {
                    var hours =
                        (punchTime - daily.InTime.Value).TotalHours;

                    daily.WorkingHours =
                        Math.Round((decimal)hours, 2);
                }

                daily.UpdatedDate = DateTime.Now;
                daily.Remarks = "Auto updated (OUT punch)";

                _context.DailyAttendance.Update(daily);
                await _context.SaveChangesAsync();
            }
        }

    }
}