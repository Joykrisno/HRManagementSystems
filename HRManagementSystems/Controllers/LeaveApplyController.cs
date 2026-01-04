using HRManagementSystems.Models;
using HRManagementSystems.Service.LeaveApply;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class LeaveApplyController : Controller
    {
        private readonly ILeaveApply _leaveService;

        public LeaveApplyController(ILeaveApply leaveService)
        {
            _leaveService = leaveService;
        }

        // GET: Leave Apply Page
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Fetch leave types to show in the dropdown
            ViewBag.LeaveTypes = await _leaveService.GetLeaveTypesAsync();
            return View();
        }

        // POST: Submit Leave
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyLeave(
            int employeeId,
            int leaveTypeId,
            DateTime fromDate,
            DateTime toDate,
            string reason)
        {
            try
            {
                // Basic validation
                if (employeeId <= 0)
                {
                    TempData["Error"] = "Invalid employee.";
                    return RedirectToAction("Index");
                }

                if (fromDate > toDate)
                {
                    TempData["Error"] = "From Date cannot be after To Date.";
                    return RedirectToAction("Index");
                }

                var totalDays = (toDate - fromDate).Days + 1;

                if (totalDays <= 0)
                {
                    TempData["Error"] = "Total days must be greater than zero.";
                    return RedirectToAction("Index");
                }

                // Create leave application object
                var leaveApplication = new Models.LeaveApply
                {
                    EmployeeId = employeeId,
                    LeaveTypeId = leaveTypeId,
                    FromDate = fromDate,
                    ToDate = toDate,
                    TotalDays = totalDays,
                    Reason = reason,
                    Status = "Pending",
                    AppliedDate = DateTime.Now,
                    ApprovedBy = null,
                    ApprovedDate = null
                };

                // Save leave
                var result = await _leaveService.ApplyLeaveAsync(leaveApplication);

                if (result)
                    TempData["Success"] = "Leave applied successfully.";
                else
                    TempData["Error"] = "Failed to apply leave.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
