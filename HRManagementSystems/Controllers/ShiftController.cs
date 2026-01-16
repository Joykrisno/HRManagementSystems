using HRManagementSystems.Models;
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

        //// POST: Shift/Delete/5
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    try
        //    {
        //        var result = await _shiftService.DeleteShiftAsync(id);
        //        if (result)
        //        {
        //            TempData["SuccessMessage"] = "Shift deleted successfully";
        //        }
        //        else
        //        {
        //            TempData["ErrorMessage"] = "Failed to delete shift";
        //        }
        //        return RedirectToAction("Index");
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, $"Error deleting shift: {id}");
        //        TempData["ErrorMessage"] = "Error deleting shift";
        //        return RedirectToAction("Index");
        //    }
        //}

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

        // GET: Shift/AssignEmployee
        public async Task<IActionResult> AssignEmployee(int shiftId)
        {
            try
            {
                var shift = await _shiftService.GetShiftByIdAsync(shiftId);
                if (shift == null)
                {
                    return NotFound();
                }

                ViewBag.Shift = shift;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading assign employee form: {shiftId}");
                TempData["ErrorMessage"] = "Error loading form";
                return RedirectToAction("Details", new { id = shiftId });
            }
        }

        // POST: Shift/AssignEmployee
        [HttpPost]
        public async Task<IActionResult> AssignEmployee(EmployeeShift employeeShift)
        {
            try
            {
                var result = await _shiftService.AssignShiftToEmployeeAsync(employeeShift);
                if (result)
                {
                    TempData["SuccessMessage"] = "Shift assigned to employee successfully";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to assign shift";
                }
                return RedirectToAction("Details", new { id = employeeShift.ShiftId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning shift to employee");
                TempData["ErrorMessage"] = "Error assigning shift";
                return View(employeeShift);
            }
        }

        // GET: Shift/EmployeeShiftHistory/5
        public async Task<IActionResult> EmployeeShiftHistory(int employeeId)
        {
            try
            {
                var shifts = await _shiftService.GetEmployeeShiftsAsync(employeeId);
                ViewBag.EmployeeId = employeeId;
                return View(shifts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading employee shift history: {employeeId}");
                TempData["ErrorMessage"] = "Error loading shift history";
                return RedirectToAction("Index", "Employee");
            }
        }

        // GET: Shift/GetCurrentShift/5 (API)
        [HttpGet]
        public async Task<IActionResult> GetCurrentShift(int employeeId)
        {
            try
            {
                var shift = await _shiftService.GetCurrentShiftAsync(employeeId);
                if (shift == null)
                {
                    return Json(new { success = false, message = "No shift assigned" });
                }

                return Json(new
                {
                    success = true,
                    shiftId = shift.ShiftId,
                    shiftName = shift.ShiftName,
                    shiftCode = shift.ShiftCode,
                    startTime = shift.StartTime.ToString(@"hh\:mm"),
                    endTime = shift.EndTime.ToString(@"hh\:mm"),
                    graceIn = shift.GraceIn,
                    graceOut = shift.GraceOut
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting current shift: {employeeId}");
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
                return View(new List<ShiftSummary>());
            }
        }


        [HttpGet]
        public async Task<IActionResult> GetShiftById(int id)
        {
            var shift = await _shiftService.GetShiftByIdAsync(id);
            return Json(shift);
        }

        [HttpPost]
        public async Task<IActionResult> Save(Shift model)
        {
            bool result = model.ShiftId == 0
                ? await _shiftService.CreateShiftAsync(model)
                : await _shiftService.UpdateShiftAsync(model);

            return Json(new { success = result, message = result ? "Saved successfully" : "Save failed" });
        }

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


    }
}