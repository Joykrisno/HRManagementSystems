using HRManagementSystems.Service.EmployeeService;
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
    }
}
