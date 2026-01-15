using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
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
                .Where(x => x.IsActive)
                .OrderBy(x => x.StartTime)
                .ToListAsync();
        }

        public async Task<Models.Shift?> GetShiftByIdAsync(int shiftId)
        {
            return await _context.shifts.FirstOrDefaultAsync(x => x.ShiftId == shiftId);
        }

        public async Task<bool> CreateShiftAsync(Models.Shift shift)
        {
            shift.CreatedDate = DateTime.Now;
            _context.shifts.Add(shift);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateShiftAsync(Models.Shift shift)
        {
            _context.shifts.Update(shift);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteShiftAsync(int shiftId)
        {
            var shift = await GetShiftByIdAsync(shiftId);
            if (shift == null) return false;

            shift.IsActive = false;
            return await UpdateShiftAsync(shift);
        }

        public async Task<bool> ToggleShiftStatusAsync(int shiftId)
        {
            var shift = await GetShiftByIdAsync(shiftId);
            if (shift == null) return false;

            shift.IsActive = !shift.IsActive;
            return await UpdateShiftAsync(shift);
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
            var current = await GetCurrentEmployeeShiftAsync(employeeShift.EmployeeId);
            if (current != null)
            {
                current.IsCurrent = false;
                current.EffectiveTo = employeeShift.EffectiveFrom.AddDays(-1);
                _context.EmployeeShifts.Update(current);
            }

            employeeShift.IsCurrent = true;
            employeeShift.CreatedDate = DateTime.Now;

            _context.EmployeeShifts.Add(employeeShift);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateEmployeeShiftAsync(EmployeeShift employeeShift)
        {
            _context.EmployeeShifts.Update(employeeShift);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> RemoveEmployeeShiftAsync(int employeeShiftId)
        {
            var data = await _context.EmployeeShifts.FindAsync(employeeShiftId);
            if (data == null) return false;

            _context.EmployeeShifts.Remove(data);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> ChangeEmployeeShiftAsync(int employeeId, int newShiftId, DateTime effectiveFrom)
        {
            return await AssignShiftToEmployeeAsync(new EmployeeShift
            {
                EmployeeId = employeeId,
                ShiftId = newShiftId,
                EffectiveFrom = effectiveFrom
            });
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

            var lateTime = punchTime.Date.Add(shift.StartTime).AddMinutes(shift.GraceIn);
            return punchTime > lateTime ? punchTime - lateTime : TimeSpan.Zero;
        }

        public async Task<TimeSpan> CalculateEarlyOutTimeAsync(int employeeId, DateTime punchTime)
        {
            var shift = await GetCurrentShiftAsync(employeeId);
            if (shift == null) return TimeSpan.Zero;

            var earlyOut = punchTime.Date.Add(shift.EndTime).AddMinutes(-shift.GraceOut);
            return punchTime < earlyOut ? earlyOut - punchTime : TimeSpan.Zero;
        }

        // ================= REPORT =================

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
            return await _context.EmployeeShifts.CountAsync(x => x.ShiftId == shiftId && x.IsCurrent);
        }

        public async Task<List<ShiftSummary>> GetShiftSummaryReportAsync(DateTime fromDate, DateTime toDate)
        {
            var result = new List<ShiftSummary>();
            var shifts = await GetAllShiftsAsync();

            foreach (var shift in shifts)
            {
                var employees = await GetEmployeesByShiftAsync(shift.ShiftId);

                result.Add(new ShiftSummary
                {
                    ShiftId = shift.ShiftId,
                    ShiftName = shift.ShiftName,
                    ShiftCode = shift.ShiftCode,
                    TotalEmployees = employees.Count
                });
            }

            return result;
        }
    }
}
