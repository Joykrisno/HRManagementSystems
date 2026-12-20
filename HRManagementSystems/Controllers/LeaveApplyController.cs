using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using HRManagementSystems.Service.LeaveApply;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class LeaveApplyController : Controller
    {
        private readonly ILeaveApply _leaveService;
        private readonly DatabaseConnection _context; // ✅ DbContext inject

        public LeaveApplyController(ILeaveApply leaveService, DatabaseConnection context)
        {
            _leaveService = leaveService;
            _context = context; // ✅ assign
        }



        // GET: Leave Apply Page
        public async Task<IActionResult> Index()
        {
            // 1️⃣ Get logged-in User info from session
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("UserRole");

            if (userId == null || string.IsNullOrEmpty(role))
                return RedirectToAction("Index", "Account");

            try
            {
                // 2️⃣ Get EmployeeId using UserId
                var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId.Value);

                if (user == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction("Index", "Account");
                }

                var employeeId = user.EmployeeId;

                // 3️⃣ Get leave types
                var leaveTypes = await _leaveService.GetLeaveTypesAsync();
                ViewBag.LeaveTypes = leaveTypes;
                ViewBag.EmployeeId = employeeId; // ✅ Razor view এর hidden input এর জন্য

                // 4️⃣ Get leave applications based on role
                List<LeaveApply> leaves;

                if (role == "Admin")
                {
                    leaves = await _leaveService.GetAllLeavesAsync();
                    ViewBag.Staff = await _context.Employees.AsNoTracking().Where(e => e.IsActive)
                        .OrderBy(e => e.EmployeeCode).Select(e => new Employee
                        {
                            EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, FullName = e.FullName
                        }).ToListAsync();
                }
                else
                {
                    leaves = await _leaveService.GetEmployeeLeavesAsync(employeeId);
                }

                return View(leaves);
            }
            catch (Exception ex)
            {
                // Log exception if needed
                Console.WriteLine($"Error loading leave page: {ex.Message}");
                TempData["Error"] = "Error loading page. Please try again.";
                return View(new List<LeaveApply>());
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
        [HttpGet]
        public async Task<IActionResult> GetLeaveTypes()
        {
            var data = await _leaveService.GetLeaveTypesAsync();
            return Json(data);
        }

        [HttpPost]
        public async Task<IActionResult> AddLeaveTypeAjax([FromBody] LeaveType model)
        {
            if (string.IsNullOrEmpty(model.LeaveName) || model.TotalDays <= 0)
            {
                return Json(new { success = false, message = "Invalid data" });
            }

            model.IsActive = true;

            var result = await _leaveService.AddLeaveTypeAsync(model);

            return Json(new
            {
                success = result,
                message = result ? "Leave Type added successfully" : "Failed to add Leave Type"
            });
        }


        // POST: Apply Leave
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyLeave(int employeeId, int leaveTypeId, DateTime fromDate, DateTime toDate, string reason)
        {
            try
            {
                if (HttpContext.Session.GetInt32("UserId") == null) return Unauthorized();
                if (HttpContext.Session.GetString("UserRole") != "Admin" &&
                    HttpContext.Session.GetString("EmployeeId") != employeeId.ToString()) return Unauthorized();
                if (!await _context.Employees.AnyAsync(e => e.EmployeeId == employeeId && e.IsActive))
                    return Json(new { success = false, message = "Select an active employee." });
                if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
                    return Json(new { success = false, message = "Enter at least 10 characters for the reason." });
                fromDate = fromDate.Date;
                toDate = toDate.Date;
                if (fromDate == default || fromDate > toDate || fromDate.Year != toDate.Year)
                {
                    return Json(new { success = false, message = "Invalid date range" });
                }

                int requestedDays = (toDate - fromDate).Days + 1;

                // Step 2: Get leave type info
                var leaveTypes = await _leaveService.GetLeaveTypesAsync();
                var leaveType = leaveTypes.FirstOrDefault(l => l.LeaveTypeId == leaveTypeId);

                if (leaveType == null)
                    return Json(new { success = false, message = "Leave type not found" });

                // Step 3: Check employee existing leaves for this type
                await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var employeeLeaves = await _context.LeaveApplications.AsNoTracking()
                    .Where(l => l.EmployeeId == employeeId && l.Status != "Rejected" && l.FromDate.Year == fromDate.Year).ToListAsync();
                if (employeeLeaves.Any(l => l.FromDate <= toDate && l.ToDate >= fromDate))
                    return Json(new { success = false, message = "Leave already requested for these dates." });
                var allowance = await _context.LeaveBalances.Where(b => b.EmployeeId == employeeId &&
                    b.LeaveTypeId == leaveTypeId && b.LeaveYear == fromDate.Year)
                    .Select(b => (int?)b.TotalDays).SingleOrDefaultAsync() ?? leaveType.TotalDays;

                int usedDays = employeeLeaves
                    .Where(l => l.LeaveTypeId == leaveTypeId && l.Status != "Rejected")
                    .Sum(l => l.TotalDays);

                if (requestedDays + usedDays > allowance)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"Cannot apply more than {allowance} days for {leaveType.LeaveName} leave."
                    });
                }

                // Step 4: Create LeaveApply object
                var leaveApplication = new LeaveApply
                {
                    EmployeeId = employeeId,
                    LeaveTypeId = leaveTypeId,
                    FromDate = fromDate,
                    ToDate = toDate,
                    TotalDays = requestedDays,
                    Reason = reason,
                    Status = "Pending",
                    AppliedDate = DateTime.Now
                };

                // Step 5: Save using service
                var result = await _leaveService.ApplyLeaveAsync(leaveApplication);
                if (result) await transaction.CommitAsync();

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
            if (HttpContext.Session.GetString("UserRole") != "Admin") return Unauthorized();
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
            if (HttpContext.Session.GetString("UserRole") != "Admin") return Unauthorized();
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
