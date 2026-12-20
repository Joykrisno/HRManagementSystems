using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class WorkforceController(DatabaseConnection db) : Controller
{
    public sealed record Day(int Id, string Code, string Name, string Department, int ShiftId, DailyAttendance Log);
    public sealed record Summary(DateTime From, DateTime To, bool Demo, int? ShiftId, int? EmployeeId,
        List<Shift> Shifts, List<Day> Rows);

    public async Task<IActionResult> Index(DateTime? from, DateTime? to, int? shiftId, int? employeeId, bool demo = true)
    {
        if (HttpContext.Session.GetString("UserRole") != "Admin") return Unauthorized();
        var days = db.DailyAttendance.AsNoTracking().Where(d => demo
            ? d.Remarks == "SIM-202612" : d.Remarks != "SIM-202612");
        var end = to?.Date ?? (demo ? await days.MaxAsync(d => (DateTime?)d.AttendanceDate) : null) ?? DateTime.Today;
        var start = from?.Date ?? end.AddDays(-13);
        if (!ModelState.IsValid || start > end || (end - start).Days > 92 || end == DateTime.MaxValue.Date)
            return BadRequest("Select a valid date range of up to 93 days.");
        var until = end.AddDays(1);
        var records = days.Where(d => d.AttendanceDate >= start && d.AttendanceDate < until)
            .Select(d => new {
                Log = d, d.Employee.FullName, d.Employee.Department,
                ShiftId = db.EmployeeShifts.Where(s => s.EmployeeId == d.EmployeeId &&
                    s.EffectiveFrom <= d.AttendanceDate && (s.EffectiveTo == null || s.EffectiveTo >= d.AttendanceDate))
                    .OrderByDescending(s => s.EffectiveFrom).ThenByDescending(s => s.EmployeeShiftId)
                    .Select(s => (int?)s.ShiftId).FirstOrDefault() ?? d.Employee.ShiftId
            });
        if (shiftId.HasValue) records = records.Where(x => x.ShiftId == shiftId);
        if (employeeId.HasValue) records = records.Where(x => x.Log.EmployeeId == employeeId);
        var rows = await records.OrderByDescending(x => x.Log.AttendanceDate).ThenBy(x => x.Log.EmployeeCode)
            .Select(x => new Day(x.Log.EmployeeId, x.Log.EmployeeCode, x.FullName, x.Department, x.ShiftId, x.Log))
            .ToListAsync();
        var shifts = await db.shifts.AsNoTracking().OrderBy(s => s.StartTime).ToListAsync();
        return View(new Summary(start, end, demo, shiftId, employeeId, shifts, rows));
    }
}
