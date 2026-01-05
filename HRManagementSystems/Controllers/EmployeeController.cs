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

        // AJAX POST
        [HttpPost]
        public IActionResult Create([FromBody] Employee employee)
        {
            if (employee == null)
                return Json(new { success = false, message = "Invalid data" });

            var result = _employeeService.Insert(employee);

            if (result)
                return Json(new { success = true, message = "Employee added successfully" });
            else
                return Json(new { success = false, message = "Failed to add employee" });
        }
    }
}
