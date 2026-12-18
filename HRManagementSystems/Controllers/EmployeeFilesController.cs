using HRManagementSystems.LeaveManagementDBContext;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class EmployeeFilesController(DatabaseConnection db, IWebHostEnvironment env) : Controller
{
    [HttpGet("/EmployeeFiles/{folder}/{name}")]
    public async Task<IActionResult> Download(string folder, string name)
    {
        if (folder is not ("images" or "cv") || name != Path.GetFileName(name)
            || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _))
            return NotFound();
        if (!int.TryParse(HttpContext.Session.GetString("EmployeeId"), out var id))
            return Unauthorized();
        var admin = HttpContext.Session.GetString("UserRole") == "Admin";
        var url = $"/EmployeeFiles/{folder}/{name}";
        if (!await db.Employees.AnyAsync(e => (admin || e.EmployeeId == id)
            && (e.CVPath == url || e.ImagePath == url))) return NotFound();
        var file = Path.Combine(env.ContentRootPath, "App_Data", "employees", folder, name);
        if (!System.IO.File.Exists(file)) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        if (folder == "cv") return PhysicalFile(file, "application/pdf", "CV.pdf");
        return PhysicalFile(file, name.EndsWith(".png") ? "image/png" : "image/jpeg");
    }
}
