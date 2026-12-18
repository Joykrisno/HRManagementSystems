using HRManagementSystems.Models;
using HRManagementSystems.Service.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace HRManagementSystems.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (string.IsNullOrEmpty(role) || !userId.HasValue)
                return RedirectToAction("Index", "Account");

            if (role == "Admin")
            {
                var adminModel = _dashboardService.GetAdminDashboardData();
                return View("AdminDashboard", adminModel);
            }
            else // Employee
            {
                if (!int.TryParse(HttpContext.Session.GetString("EmployeeId"), out var employeeId)) return Unauthorized();
                var empModel = _dashboardService.GetEmployeeDashboardData(employeeId);
                return View("EmployeeDashboard", empModel);
            }
        }
    }
}
