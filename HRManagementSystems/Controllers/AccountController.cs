using HRManagementSystems.Models;
using HRManagementSystems.Service.Accounts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystems.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Index(string username, string password)
        {
            var user = _accountService.Login(username, password);

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password";
                return View();
            }

            // Session set
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserRole", user.Role);
            HttpContext.Session.SetString("UserName", user.UserName);
            HttpContext.Session.SetString("EmployeeId", user.EmployeeId.ToString());
            HttpContext.Session.SetString("EmployeeCode", user.Employee.EmployeeCode);



            return RedirectToAction("Index", "Home");
        }

        public IActionResult Profile()
        {
            var employeeIdStr = HttpContext.Session.GetString("EmployeeId");

            if (string.IsNullOrEmpty(employeeIdStr))
            {
                return RedirectToAction("Index", "Account");
            }

            int employeeId = Convert.ToInt32(employeeIdStr);

            var employee = _accountService.GetEmployeeProfile(employeeId);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }


        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }
    }
}
