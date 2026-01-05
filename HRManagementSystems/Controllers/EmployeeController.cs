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

        public IActionResult Index()
        {
            var employees = _employeeService.GetAll();
            return View(employees);
        }

        [HttpPost]
        public IActionResult Create([FromBody] Employee employee)
        {
            if (employee == null)
                return Json(new { success = false, message = "Invalid data" });

            var result = string.IsNullOrEmpty(employee.EmployeeCode)
                ? _employeeService.Insert(employee)
                : _employeeService.Update(employee);

            if (result)
                return Json(new { success = true, message = string.IsNullOrEmpty(employee.EmployeeCode) ? "Employee added successfully" : "Employee updated successfully" });
            else
                return Json(new { success = false, message = "Failed" });
        }

        [HttpGet]
        public IActionResult Get(string code)
        {
            var employee = _employeeService.GetByCode(code);
            if (employee != null)
                return Json(new { success = true, data = employee });
            return Json(new { success = false, message = "Employee not found" });
        }

        [HttpPost]
        public IActionResult Delete([FromBody] string employeeCode)
        {
            if (string.IsNullOrEmpty(employeeCode))
                return Json(new { success = false, message = "Invalid Employee Code" });

            bool result = _employeeService.Delete(employeeCode, out string message);
            return Json(new { success = result, message });
        }

    }
}
