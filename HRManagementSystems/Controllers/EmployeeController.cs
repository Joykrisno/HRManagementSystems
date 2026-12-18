using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using HRManagementSystems.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class EmployeeController(DatabaseConnection db, BankDirectory directory, IWebHostEnvironment env) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (HttpContext.Session.GetString("UserRole") != "Admin")
            context.Result = Unauthorized();
    }

    public async Task<IActionResult> Index() =>
        View(await db.Employees.AsNoTracking().OrderByDescending(e => e.EmployeeId).ToListAsync());

    public async Task<IActionResult> Edit(int id = 0)
    {
        var employee = id == 0 ? new Employee { IsActive = true, EmployeeCode = await NextCode() } : await db.Employees.FindAsync(id);
        if (employee == null) return NotFound();
        ViewBag.Profile = await db.EmployeeProfiles.FindAsync(id) ?? new EmployeeProfile();
        var shifts = await db.shifts.Where(s => s.IsActive || s.ShiftId == employee.ShiftId)
            .OrderByDescending(s => s.ShiftCode == "GEN").ThenBy(s => s.ShiftId).ToListAsync();
        if (id == 0) employee.ShiftId = shifts.FirstOrDefault()?.ShiftId ?? 0;
        ViewBag.Shifts = shifts;
        return View(employee);
    }

    // Numeric device IDs only. Ignore admin, demo and other custom codes.
    private async Task<string> NextCode()
    {
        var max = await db.Database.SqlQuery<long>($"""
            SELECT COALESCE(MAX(TRY_CONVERT(bigint, EmployeeCode)), 0) AS [Value]
            FROM Employees WHERE EmployeeCode NOT LIKE '%[^0-9]%'
            """).SingleAsync();
        return ((decimal)max + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, bool active)
    {
        var employee = await db.Employees.FindAsync(id);
        if (employee == null) return NotFound();
        employee.IsActive = active;
        await db.SaveChangesAsync();
        TempData["Notice"] = $"{employee.FullName} is now {(active ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EmployeeEditor input)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
        var p = input.Profile;
        if (p.BirthDate > DateTime.Today || p.BirthDate >= input.JoinDate || p.ConfirmationDate < input.JoinDate)
            return BadRequest("Check birth, joining and confirmation dates.");
        if (input.Salary is decimal salary && salary != decimal.Round(salary, 2))
            return BadRequest("Use at most two decimal places for salary.");

        p.BranchName = null;
        if (p.BankName != null || p.RoutingNumber != null)
        {
            var bank = directory.Banks.SingleOrDefault(b => b.Name == p.BankName);
            var branch = bank?.Branches.FirstOrDefault(b => b.Routing == p.RoutingNumber);
            if (bank == null || (p.RoutingNumber != null && branch == null))
                return BadRequest("Check the selected bank and branch.");
            p.BranchName = branch?.Name;
        }

        var photo = input.ImageFile;
        var cv = input.CVFile;
        if (photo != null && (photo.Length > 2_097_152 || !new[] { ".jpg", ".jpeg", ".png" }.Contains(Path.GetExtension(photo.FileName).ToLowerInvariant())))
            return BadRequest("Choose a JPG or PNG file up to 2 MB.");
        if (cv != null && (cv.Length > 5_242_880 || !cv.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
            return BadRequest("Choose a PDF up to 5 MB.");

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var creating = input.EmployeeId == 0;
        var employee = creating ? new Employee { CreatedDate = DateTime.Now, ImagePath = "", CVPath = "" }
                                : await db.Employees.FindAsync(input.EmployeeId);
        if (employee == null) return NotFound();
        input.EmployeeCode = input.EmployeeCode?.Trim();
        if (string.IsNullOrEmpty(input.EmployeeCode))
            input.EmployeeCode = creating ? await NextCode() : employee.EmployeeCode;
        else if (creating && input.EmployeeCode == input.SuggestedCode)
            input.EmployeeCode = await NextCode();
        if (await db.Employees.AnyAsync(e => e.EmployeeCode == input.EmployeeCode && e.EmployeeId != input.EmployeeId))
            return Conflict("This employee code is already in use.");
        if (input.ShiftId == 0)
            input.ShiftId = creating ? await db.shifts.Where(s => s.IsActive)
                .OrderByDescending(s => s.ShiftCode == "GEN").ThenBy(s => s.ShiftId)
                .Select(s => s.ShiftId).FirstOrDefaultAsync() : employee.ShiftId;
        if (!await db.shifts.AnyAsync(s => s.ShiftId == input.ShiftId && (s.IsActive || s.ShiftId == employee.ShiftId)))
            return BadRequest("Select a valid shift.");

        if (creating) db.Employees.Add(employee);
        employee.EmployeeCode = input.EmployeeCode;
        employee.FullName = input.FullName.Trim();
        employee.Department = input.Department?.Trim() ?? "";
        employee.Designation = input.Designation?.Trim() ?? "";
        employee.Email = input.Email?.Trim() ?? "";
        employee.Phone = input.Phone.Trim();
        employee.Gender = input.Gender ?? "";
        employee.FatherName = input.FatherName ?? "";
        employee.MotherName = input.MotherName ?? "";
        employee.SpouseName = input.SpouseName ?? "";
        employee.PresentAddress = input.PresentAddress ?? "";
        employee.PermanentAddress = input.PermanentAddress ?? "";
        employee.IsMarried = input.IsMarried;
        employee.JoinDate = input.JoinDate;
        employee.ShiftId = input.ShiftId;
        employee.Salary = input.Salary;
        employee.IsActive = input.IsActive;
        if (photo != null) employee.ImagePath = await Upload(photo, "images");
        if (cv != null) employee.CVPath = await Upload(cv, "cv");
        await db.SaveChangesAsync();

        p.EmployeeId = employee.EmployeeId;
        var profile = await db.EmployeeProfiles.FindAsync(employee.EmployeeId);
        if (profile == null) db.EmployeeProfiles.Add(p);
        else db.Entry(profile).CurrentValues.SetValues(p);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = creating ? "Employee added" : "Employee updated";
        return Ok();
    }

    private async Task<string> Upload(IFormFile file, string folder)
    {
        var path = Path.Combine(env.ContentRootPath, "App_Data", "employees", folder);
        Directory.CreateDirectory(path);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = System.IO.File.Create(Path.Combine(path, name));
        await file.CopyToAsync(stream);
        return $"/EmployeeFiles/{folder}/{name}";
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await db.Employees.FindAsync(id);
        if (employee == null) return NotFound();
        if (await db.Users.AnyAsync(u => u.EmployeeId == id) || await db.Attendances.AnyAsync(a => a.EmployeeId == id)
            || await db.DailyAttendance.AnyAsync(a => a.EmployeeId == id) || await db.LeaveApplications.AnyAsync(l => l.EmployeeId == id)
            || await db.EmployeeShifts.AnyAsync(s => s.EmployeeId == id) || await db.LeaveBalances.AnyAsync(l => l.EmployeeId == id))
            TempData["Notice"] = "Linked records exist. Set the employee to inactive instead.";
        else
        {
            db.Employees.Remove(employee);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Employee deleted";
        }
        return RedirectToAction(nameof(Index));
    }
}
