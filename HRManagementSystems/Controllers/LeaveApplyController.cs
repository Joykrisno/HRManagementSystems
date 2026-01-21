using HRManagementSystems.Models;
using HRManagementSystems.Service.LeaveApply;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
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
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("UserRole");

            if (userId == null || string.IsNullOrEmpty(role))
                return RedirectToAction("Index", "Account");

            var employeeId = userId.Value; // Assuming UserId = EmployeeId

            try
            {
                // Get leave types
                var leaveTypes = await _leaveService.GetLeaveTypesAsync();
                ViewBag.LeaveTypes = leaveTypes;
                ViewBag.EmployeeId = employeeId;

                // Get leaves based on role
                List<Models.LeaveApply> leaves;

                if (role == "Admin")
                {
                    leaves = await _leaveService.GetAllLeavesAsync();
                }
                else
                {
                    leaves = await _leaveService.GetEmployeeLeavesAsync(employeeId);
                }

                return View(leaves);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading page. Please try again.";
                return View(new List<Models.LeaveApply>());
            }
        }

        public async Task<IActionResult> MyLeave()
        {
            // Check Login
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("UserRole");

            if (userId == null || string.IsNullOrEmpty(role))
                return RedirectToAction("Index", "Account");

            // Admin is not allowed to see My Leave
            if (role == "Admin")
                return RedirectToAction("Index"); // or Dashboard

            var employeeId = userId.Value;

            // Get only logged-in employee leave
            var leaves = await _leaveService.GetEmployeeLeavesAsync(employeeId);

            // Dashboard Summary
            ViewBag.TotalLeave = leaves.Count;
            ViewBag.Pending = leaves.Count(x => x.Status == "Pending");
            ViewBag.Approved = leaves.Count(x => x.Status == "Approved");
            ViewBag.Rejected = leaves.Count(x => x.Status == "Rejected");

            return View(leaves);
        }

        // GET: Leave Type Add Page (Admin only)
        [HttpGet]
        public IActionResult LeaveTypeAdd()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
                return RedirectToAction("Index", "Account"); // Restrict non-admin

            return View();
        }

        // POST: Leave Type Insert (Admin only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveTypeAdd(LeaveType model)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
                return RedirectToAction("Index", "Account");

            if (!ModelState.IsValid)
            {
                return View(model); // Show validation errors
            }

            var leaveType = new LeaveType
            {
                LeaveName = model.LeaveName,
                TotalDays = model.TotalDays,
                IsActive = true // Always active by default
            };

            var result = await _leaveService.AddLeaveTypeAsync(leaveType);

            if (result)
            {
                TempData["Success"] = "Leave Type added successfully!";
                return RedirectToAction("LeaveTypeAdd"); // Refresh page after save
            }
            else
            {
                TempData["Error"] = "Failed to add Leave Type";
                return View(model);
            }
        }



        // POST: Apply Leave
        [HttpPost]
        public async Task<IActionResult> ApplyLeave(
            int employeeId,
            int leaveTypeId,
            DateTime fromDate,
            DateTime toDate,
            string reason)
        {
            try
            {
                // Validation
                if (fromDate > toDate)
                {
                    return Json(new { success = false, message = "Invalid date range" });
                }

                var totalDays = (toDate - fromDate).Days + 1;

                // Create leave application
                var leaveApplication = new Models.LeaveApply
                {
                    EmployeeId = employeeId,
                    LeaveTypeId = leaveTypeId,
                    FromDate = fromDate,
                    ToDate = toDate,
                    TotalDays = totalDays,
                    Reason = reason
                };

                var result = await _leaveService.ApplyLeaveAsync(leaveApplication);

                return Json(new
                {
                    success = result,
                    message = result ? "Leave applied successfully!" : "Failed to apply leave"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // GET: Leave Details for Edit
        [HttpGet]
        public async Task<IActionResult> GetLeaveDetails(int id)
        {
            try
            {
                var leave = await _leaveService.GetLeaveByIdAsync(id);

                if (leave == null)
                    return Json(new { success = false, message = "Leave not found" });

                return Json(new
                {
                    success = true,
                    data = new
                    {leave.LeaveId,leave.EmployeeId,leave.LeaveTypeId,FromDate = leave.FromDate.ToString("yyyy-MM-dd"),ToDate = leave.ToDate.ToString("yyyy-MM-dd"),leave.TotalDays,leave.Reason,leave.Status
                    }
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Error loading leave details" });
            }
        }

        // POST: Update Leave
        [HttpPost]
        public async Task<IActionResult> UpdateLeave(int leaveId,int leaveTypeId,DateTime fromDate, DateTime toDate,string reason)
        {
            try
            {
                var totalDays = (toDate - fromDate).Days + 1;

                var leaveApplication = new Models.LeaveApply
                {
                    LeaveId = leaveId,
                    LeaveTypeId = leaveTypeId,
                    FromDate = fromDate,
                    ToDate = toDate,
                    TotalDays = totalDays,
                    Reason = reason
                };

                var result = await _leaveService.UpdateLeaveAsync(leaveApplication);

                return Json(new
                {
                    success = result,
                    message = result ? "Leave updated successfully!" : "Cannot update processed leave"
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Error updating leave" });
            }
        }

        // POST: Delete Leave
        [HttpPost]
        public async Task<IActionResult> DeleteLeave(int id)
        {
            try
            {
                var result = await _leaveService.DeleteLeaveAsync(id);

                return Json(new
                {
                    success = result,
                    message = result ? "Leave deleted successfully" : "Cannot delete processed leave"
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Error deleting leave" });
            }
        }

        // POST: Approve Leave (Admin only)
        [HttpPost]
        public async Task<IActionResult> ApproveLeave(int id)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, message = "Not logged in" });

                var result = await _leaveService.ApproveLeaveAsync(id, userId.Value);

                return Json(new
                {
                    success = result,
                    message = result ? "Leave approved!" : "Failed to approve leave"
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Error approving leave" });
            }
        }

        // POST: Reject Leave (Admin only)
        [HttpPost]
        public async Task<IActionResult> RejectLeave(int id)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, message = "Not logged in" });

                var result = await _leaveService.RejectLeaveAsync(id, userId.Value);

                return Json(new
                {
                    success = result,
                    message = result ? "Leave rejected!" : "Failed to reject leave"
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Error rejecting leave" });
            }
        }
    }
}