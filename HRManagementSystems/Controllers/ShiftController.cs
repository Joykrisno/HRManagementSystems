using HRManagementSystems.Models;
using HRManagementSystems.Models.ViewModels;
using HRManagementSystems.Service.Shift;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class ShiftController : Controller
    {
        private readonly IShiftService _shiftService;
        private readonly ILogger<ShiftController> _logger;

        public ShiftController(IShiftService shiftService, ILogger<ShiftController> logger)
        {
            _shiftService = shiftService;
            _logger = logger;
        }

        // GET: Shift/Index
        public async Task<IActionResult> Index()
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                ViewBag.Role = role;

                // Get dashboard data
                var dashboardData = await _shiftService.GetShiftDashboardDataAsync();
                ViewBag.DashboardData = dashboardData;

                // Get shifts for the table
                var shifts = await _shiftService.GetAllShiftsAsync();
                return View(shifts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading shifts");
                TempData["ErrorMessage"] = "Error loading shift data";
                return View(new List<Models.Shift>());
            }
        }

        // GET: Shift/ManageAssignments
        public async Task<IActionResult> ManageAssignments(int? shiftId)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    TempData["ErrorMessage"] = "Access denied. Admin only.";
                    return RedirectToAction("Index");
                }

                ViewBag.AllShifts = await _shiftService.GetAllShiftsAsync();
                ViewBag.SelectedShiftId = shiftId;

                if (shiftId.HasValue && shiftId > 0)
                {
                    var shift = await _shiftService.GetShiftByIdAsync(shiftId.Value);
                    ViewBag.SelectedShift = shift;

                    // Get employees assigned to this shift
                    var assignedEmployees = await _shiftService.GetEmployeesByShiftIdAsync(shiftId.Value);
                    ViewBag.AssignedEmployees = assignedEmployees;

                    // Get employees without shift
                    var unassignedEmployees = await _shiftService.GetEmployeesWithoutShiftAsync();
                    ViewBag.UnassignedEmployees = unassignedEmployees;

                    // Get shift-wise employee counts for badges
                    var shiftCounts = await _shiftService.GetShiftWiseEmployeeCountAsync();
                    ViewBag.EmployeeShiftCounts = shiftCounts;
                }
                else
                {
                    // Get all employees without shift
                    var unassignedEmployees = await _shiftService.GetEmployeesWithoutShiftAsync();
                    ViewBag.UnassignedEmployees = unassignedEmployees;
                    ViewBag.AssignedEmployees = new List<Employee>();

                    // Get all shift counts
                    var shiftCounts = await _shiftService.GetShiftWiseEmployeeCountAsync();
                    ViewBag.EmployeeShiftCounts = shiftCounts;
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading shift assignments");

                // Return view with empty data
                ViewBag.AllShifts = new List<Shift>();
                ViewBag.UnassignedEmployees = new List<Employee>();
                ViewBag.AssignedEmployees = new List<Employee>();
                ViewBag.EmployeeShiftCounts = new Dictionary<string, int>();

                return View();
            }
        }

        // POST: Shift/AssignEmployee
        [HttpPost]
        public async Task<IActionResult> AssignEmployee(int employeeId, int shiftId)
        {
            try
            {
                var result = await _shiftService.AssignEmployeeToShiftAsync(employeeId, shiftId);
                return Json(new
                {
                    success = result,
                    message = result ? "Employee assigned successfully" : "Failed to assign employee"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning employee {employeeId} to shift {shiftId}");
                return Json(new { success = false, message = ex.Message });
            }
        }


        // POST: Shift/RemoveAssignment  
        [HttpPost]
        public async Task<IActionResult> RemoveAssignment(int employeeId, int shiftId)
        {
            try
            {
                var employeeShifts = await _shiftService.GetEmployeeShiftsAsync(employeeId);
                var currentShift = employeeShifts.FirstOrDefault(es => es.ShiftId == shiftId && es.IsCurrent);

                if (currentShift == null)
                {
                    return Json(new { success = false, message = "Assignment not found" });
                }

                var result = await _shiftService.RemoveEmployeeFromShiftAsync(currentShift.EmployeeShiftId);
                return Json(new
                {
                    success = result,
                    message = result ? "Assignment removed successfully" : "Failed to remove assignment"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing assignment for employee {employeeId} from shift {shiftId}");
                return Json(new { success = false, message = ex.Message });
            }
        }


        // GET: Shift/GetShiftById (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetShiftById(int id)
        {
            var shift = await _shiftService.GetShiftByIdAsync(id);
            return Json(shift);
        }

        // POST: Shift/Save (AJAX)
        [HttpPost]
        public async Task<IActionResult> Save(Shift model)
        {
            bool result = model.ShiftId == 0
                ? await _shiftService.CreateShiftAsync(model)
                : await _shiftService.UpdateShiftAsync(model);

            return Json(new { success = result, message = result ? "Saved successfully" : "Save failed" });
        }

        // POST: Shift/Delete (AJAX)
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _shiftService.DeleteShiftAsync(id);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting shift: {id}");
                return Json(new { success = false });
            }
        }

        // GET: Shift/GetShiftEmployees (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetShiftEmployees(int shiftId)
        {
            try
            {
                var employees = await _shiftService.GetEmployeesByShiftIdAsync(shiftId);
                return Json(new { success = true, employees = employees });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting employees for shift {shiftId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============= EXISTING METHODS =============

        // GET: Shift/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var shift = await _shiftService.GetShiftByIdAsync(id);
                if (shift == null)
                {
                    return NotFound();
                }

                // Get employees assigned to this shift
                var employees = await _shiftService.GetEmployeesByShiftAsync(id);
                ViewBag.Employees = employees;
                ViewBag.EmployeeCount = employees.Count;

                return View(shift);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading shift details: {id}");
                TempData["ErrorMessage"] = "Error loading shift details";
                return RedirectToAction("Index");
            }
        }

        // GET: Shift/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Shift/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Models.Shift shift)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var result = await _shiftService.CreateShiftAsync(shift);
                    if (result)
                    {
                        TempData["SuccessMessage"] = "Shift created successfully";
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Failed to create shift";
                    }
                }
                return View(shift);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating shift");
                TempData["ErrorMessage"] = "Error creating shift";
                return View(shift);
            }
        }

        // GET: Shift/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var shift = await _shiftService.GetShiftByIdAsync(id);
                if (shift == null)
                {
                    return NotFound();
                }
                return View(shift);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading shift for edit: {id}");
                TempData["ErrorMessage"] = "Error loading shift";
                return RedirectToAction("Index");
            }
        }

        // POST: Shift/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Models.Shift shift)
        {
            try
            {
                if (id != shift.ShiftId)
                {
                    return NotFound();
                }

                if (ModelState.IsValid)
                {
                    var result = await _shiftService.UpdateShiftAsync(shift);
                    if (result)
                    {
                        TempData["SuccessMessage"] = "Shift updated successfully";
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Failed to update shift";
                    }
                }
                return View(shift);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating shift: {id}");
                TempData["ErrorMessage"] = "Error updating shift";
                return View(shift);
            }
        }

        // POST: Shift/ToggleStatus/5
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var result = await _shiftService.ToggleShiftStatusAsync(id);
                return Json(new { success = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling shift status: {id}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Shift/CheckLate (API)
        [HttpPost]
        public async Task<IActionResult> CheckLate(int employeeId, DateTime punchTime)
        {
            try
            {
                var isLate = await _shiftService.IsEmployeeLateAsync(employeeId, punchTime);
                var lateTime = await _shiftService.CalculateLateTimeAsync(employeeId, punchTime);

                return Json(new
                {
                    isLate = isLate,
                    lateMinutes = lateTime.TotalMinutes,
                    lateTime = lateTime.ToString(@"hh\:mm")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking late: {employeeId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Shift/CheckEarlyOut (API)
        [HttpPost]
        public async Task<IActionResult> CheckEarlyOut(int employeeId, DateTime punchTime)
        {
            try
            {
                var isEarlyOut = await _shiftService.IsEmployeeEarlyOutAsync(employeeId, punchTime);
                var earlyOutTime = await _shiftService.CalculateEarlyOutTimeAsync(employeeId, punchTime);

                return Json(new
                {
                    isEarlyOut = isEarlyOut,
                    earlyOutMinutes = earlyOutTime.TotalMinutes,
                    earlyOutTime = earlyOutTime.ToString(@"hh\:mm")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking early out: {employeeId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Shift/CalculateOvertime (API)
        [HttpGet]
        public async Task<IActionResult> CalculateOvertime(int employeeId, DateTime inTime, DateTime outTime)
        {
            try
            {
                var overtime = await _shiftService.CalculateOvertimeAsync(employeeId, inTime, outTime);
                return Json(new
                {
                    overtimeMinutes = overtime.TotalMinutes,
                    overtime = overtime.ToString(@"hh\:mm")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calculating overtime: {employeeId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Shift/Report
        public async Task<IActionResult> Report(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                fromDate ??= DateTime.Today.AddMonths(-1);
                toDate ??= DateTime.Today;

                var report = await _shiftService.GetShiftSummaryReportAsync(fromDate.Value, toDate.Value);

                ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");

                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading shift report");
                TempData["ErrorMessage"] = "Error loading shift report";
                return View(new List<Models.ShiftSummary>());
            }
        }


        // NEW: Assign Temporary Shift
        [HttpPost]
        public async Task<IActionResult> AssignTemporaryShift([FromBody] TemporaryShiftAssignDto model)
        {
            try
            {
                var result = await _shiftService.AssignTemporaryShiftAsync(
                    model.EmployeeId,
                    model.ShiftId,
                    model.StartDate,
                    model.EndDate,
                    model.ReturnToShiftId);

                return Json(new
                {
                    success = result,
                    message = result
                        ? "Temporary shift assigned successfully"
                        : "Failed to assign"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning temporary shift");
                return Json(new { success = false, message = ex.Message });
            }
        }


        // NEW: End Temporary Shift
        [HttpPost]
        public async Task<IActionResult> EndTemporaryShift(int employeeId, DateTime endDate)
        {
            try
            {
                var result = await _shiftService.EndTemporaryShiftAsync(employeeId, endDate);
                return Json(new
                {
                    success = result,
                    message = result ? "Temporary shift ended successfully" : "Failed to end shift"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error ending temporary shift for employee {employeeId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // NEW: Get Current Shift Info
        [HttpGet]
        public async Task<IActionResult> GetCurrentShiftInfo(int employeeId)
        {
            try
            {
                var currentShift = await _shiftService.GetCurrentEmployeeShiftAsync(employeeId);
                if (currentShift == null)
                    return Json(new { success = false, message = "No current shift" });

                return Json(new
                {
                    success = true,
                    shiftId = currentShift.ShiftId,
                    shiftName = currentShift.Shift?.ShiftName,
                    isTemporary = currentShift.IsTemporary,
                    effectiveFrom = currentShift.EffectiveFrom.ToString("yyyy-MM-dd"),
                    effectiveTo = currentShift.EffectiveTo?.ToString("yyyy-MM-dd"),
                    returnToShiftId = currentShift.ReturnToShiftId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting current shift info for employee {employeeId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetTemporaryShiftDetails(int employeeId)
        {
            try
            {
                var tempShift = await _shiftService.GetCurrentTemporaryShiftAsync(employeeId);

                if (tempShift == null)
                    return Json(new { success = false });

                return Json(new
                {
                    success = true,
                    employeeName = tempShift.Employee.FullName,
                    shiftName = tempShift.Shift.ShiftName,
                    startDate = tempShift.EffectiveFrom.ToString("yyyy-MM-dd"),
                    endDate = tempShift.EffectiveTo?.ToString("yyyy-MM-dd"),
                    totalDays = (tempShift.EffectiveTo.Value - tempShift.EffectiveFrom).Days + 1,
                    returnShiftName = tempShift.ReturnToShift?.ShiftName,
                    returnDate = tempShift.ReturnDate?.ToString("yyyy-MM-dd")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading temporary shift details");
                return Json(new { success = false });
            }
        }


        [HttpPost]
        public async Task<IActionResult> RunTemporaryShiftReturn()
        {
            var count = await _shiftService.ProcessDueTemporaryShiftsAsync();
            return Json(new { success = true, processed = count });
        }


    }
}