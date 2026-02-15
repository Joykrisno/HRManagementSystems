using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using HRManagementSystems.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.Shift
{
    public class ShiftService : IShiftService
    {
        private readonly DatabaseConnection _context;
        private readonly ILogger<ShiftService> _logger;

        public ShiftService(DatabaseConnection context, ILogger<ShiftService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ================= SHIFT CRUD =================

        public async Task<List<Models.Shift>> GetAllShiftsAsync()
        {
            return await _context.shifts
                .Include(s => s.EmployeeShifts)
                .ThenInclude(es => es.Employee)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<Models.Shift?> GetShiftByIdAsync(int shiftId)
        {
            return await _context.shifts
                .Include(s => s.EmployeeShifts)
                .ThenInclude(es => es.Employee)
                .FirstOrDefaultAsync(x => x.ShiftId == shiftId);
        }

        public async Task<bool> CreateShiftAsync(Models.Shift shift)
        {
            try
            {
                shift.CreatedDate = DateTime.Now;
                _context.shifts.Add(shift);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating shift");
                return false;
            }
        }

        public async Task<bool> UpdateShiftAsync(Models.Shift shift)
        {
            try
            {
                _context.shifts.Update(shift);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating shift: {shift.ShiftId}");
                return false;
            }
        }

        public async Task<bool> DeleteShiftAsync(int shiftId)
        {
            try
            {
                var shift = await GetShiftByIdAsync(shiftId);
                if (shift == null) return false;

                // Soft delete - mark as inactive
                shift.IsActive = false;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting shift: {shiftId}");
                return false;
            }
        }

        public async Task<bool> ToggleShiftStatusAsync(int shiftId)
        {
            try
            {
                var shift = await GetShiftByIdAsync(shiftId);
                if (shift == null) return false;

                shift.IsActive = !shift.IsActive;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling shift status: {shiftId}");
                return false;
            }
        }

        // ================= EMPLOYEE SHIFT =================

        public async Task<List<EmployeeShift>> GetEmployeeShiftsAsync(int employeeId)
        {
            return await _context.EmployeeShifts
                .Include(x => x.Shift)
                .Include(x => x.Employee)
                .Where(x => x.EmployeeId == employeeId)
                .OrderByDescending(x => x.EffectiveFrom)
                .ToListAsync();
        }

        public async Task<EmployeeShift?> GetCurrentEmployeeShiftAsync(int employeeId)
        {
            return await _context.EmployeeShifts
                .Include(x => x.Shift)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.IsCurrent &&
                    x.EffectiveFrom <= DateTime.Today &&
                    (x.EffectiveTo == null || x.EffectiveTo >= DateTime.Today));
        }

        public async Task<bool> AssignShiftToEmployeeAsync(EmployeeShift employeeShift)
        {
            try
            {
                // End previous active shift assignment for this employee
                var previousShifts = await _context.EmployeeShifts
                    .Where(es => es.EmployeeId == employeeShift.EmployeeId && es.IsCurrent)
                    .ToListAsync();

                foreach (var prevShift in previousShifts)
                {
                    prevShift.IsCurrent = false;
                    prevShift.EffectiveTo = employeeShift.EffectiveFrom;
                }

                // Add new assignment
                employeeShift.IsCurrent = true;
                employeeShift.CreatedDate = DateTime.Now;

                _context.EmployeeShifts.Add(employeeShift);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning shift to employee: {employeeShift.EmployeeId}");
                return false;
            }
        }

        public async Task<bool> UpdateEmployeeShiftAsync(EmployeeShift employeeShift)
        {
            try
            {
                _context.EmployeeShifts.Update(employeeShift);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating employee shift: {employeeShift.EmployeeShiftId}");
                return false;
            }
        }

        public async Task<bool> RemoveEmployeeShiftAsync(int employeeShiftId)
        {
            try
            {
                var data = await _context.EmployeeShifts.FindAsync(employeeShiftId);
                if (data == null) return false;

                _context.EmployeeShifts.Remove(data);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing employee shift: {employeeShiftId}");
                return false;
            }
        }

        public async Task<bool> ChangeEmployeeShiftAsync(int employeeId, int newShiftId, DateTime effectiveFrom)
        {
            try
            {
                return await AssignShiftToEmployeeAsync(new EmployeeShift
                {
                    EmployeeId = employeeId,
                    ShiftId = newShiftId,
                    EffectiveFrom = effectiveFrom,
                    IsCurrent = true,
                    CreatedDate = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error changing employee shift: Employee {employeeId} to Shift {newShiftId}");
                return false;
            }
        }

        // ================= CALCULATIONS =================

        public async Task<Models.Shift?> GetCurrentShiftAsync(int employeeId)
        {
            return (await GetCurrentEmployeeShiftAsync(employeeId))?.Shift;
        }

        public async Task<bool> IsEmployeeLateAsync(int employeeId, DateTime punchTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return false;

            var start = punchTime.Date.Add(shift.StartTime).AddMinutes(shift.GraceIn);
            return punchTime > start;
        }

        public async Task<bool> IsEmployeeEarlyOutAsync(int employeeId, DateTime punchTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return false;

            var end = punchTime.Date.Add(shift.EndTime).AddMinutes(-shift.GraceOut);
            return punchTime < end;
        }

        public Task<TimeSpan> CalculateWorkingHoursAsync(DateTime inTime, DateTime outTime)
        {
            return Task.FromResult(outTime > inTime ? outTime - inTime : TimeSpan.Zero);
        }

        public async Task<TimeSpan> CalculateOvertimeAsync(int employeeId, DateTime inTime, DateTime outTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return TimeSpan.Zero;

            var shiftEnd = outTime.Date.Add(shift.EndTime);
            return outTime > shiftEnd ? outTime - shiftEnd : TimeSpan.Zero;
        }

        public async Task<TimeSpan> CalculateLateTimeAsync(int employeeId, DateTime punchTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return TimeSpan.Zero;

            var shiftStart = punchTime.Date.Add(shift.StartTime);
            var graceTime = shiftStart.AddMinutes(shift.GraceIn);

            return punchTime > graceTime ? punchTime - graceTime : TimeSpan.Zero;
        }

        public async Task<TimeSpan> CalculateEarlyOutTimeAsync(int employeeId, DateTime punchTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return TimeSpan.Zero;

            var shiftEnd = punchTime.Date.Add(shift.EndTime);
            var earlyOutTime = shiftEnd.AddMinutes(-shift.GraceOut);

            return punchTime < earlyOutTime ? earlyOutTime - punchTime : TimeSpan.Zero;
        }

        // ================= REPORTS =================

        public async Task<List<EmployeeShift>> GetEmployeesByShiftAsync(int shiftId)
        {
            return await _context.EmployeeShifts
                .Include(x => x.Employee)
                .Include(x => x.Shift)
                .Where(x => x.ShiftId == shiftId && x.IsCurrent)
                .ToListAsync();
        }

        public async Task<int> GetShiftEmployeeCountAsync(int shiftId)
        {
            return await _context.EmployeeShifts
                .CountAsync(x => x.ShiftId == shiftId && x.IsCurrent);
        }

        public async Task<List<Models.ShiftSummary>> GetShiftSummaryReportAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var shifts = await GetAllShiftsAsync();
                var summaries = new List<Models.ShiftSummary>();

                foreach (var shift in shifts)
                {
                    var employeeCount = await _context.EmployeeShifts
                        .CountAsync(es => es.ShiftId == shift.ShiftId &&
                                        es.IsCurrent &&
                                        es.EffectiveFrom.Date >= fromDate.Date &&
                                        (es.EffectiveTo == null || es.EffectiveTo.Value.Date <= toDate.Date));

                    summaries.Add(new Models.ShiftSummary
                    {
                        ShiftId = shift.ShiftId,
                        ShiftName = shift.ShiftName,
                        ShiftCode = shift.ShiftCode,
                        EmployeeCount = employeeCount,
                        TimeRange = $"{shift.StartTime:hh\\:mm} - {shift.EndTime:hh\\:mm}",
                        IsActive = shift.IsActive,
                        TotalEmployees = employeeCount
                    });
                }

                return summaries;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shift summary report");
                return new List<Models.ShiftSummary>();
            }
        }

        public async Task<List<ShiftReportViewModel>> GetShiftReportAsync(string? shiftCode, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var query = _context.shifts
                    .Include(s => s.EmployeeShifts)
                    .AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(shiftCode))
                {
                    query = query.Where(s => s.ShiftCode.Contains(shiftCode) || s.ShiftName.Contains(shiftCode));
                }

                var shifts = await query.ToListAsync();

                var report = shifts.Select(s => new ShiftReportViewModel
                {
                    ShiftId = s.ShiftId,
                    ShiftCode = s.ShiftCode,
                    ShiftName = s.ShiftName,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    GraceIn = s.GraceIn,
                    GraceOut = s.GraceOut,
                    IsActive = s.IsActive,
                    TotalEmployees = s.EmployeeShifts?.Count(es => es.IsCurrent) ?? 0,  // Using TotalEmployees
                    FromDate = fromDate ?? DateTime.MinValue,
                    ToDate = toDate ?? DateTime.MaxValue,
                    GeneratedDate = DateTime.Now
                }).ToList();

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shift report");
                return new List<ShiftReportViewModel>();
            }
        }


        public async Task<ShiftHistoryReportViewModel> GetShiftHistoryReportAsync(string? employeeCode, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var query = _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Include(es => es.Shift)
                    .Include(es => es.ReturnToShift)
                    .AsQueryable();

                // Apply date filters
                if (fromDate.HasValue)
                {
                    query = query.Where(es => es.EffectiveFrom >= fromDate.Value ||
                                              (es.EffectiveTo.HasValue && es.EffectiveTo.Value >= fromDate.Value));
                }
                if (toDate.HasValue)
                {
                    query = query.Where(es => es.EffectiveFrom <= toDate.Value);
                }

                var employeeShifts = await query
                    .OrderBy(es => es.Employee.FullName)
                    .ThenBy(es => es.EffectiveFrom)
                    .ToListAsync();

                // Group by employee
                var employeeGroups = employeeShifts
                    .GroupBy(es => es.EmployeeId)
                    .Select(g => new EmployeeShiftHistory
                    {
                        EmployeeId = g.Key,
                        EmployeeCode = g.First().Employee.EmployeeCode,
                        EmployeeName = g.First().Employee.FullName,
                        Department = g.First().Employee.Department ?? "N/A",
                        Designation = g.First().Employee.Designation ?? "N/A",
                        CurrentShift = g.Where(es => es.IsCurrent)
                            .Select(es => new ShiftInfo
                            {
                                ShiftId = es.ShiftId,
                                ShiftCode = es.Shift.ShiftCode,
                                ShiftName = es.Shift.ShiftName,
                                StartTime = es.Shift.StartTime,
                                EndTime = es.Shift.EndTime,
                                EffectiveFrom = es.EffectiveFrom,
                                EffectiveTo = es.EffectiveTo
                            }).FirstOrDefault(),
                        ShiftHistory = g.Select(es => new ShiftHistoryItem
                        {
                            ShiftId = es.ShiftId,
                            ShiftCode = es.Shift.ShiftCode,
                            ShiftName = es.Shift.ShiftName,
                            StartTime = es.Shift.StartTime,
                            EndTime = es.Shift.EndTime,
                            EffectiveFrom = es.EffectiveFrom,
                            EffectiveTo = es.EffectiveTo,
                            IsCurrent = es.IsCurrent,
                            IsTemporary = es.IsTemporary,
                            ReturnToShiftId = es.ReturnToShiftId,
                            ReturnToShiftName = es.ReturnToShift?.ShiftName,
                            ReturnDate = es.ReturnDate
                        }).ToList(),
                        NextShift = g.Where(es => es.EffectiveFrom > DateTime.Today && !es.IsCurrent)
                            .OrderBy(es => es.EffectiveFrom)
                            .Select(es => new ShiftInfo
                            {
                                ShiftId = es.ShiftId,
                                ShiftCode = es.Shift.ShiftCode,
                                ShiftName = es.Shift.ShiftName,
                                StartTime = es.Shift.StartTime,
                                EndTime = es.Shift.EndTime,
                                EffectiveFrom = es.EffectiveFrom,
                                EffectiveTo = es.EffectiveTo
                            }).FirstOrDefault(),
                        NextShiftDate = g.Where(es => es.EffectiveFrom > DateTime.Today && !es.IsCurrent)
                            .OrderBy(es => es.EffectiveFrom)
                            .Select(es => (DateTime?)es.EffectiveFrom)
                            .FirstOrDefault()
                    })
                    .ToList();

                // Apply employee filter
                if (!string.IsNullOrEmpty(employeeCode))
                {
                    employeeGroups = employeeGroups
                        .Where(e => e.EmployeeCode.Contains(employeeCode) ||
                                   e.EmployeeName.Contains(employeeCode))
                        .ToList();
                }

                return new ShiftHistoryReportViewModel
                {
                    FromDate = fromDate ?? DateTime.MinValue,
                    ToDate = toDate ?? DateTime.MaxValue,
                    GeneratedDate = DateTime.Now,
                    EmployeeCode = employeeCode,
                    TotalEmployees = employeeGroups.Count,
                    TotalShiftChanges = employeeGroups.Sum(e => e.ShiftHistory.Count),
                    EmployeeHistories = employeeGroups
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shift history report");
                return new ShiftHistoryReportViewModel();
            }
        }

        // ================= DASHBOARD & ASSIGNMENT =================

        public async Task<ShiftDashboardViewModel> GetShiftDashboardDataAsync()
        {
            try
            {
                var shifts = await GetAllShiftsAsync();
                var totalEmployees = await _context.Employees.CountAsync();

                var shiftEmployeeCounts = await GetShiftWiseEmployeeCountAsync();
                var shiftSummaries = await GetShiftSummaryReportAsync(
                    DateTime.Today.AddMonths(-1),
                    DateTime.Today
                );

                var dashboard = new ShiftDashboardViewModel
                {
                    Shifts = shifts,
                    ShiftEmployeeCounts = shiftEmployeeCounts,
                    TotalShifts = shifts.Count,
                    TotalEmployees = totalEmployees,
                    ActiveShifts = shifts.Count(s => s.IsActive),
                    InactiveShifts = shifts.Count(s => !s.IsActive),
                    ShiftSummaries = shiftSummaries
                };

                return dashboard;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shift dashboard data");
                return new ShiftDashboardViewModel();
            }
        }

        public async Task<List<Employee>> GetEmployeesWithoutShiftAsync()
        {
            try
            {
                return await _context.Employees
     .Where(e => e.ShiftId == null || e.ShiftId == 0)
     .OrderBy(e => e.FullName)
     .ToListAsync();

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting employees without shift");
                return new List<Employee>();
            }
        }


        public async Task<List<Employee>> GetEmployeesByShiftIdAsync(int shiftId)
        {
            var employees = await _context.EmployeeShifts
                                 .Where(es => es.ShiftId == shiftId && es.IsCurrent)
                                 .Select(es => es.Employee)
                                 .ToListAsync();

            _logger.LogInformation("ShiftId {ShiftId} has {Count} employees", shiftId, employees.Count);

            return employees;
        }


        public async Task<int> GetEmployeeCountByShiftAsync(int shiftId)
        {
            try
            {
                return await _context.EmployeeShifts
                    .CountAsync(es => es.ShiftId == shiftId && es.IsCurrent);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting employee count by shift: {shiftId}");
                return 0;
            }
        }

        public async Task<bool> AssignEmployeeToShiftAsync(int employeeId, int shiftId)
        {
            try
            {
                // Update employee table
                var employee = await _context.Employees.FindAsync(employeeId);
                if (employee != null) employee.ShiftId = shiftId;

                // Create EmployeeShift entry
                var employeeShift = new EmployeeShift
                {
                    EmployeeId = employeeId,
                    ShiftId = shiftId,
                    EffectiveFrom = DateTime.Today,
                    IsCurrent = true,
                    CreatedDate = DateTime.Now
                };

                // End current assignments
                var currentAssignments = await _context.EmployeeShifts
                    .Where(es => es.EmployeeId == employeeId && es.IsCurrent)
                    .ToListAsync();

                foreach (var assignment in currentAssignments)
                {
                    assignment.IsCurrent = false;
                    assignment.EffectiveTo = DateTime.Today;
                }

                _context.EmployeeShifts.Add(employeeShift);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning employee {employeeId} to shift {shiftId}");
                return false;
            }
        }


        public async Task<bool> RemoveEmployeeFromShiftAsync(int employeeShiftId)
        {
            try
            {
                var employeeShift = await _context.EmployeeShifts.FindAsync(employeeShiftId);
                if (employeeShift == null) return false;

                employeeShift.IsCurrent = false;
                employeeShift.EffectiveTo = DateTime.Today;
                employeeShift.Employee.ShiftId = 0; 

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing employee from shift: {employeeShiftId}");
                return false;
            }
        }


        public async Task<Dictionary<string, int>> GetShiftWiseEmployeeCountAsync()
        {
            try
            {
                var result = new Dictionary<string, int>();

                var shifts = await _context.shifts.ToListAsync();

                foreach (var shift in shifts)
                {
                    var count = await _context.EmployeeShifts
                        .CountAsync(es => es.ShiftId == shift.ShiftId && es.IsCurrent);

                    result[shift.ShiftName] = count;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shift-wise employee count");
                return new Dictionary<string, int>();
            }
        }


        // ================= TEMPORARY SHIFT METHODS =================

        public async Task<bool> AssignTemporaryShiftAsync(int employeeId, int shiftId,DateTime startDate, DateTime endDate, int? returnToShiftId)
        {
            try
            {
                // 1. Store the current shift as previous (so we can return later)
                var currentShift = await GetCurrentEmployeeShiftAsync(employeeId);
                if (currentShift != null)
                {
                    currentShift.IsCurrent = false;
                    currentShift.EffectiveTo = startDate.AddDays(-1);
                }

                // 2. Create temporary shift assignment
                var tempShift = new EmployeeShift
                {
                    EmployeeId = employeeId,
                    ShiftId = shiftId,
                    EffectiveFrom = startDate,
                    EffectiveTo = endDate,
                    IsCurrent = true,
                    CreatedDate = DateTime.Now,
                    IsTemporary = true,
                    ReturnToShiftId = returnToShiftId,
                    ReturnDate = endDate.AddDays(1)
                };

                _context.EmployeeShifts.Add(tempShift);

                // 3. Update employee's current shift in Employees table
                var employee = await _context.Employees.FindAsync(employeeId);
                if (employee != null)
                {
                    employee.ShiftId = shiftId;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning temporary shift to employee {employeeId}");
                return false;
            }
        }

        public async Task<bool> EndTemporaryShiftAsync(int employeeId, DateTime endDate)
        {
            try
            {
                // Find the temporary shift
                var tempShift = await _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Where(es => es.EmployeeId == employeeId &&
                                es.IsCurrent &&
                                es.IsTemporary &&
                                es.EffectiveTo.HasValue &&
                                es.EffectiveTo.Value.Date == endDate.Date)
                    .FirstOrDefaultAsync();

                if (tempShift == null)
                    return false;

                // End the temporary shift
                tempShift.IsCurrent = false;

                // Return to original shift if specified
                if (tempShift.ReturnToShiftId.HasValue)
                {
                    var returnShift = new EmployeeShift
                    {
                        EmployeeId = employeeId,
                        ShiftId = tempShift.ReturnToShiftId.Value,
                        EffectiveFrom = endDate.AddDays(1),
                        IsCurrent = true,
                        CreatedDate = DateTime.Now
                    };

                    _context.EmployeeShifts.Add(returnShift);

                    // Update employee's shift
                    tempShift.Employee.ShiftId = tempShift.ReturnToShiftId.Value;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error ending temporary shift for employee {employeeId}");
                return false;
            }
        }

        public async Task<bool> CheckAndProcessExpiredTemporaryShiftsAsync()
        {
            try
            {
                var today = DateTime.Today;
                var expiredShifts = await _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Where(es => es.IsCurrent &&
                                es.IsTemporary &&
                                es.EffectiveTo.HasValue &&
                                es.EffectiveTo.Value.Date < today)
                    .ToListAsync();

                foreach (var shift in expiredShifts)
                {
                    await EndTemporaryShiftAsync(shift.EmployeeId, shift.EffectiveTo.Value);
                }

                return expiredShifts.Any();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing expired temporary shifts");
                return false;
            }
        }


        public async Task<EmployeeShift?> GetCurrentTemporaryShiftAsync(int employeeId)
        {
            return await _context.EmployeeShifts
                .Include(x => x.Shift)
                .Include(x => x.ReturnToShift)
                .Include(x => x.Employee)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.IsTemporary &&
                    x.IsCurrent);
        }



 

        // ================= TEMPORARY SHIFT AUTO RETURN =================
        public async Task<int> ProcessDueTemporaryShiftsAsync()
        {
            try
            {
                var today = DateTime.Today;

                var dueReturns = await _context.EmployeeShifts
                    .Include(es => es.Employee)
                    .Where(x => x.IsTemporary
                                && x.IsCurrent
                                && x.ReturnDate != null
                                && x.ReturnDate.Value.Date <= today)
                    .ToListAsync();

                foreach (var temp in dueReturns)
                {
                    // End temporary shift
                    temp.IsCurrent = false;

                    // Return to original shift if specified
                    if (temp.ReturnToShiftId.HasValue)
                    {
                        var returnShift = new EmployeeShift
                        {
                            EmployeeId = temp.EmployeeId,
                            ShiftId = temp.ReturnToShiftId.Value,
                            EffectiveFrom = temp.ReturnDate.Value,
                            IsCurrent = true,
                            IsTemporary = false,
                            CreatedDate = DateTime.Now
                        };

                        _context.EmployeeShifts.Add(returnShift);

                        // Update employee's current shift in Employees table
                        temp.Employee.ShiftId = temp.ReturnToShiftId.Value;
                    }
                }

                await _context.SaveChangesAsync();

                return dueReturns.Count; // কতগুলো shift process হলো
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing due temporary shifts");
                return 0;
            }
        }


    }
}