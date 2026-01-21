using HRManagementSystems.Models;
using HRManagementSystems.Service.LeaveApply;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class LeaveBalanceController : Controller
    {
        private readonly ILeaveApply _leaveService;

        public LeaveBalanceController(ILeaveApply leaveService)
        {
            _leaveService = leaveService;
        }

        // GET: Leave Balance Page
        public IActionResult Index()
        {
            return View();
        }

        // GET: Leave Balance Setup (Admin Only)
        [HttpGet]
        public async Task<IActionResult> Setup()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
                return RedirectToAction("Index", "Home");

            // Ensure methods exist in ILeaveApply and service
            var employees = await _leaveService.GetAllEmployeesAsync() ?? new System.Collections.Generic.List<Employee>();
            var leaveTypes = await _leaveService.GetLeaveTypesAsync() ?? new System.Collections.Generic.List<LeaveType>();
            var balances = await _leaveService.GetAllLeaveBalancesAsync(DateTime.Now.Year) ?? new System.Collections.Generic.List<LeaveBalance>();

            ViewBag.Employees = employees;
            ViewBag.LeaveTypes = leaveTypes;
            ViewBag.Balances = balances;
            ViewBag.CurrentYear = DateTime.Now.Year;

            return View();
        }

        // POST: Add/Update Leave Balance
        [HttpPost]
        public async Task<IActionResult> Setup(int employeeId, int leaveTypeId, int totalDays)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
                return Json(new { success = false, message = "Unauthorized" });

            if (totalDays <= 0)
                return Json(new { success = false, message = "Total days must be greater than zero" });

            var leaveBalance = new LeaveBalance
            {
                EmployeeId = employeeId,
                LeaveTypeId = leaveTypeId,
                TotalDays = totalDays,
                LeaveYear = DateTime.Now.Year
            };

            var result = await _leaveService.AddOrUpdateLeaveBalanceAsync(leaveBalance);

            return Json(new
            {
                success = result,
                message = result ? "Leave balance saved successfully!" : "Failed to save leave balance"
            });
        }
    }
}
