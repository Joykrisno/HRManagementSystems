using HRManagementSystems.Service.EmployeeService;
using HRManagementSystems.Models;
using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystems.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;

        public EmployeeController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        // =========================
        // Index - List All Employees
        // =========================
        public IActionResult Index()
        {
            var employees = _employeeService.GetAll();
            return View(employees);
        }

        // =========================
        // Create / Add Employee
        // =========================
        [HttpPost]
        public async Task<IActionResult> Create(Employee employee, IFormFile ImageFile, IFormFile CVFile)
        {
            if (employee == null)
                return Json(new { success = false, message = "Invalid data" });

            try
            {
     
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var fileName = Path.GetFileName(ImageFile.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/images", fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await ImageFile.CopyToAsync(stream);
                    employee.ImagePath = "/uploads/images/" + fileName;
                }
                if (CVFile != null && CVFile.Length > 0)
                {
                    var fileName = Path.GetFileName(CVFile.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/cv", fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await CVFile.CopyToAsync(stream);
                    employee.CVPath = "/uploads/cv/" + fileName;
                }
                if (string.IsNullOrEmpty(employee.EmployeeCode))
                {
                    employee.EmployeeCode = GenerateEmployeeCode();
                }
                employee.IsMarried = employee.IsMarried;
                employee.IsActive = true; // default active
                var result = _employeeService.Insert(employee);

                if (result)
                    return Json(new { success = true, message = "Employee added successfully" });
                else
                    return Json(new { success = false, message = "Insert failed" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // =========================
        // Get Employee by Code
        // =========================
        [HttpGet]
        public IActionResult Get(string code)
        {
            var employee = _employeeService.GetByCode(code);
            if (employee != null)
                return Json(new { success = true, data = employee });
            return Json(new { success = false, message = "Employee not found" });
        }

        // =========================
        // Delete Employee
        // =========================
        [HttpPost]
        public IActionResult Delete([FromBody] string employeeCode)
        {
            if (string.IsNullOrEmpty(employeeCode))
                return Json(new { success = false, message = "Invalid Employee Code" });

            bool result = _employeeService.Delete(employeeCode, out string message);
            return Json(new { success = result, message });
        }

        // =========================
        // Helper: Generate Employee Code
        // =========================
        private string GenerateEmployeeCode()
        {
            // Simple example: EMP + timestamp
            return "EMP" + DateTime.Now.ToString("yyyyMMddHHmmss");
        }
    }
}
