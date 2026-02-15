using HRManagementSystems.Models;
using HRManagementSystems.Models.ViewModels;
using HRManagementSystems.Service.Shift;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class ShiftController : BaseController
    {
        private readonly IShiftService _shiftService;
        private readonly ILogger<ShiftController> _logger;

        public ShiftController(IShiftService shiftService, ILogger<ShiftController> logger, IOptions<CompanyInfo> companyInfo) : base(companyInfo)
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
        public async Task<IActionResult> Report(string? shiftCode, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    TempData["ErrorMessage"] = "Access denied";
                    return RedirectToAction("Index");
                }

                ViewBag.ShiftCode = shiftCode;
                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

                var report = await _shiftService.GetShiftReportAsync(shiftCode, fromDate, toDate);
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Shift Report");
                TempData["ErrorMessage"] = "Error generating report";
                return View(new List<ShiftReportViewModel>());
            }
        }



        [HttpGet]
        public async Task<IActionResult> GenerateReport(
    string? shiftCode,
    DateTime? fromDate,
    DateTime? toDate,
    string format)
        {
            if (format != "pdf")
                return BadRequest();

            // Use your existing model - ShiftReportViewModel
            var reportData = await _shiftService.GetShiftReportAsync(shiftCode, fromDate, toDate);

            if (reportData == null || !reportData.Any())
                return BadRequest("No data found");

            using var document = new PdfDocument();

            // ===== COMPANY INFORMATION =====
            string companyName = "HR MANAGEMENT SYSTEMS LTD.";
            string companyTagline = "Enterprise Human Resource Solutions";
            string companyAddress = "123 Corporate Avenue, Business District, Dhaka - 1205";
            string companyPhone = "+880 1234-567890";
            string companyEmail = "info@hrms.com";
            string companyWeb = "www.hrms.com";
            string companyTaxId = "TAX ID: 456789-123";
            string companyVAT = "VAT: 1234567890";

            var page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = PageOrientation.Landscape;

            var gfx = XGraphics.FromPdfPage(page);

            // ===== FONT DEFINITIONS =====
            var titleFont = new XFont("Arial", 18, XFontStyle.Bold);
            var titleLightFont = new XFont("Arial", 11, XFontStyle.Bold);
            var subTitleFont = new XFont("Arial", 14, XFontStyle.Bold);
            var headerFont = new XFont("Arial", 9, XFontStyle.Bold);
            var boldFont = new XFont("Arial", 8, XFontStyle.Bold);
            var normalFont = new XFont("Arial", 8, XFontStyle.Regular);
            var smallFont = new XFont("Arial", 7, XFontStyle.Regular);
            var xSmallFont = new XFont("Arial", 6, XFontStyle.Regular);

            // ===== PENS & BRUSHES =====
            var blackPen = new XPen(XColors.Black, 0.5);
            var thinBlackPen = new XPen(XColors.Black, 0.2);
            var lightGrayBrush = new XSolidBrush(XColor.FromArgb(250, 250, 250));
            var darkGrayBrush = new XSolidBrush(XColor.FromArgb(230, 230, 230));

            double margin = 25;
            double y = margin;
            double pageWidth = page.Width - (margin * 2);
            double rightX = page.Width - margin;

            // ===== COMPANY HEADER =====
            gfx.DrawLine(blackPen, margin, y - 5, page.Width - margin, y - 5);
            gfx.DrawLine(thinBlackPen, margin, y - 7, page.Width - margin, y - 7);

            gfx.DrawString(companyName, titleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 30), XStringFormats.TopLeft);
            y += 22;

            gfx.DrawString(companyTagline, titleLightFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 20), XStringFormats.TopLeft);
            y += 18;

            gfx.DrawLine(blackPen, margin, y, page.Width - margin, y);
            y += 8;

            // Contact Information
            gfx.DrawString("CORPORATE OFFICE", smallFont, XBrushes.Black,
                new XRect(margin, y, 120, 12), XStringFormats.TopLeft);
            gfx.DrawString(companyAddress, xSmallFont, XBrushes.Black,
                new XRect(margin, y + 12, 250, 12), XStringFormats.TopLeft);

            gfx.DrawString("CONTACT", smallFont, XBrushes.Black,
                new XRect(rightX - 200, y, 80, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Phone: {companyPhone}", xSmallFont, XBrushes.Black,
                new XRect(rightX - 200, y + 12, 200, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Email: {companyEmail}", xSmallFont, XBrushes.Black,
                new XRect(rightX - 200, y + 24, 200, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Web: {companyWeb}", xSmallFont, XBrushes.Black,
                new XRect(rightX - 200, y + 36, 200, 12), XStringFormats.TopLeft);

            y += 55;

            gfx.DrawString($"{companyTaxId}     |     {companyVAT}", xSmallFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 12), XStringFormats.TopLeft);
            y += 15;

            gfx.DrawLine(thinBlackPen, margin, y, page.Width - margin, y);
            y += 2;
            gfx.DrawLine(blackPen, margin, y, page.Width - margin, y);
            y += 15;

            // ===== REPORT TITLE =====
            gfx.DrawString("SHIFT REPORT", subTitleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 25), XStringFormats.Center);
            y += 25;

            gfx.DrawLine(blackPen, margin + 200, y - 5, page.Width - margin - 200, y - 5);
            y += 10;

            // ===== FILTER CARD =====
            gfx.DrawRectangle(lightGrayBrush, margin + 2, y + 2, pageWidth, 45);
            gfx.DrawRectangle(lightGrayBrush, margin + 1, y + 1, pageWidth, 45);
            gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 45);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 45);

            gfx.DrawLine(thinBlackPen, margin + 200, y, margin + 200, y + 45);
            gfx.DrawLine(thinBlackPen, margin + 450, y, margin + 450, y + 45);

            string fromDateText = fromDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string toDateText = toDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string shiftCodeText = string.IsNullOrEmpty(shiftCode) ? "All Shifts" : shiftCode;
            string reportDateText = DateTime.Now.ToString("dd-MMM-yyyy");
            string reportTimeText = DateTime.Now.ToString("hh:mm:ss tt");

            gfx.DrawString("DATE RANGE", xSmallFont, XBrushes.Black,
                new XRect(margin + 10, y + 6, 100, 10), XStringFormats.TopLeft);
            gfx.DrawString($"{fromDateText}  -  {toDateText}", boldFont, XBrushes.Black,
                new XRect(margin + 10, y + 20, 180, 15), XStringFormats.TopLeft);

            gfx.DrawString("SHIFT", xSmallFont, XBrushes.Black,
                new XRect(margin + 210, y + 6, 100, 10), XStringFormats.TopLeft);
            gfx.DrawString(shiftCodeText, boldFont, XBrushes.Black,
                new XRect(margin + 210, y + 20, 230, 15), XStringFormats.TopLeft);

            gfx.DrawString("REPORT GENERATED", xSmallFont, XBrushes.Black,
                new XRect(margin + 460, y + 6, 120, 10), XStringFormats.TopLeft);
            gfx.DrawString($"{reportDateText}  |  {reportTimeText}", boldFont, XBrushes.Black,
                new XRect(margin + 460, y + 20, 180, 15), XStringFormats.TopLeft);

            y += 60;

            // ===== TABLE HEADER =====
            string[] headers = {
        "SHIFT CODE", "SHIFT NAME", "START TIME", "END TIME",
        "TOTAL HOURS", "EMPLOYEES", "GRACE IN", "GRACE OUT", "STATUS"
    };

            double[] widths = { 70, 100, 65, 65, 60, 60, 55, 55, 55 };
            double x = margin;

            gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 20);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 20);
            gfx.DrawRectangle(thinBlackPen, margin + 1, y + 1, pageWidth - 2, 18);

            for (int i = 0; i < headers.Length; i++)
            {
                gfx.DrawRectangle(blackPen, x, y, widths[i], 20);
                gfx.DrawString(headers[i], headerFont, XBrushes.Black,
                    new XRect(x + 2, y + 4, widths[i] - 4, 14), XStringFormats.Center);
                x += widths[i];
            }

            y += 20;

            // ===== TABLE ROWS =====
            int rowCount = 0;
            foreach (var item in reportData)
            {
                if (rowCount % 2 == 0)
                {
                    gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 18);
                }

                x = margin;

                // SHIFT CODE
                gfx.DrawRectangle(blackPen, x, y, widths[0], 18);
                gfx.DrawString(item.ShiftCode ?? "-", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[0] - 4, 12), XStringFormats.Center);
                x += widths[0];

                // SHIFT NAME
                gfx.DrawRectangle(blackPen, x, y, widths[1], 18);
                string shiftName = item.ShiftName ?? "-";
                if (shiftName.Length > 18) shiftName = shiftName.Substring(0, 15) + "...";
                gfx.DrawString(shiftName, normalFont, XBrushes.Black,
                    new XRect(x + 4, y + 3, widths[1] - 8, 12), XStringFormats.TopLeft);
                x += widths[1];

                // START TIME
                gfx.DrawRectangle(blackPen, x, y, widths[2], 18);
                gfx.DrawString(item.StartTime.ToString(@"hh\:mm") ?? "-", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[2] - 4, 12), XStringFormats.Center);
                x += widths[2];

                // END TIME
                gfx.DrawRectangle(blackPen, x, y, widths[3], 18);
                gfx.DrawString(item.EndTime.ToString(@"hh\:mm") ?? "-", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[3] - 4, 12), XStringFormats.Center);
                x += widths[3];

                // TOTAL HOURS
                gfx.DrawRectangle(blackPen, x, y, widths[4], 18);
                double totalHours = (item.EndTime - item.StartTime).TotalHours;
                gfx.DrawString(totalHours.ToString("0.00"), normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[4] - 4, 12), XStringFormats.Center);
                x += widths[4];

                // EMPLOYEES
                gfx.DrawRectangle(blackPen, x, y, widths[5], 18);
                gfx.DrawString(item.TotalEmployees.ToString(), normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[5] - 4, 12), XStringFormats.Center);
                x += widths[5];

                // GRACE IN
                gfx.DrawRectangle(blackPen, x, y, widths[6], 18);
                gfx.DrawString(item.GraceIn.ToString() + " min", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[6] - 4, 12), XStringFormats.Center);
                x += widths[6];

                // GRACE OUT
                gfx.DrawRectangle(blackPen, x, y, widths[7], 18);
                gfx.DrawString(item.GraceOut.ToString() + " min", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[7] - 4, 12), XStringFormats.Center);
                x += widths[7];

                // STATUS
                gfx.DrawRectangle(blackPen, x, y, widths[8], 18);
                string status = item.IsActive ? "Active" : "Inactive";
                gfx.DrawString(status, normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[8] - 4, 12), XStringFormats.Center);

                y += 18;
                rowCount++;

                // ===== PAGE BREAK =====
                if (y > page.Height - 100)
                {
                    page = document.AddPage();
                    page.Size = PageSize.A4;
                    page.Orientation = PageOrientation.Landscape;
                    gfx = XGraphics.FromPdfPage(page);
                    y = margin;

                    gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 20);
                    gfx.DrawRectangle(blackPen, margin, y, pageWidth, 20);

                    x = margin;
                    for (int i = 0; i < headers.Length; i++)
                    {
                        gfx.DrawRectangle(blackPen, x, y, widths[i], 20);
                        gfx.DrawString(headers[i], headerFont, XBrushes.Black,
                            new XRect(x + 2, y + 4, widths[i] - 4, 14), XStringFormats.Center);
                        x += widths[i];
                    }
                    y += 20;
                }
            }

            // ===== EXECUTIVE SUMMARY =====
            y += 25;

            gfx.DrawRectangle(lightGrayBrush, margin + 2, y + 2, pageWidth, 70);
            gfx.DrawRectangle(lightGrayBrush, margin + 1, y + 1, pageWidth, 70);
            gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 70);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 70);

            gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 22);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 22);
            gfx.DrawString("📊 EXECUTIVE SUMMARY", boldFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 22), XStringFormats.Center);

            // Calculate Statistics using your model
            int totalShifts = reportData.Count();
            int activeShifts = reportData.Count(s => s.IsActive);
            int inactiveShifts = reportData.Count(s => !s.IsActive);
            int totalEmployees = reportData.Sum(s => s.TotalEmployees);
            double avgEmployees = totalShifts > 0 ? (double)totalEmployees / totalShifts : 0;
            double avgHours = reportData.Average(s => (s.EndTime - s.StartTime).TotalHours);

            gfx.DrawLine(thinBlackPen, margin + 200, y + 22, margin + 200, y + 70);
            gfx.DrawLine(thinBlackPen, margin + 400, y + 22, margin + 400, y + 70);

            // Column 1: SHIFT STATS
            gfx.DrawString("SHIFT STATS", smallFont, XBrushes.Black,
                new XRect(margin + 15, y + 28, 100, 10), XStringFormats.TopLeft);
            gfx.DrawLine(thinBlackPen, margin + 15, y + 38, margin + 185, y + 38);

            gfx.DrawString("Total Shifts:", normalFont, XBrushes.Black,
                new XRect(margin + 15, y + 45, 80, 12), XStringFormats.TopLeft);
            gfx.DrawString(totalShifts.ToString(), boldFont, XBrushes.Black,
                new XRect(margin + 115, y + 45, 50, 12), XStringFormats.TopRight);

            gfx.DrawString("Active Shifts:", normalFont, XBrushes.Black,
                new XRect(margin + 15, y + 60, 80, 12), XStringFormats.TopLeft);
            gfx.DrawString(activeShifts.ToString(), boldFont, XBrushes.Black,
                new XRect(margin + 115, y + 60, 50, 12), XStringFormats.TopRight);

            // Column 2: EMPLOYEE STATS
            gfx.DrawString("EMPLOYEE STATS", smallFont, XBrushes.Black,
                new XRect(margin + 215, y + 28, 100, 10), XStringFormats.TopLeft);
            gfx.DrawLine(thinBlackPen, margin + 215, y + 38, margin + 385, y + 38);

            gfx.DrawString("Total Employees:", normalFont, XBrushes.Black,
                new XRect(margin + 215, y + 45, 90, 12), XStringFormats.TopLeft);
            gfx.DrawString(totalEmployees.ToString(), boldFont, XBrushes.Black,
                new XRect(margin + 315, y + 45, 50, 12), XStringFormats.TopRight);

            gfx.DrawString("Avg Employees:", normalFont, XBrushes.Black,
                new XRect(margin + 215, y + 60, 90, 12), XStringFormats.TopLeft);
            gfx.DrawString($"{avgEmployees:0.0}", boldFont, XBrushes.Black,
                new XRect(margin + 315, y + 60, 50, 12), XStringFormats.TopRight);

            // Column 3: PERFORMANCE
            gfx.DrawString("PERFORMANCE", smallFont, XBrushes.Black,
                new XRect(margin + 415, y + 28, 100, 10), XStringFormats.TopLeft);
            gfx.DrawLine(thinBlackPen, margin + 415, y + 38, margin + 585, y + 38);

            gfx.DrawString("Avg Shift Hours:", normalFont, XBrushes.Black,
                new XRect(margin + 415, y + 45, 90, 12), XStringFormats.TopLeft);
            gfx.DrawString($"{avgHours:0.00} hrs", boldFont, XBrushes.Black,
                new XRect(margin + 515, y + 45, 50, 12), XStringFormats.TopRight);

            gfx.DrawString("Inactive Shifts:", normalFont, XBrushes.Black,
                new XRect(margin + 415, y + 60, 90, 12), XStringFormats.TopLeft);
            gfx.DrawString(inactiveShifts.ToString(), boldFont, XBrushes.Black,
                new XRect(margin + 515, y + 60, 50, 12), XStringFormats.TopRight);

            y += 90;

            // ===== FOOTER =====
            double footerY = page.Height - 25;
            gfx.DrawLine(blackPen, margin, footerY, page.Width - margin, footerY);
            gfx.DrawLine(thinBlackPen, margin, footerY - 2, page.Width - margin, footerY - 2);

            string userName = HttpContext.Session.GetString("UserName") ?? "Admin";

            gfx.DrawString($"Page {document.Pages.Count} of {document.Pages.Count}", xSmallFont, XBrushes.Black,
                new XRect(margin, footerY + 5, 150, 12), XStringFormats.TopLeft);

            gfx.DrawString($"Generated by: {userName} | {DateTime.Now:dd-MMM-yyyy hh:mm:ss tt}", xSmallFont, XBrushes.Black,
                new XRect(margin + (pageWidth / 3), footerY + 5, 250, 12), XStringFormats.Center);

            gfx.DrawString("⚡ CONFIDENTIAL - INTERNAL USE ONLY ⚡", xSmallFont, XBrushes.Black,
                new XRect(rightX - 220, footerY + 5, 220, 12), XStringFormats.TopRight);

            string reportId = $"RPT-SHF-{DateTime.Now:yyyyMMdd-HHmmss}";
            gfx.DrawString($"Report ID: {reportId}", xSmallFont, XBrushes.Black,
                new XRect(margin, footerY + 18, 200, 12), XStringFormats.TopLeft);

            using var stream = new MemoryStream();
            document.Save(stream, false);

            return File(
                stream.ToArray(),
                "application/pdf",
                $"Shift_Report_{DateTime.Now:yyyyMMddHHmmss}.pdf");
        }



        // GET: Shift/HistoryReport
        public async Task<IActionResult> HistoryReport(string? employeeCode, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    TempData["ErrorMessage"] = "Access denied";
                    return RedirectToAction("Index");
                }

                ViewBag.EmployeeCode = employeeCode;
                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

                var report = await _shiftService.GetShiftHistoryReportAsync(employeeCode, fromDate, toDate);
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Shift History Report");
                TempData["ErrorMessage"] = "Error generating report";
                return View(new ShiftHistoryReportViewModel());
            }
        }



        // GET: Shift/GenerateHistoryReport (PDF)
        [HttpGet]
        public async Task<IActionResult> GenerateHistoryReport(
            string? employeeCode,
            DateTime? fromDate,
            DateTime? toDate,
            string format)
        {
            if (format != "pdf")
                return BadRequest();

            var reportData = await _shiftService.GetShiftHistoryReportAsync(employeeCode, fromDate, toDate);

            if (reportData == null || !reportData.EmployeeHistories.Any())
                return BadRequest("No data found");

            using var document = new PdfDocument();

            // ===== COMPANY INFORMATION =====
            string companyName = _companyInfo.companyName;
            string companyTagline = _companyInfo.Tagline;
            string companyAddress = _companyInfo.companyAddress;
            string companyPhone = _companyInfo.companyPhone;
            string companyEmail = _companyInfo.companyEmail;
            string companyWeb = _companyInfo.companyWeb;
            string companyTaxId = _companyInfo.companyTaxId;
            string companyVAT = _companyInfo.companyVAT;

            var page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = PageOrientation.Landscape;

            var gfx = XGraphics.FromPdfPage(page);

            // ===== FONT DEFINITIONS =====
            var titleFont = new XFont("Arial", 18, XFontStyle.Bold);
            var titleLightFont = new XFont("Arial", 11, XFontStyle.Bold);
            var subTitleFont = new XFont("Arial", 14, XFontStyle.Bold);
            var headerFont = new XFont("Arial", 9, XFontStyle.Bold);
            var boldFont = new XFont("Arial", 8, XFontStyle.Bold);
            var normalFont = new XFont("Arial", 8, XFontStyle.Regular);
            var smallFont = new XFont("Arial", 7, XFontStyle.Regular);
            var xSmallFont = new XFont("Arial", 6, XFontStyle.Regular);

            // ===== PENS & BRUSHES =====
            var blackPen = new XPen(XColors.Black, 0.5);
            var thinBlackPen = new XPen(XColors.Black, 0.2);
            var lightGrayBrush = new XSolidBrush(XColor.FromArgb(250, 250, 250));
            var darkGrayBrush = new XSolidBrush(XColor.FromArgb(230, 230, 230));

            double margin = 20;
            double y = margin;
            double pageWidth = page.Width - (margin * 2);
            double rightX = page.Width - margin;

            // ===== COMPANY HEADER =====
            gfx.DrawLine(blackPen, margin, y - 5, page.Width - margin, y - 5);
            gfx.DrawLine(thinBlackPen, margin, y - 7, page.Width - margin, y - 7);

            gfx.DrawString(companyName, titleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 30), XStringFormats.TopLeft);
            y += 22;

            gfx.DrawString(companyTagline, titleLightFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 20), XStringFormats.TopLeft);
            y += 18;

            gfx.DrawLine(blackPen, margin, y, page.Width - margin, y);
            y += 8;

            // Contact Info
            gfx.DrawString("CORPORATE OFFICE", smallFont, XBrushes.Black,
                new XRect(margin, y, 120, 12), XStringFormats.TopLeft);
            gfx.DrawString(companyAddress, xSmallFont, XBrushes.Black,
                new XRect(margin, y + 12, 250, 12), XStringFormats.TopLeft);

            gfx.DrawString("CONTACT", smallFont, XBrushes.Black,
                new XRect(rightX - 200, y, 80, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Phone: {companyPhone}", xSmallFont, XBrushes.Black,
                new XRect(rightX - 200, y + 12, 200, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Email: {companyEmail}", xSmallFont, XBrushes.Black,
                new XRect(rightX - 200, y + 24, 200, 12), XStringFormats.TopLeft);

            y += 50;

            gfx.DrawLine(thinBlackPen, margin, y, page.Width - margin, y);
            y += 2;
            gfx.DrawLine(blackPen, margin, y, page.Width - margin, y);
            y += 15;

            // ===== REPORT TITLE =====
            gfx.DrawString("EMPLOYEE SHIFT HISTORY REPORT", subTitleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 25), XStringFormats.Center);
            y += 25;

            gfx.DrawLine(blackPen, margin + 150, y - 5, page.Width - margin - 150, y - 5);
            y += 10;

            // ===== FILTER CARD =====
            gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 45);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 45);

            string fromDateText = fromDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string toDateText = toDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string empCodeText = string.IsNullOrEmpty(employeeCode) ? "All Employees" : employeeCode;

            gfx.DrawString("FROM DATE:", smallFont, XBrushes.Black,
                new XRect(margin + 10, y + 8, 70, 12), XStringFormats.TopLeft);
            gfx.DrawString(fromDateText, normalFont, XBrushes.Black,
                new XRect(margin + 85, y + 8, 120, 12), XStringFormats.TopLeft);

            gfx.DrawString("TO DATE:", smallFont, XBrushes.Black,
                new XRect(margin + 10, y + 25, 70, 12), XStringFormats.TopLeft);
            gfx.DrawString(toDateText, normalFont, XBrushes.Black,
                new XRect(margin + 85, y + 25, 120, 12), XStringFormats.TopLeft);

            gfx.DrawString("EMPLOYEE:", smallFont, XBrushes.Black,
                new XRect(margin + 250, y + 8, 70, 12), XStringFormats.TopLeft);
            gfx.DrawString(empCodeText, normalFont, XBrushes.Black,
                new XRect(margin + 325, y + 8, 200, 12), XStringFormats.TopLeft);

            gfx.DrawString("GENERATED:", smallFont, XBrushes.Black,
                new XRect(margin + 250, y + 25, 80, 12), XStringFormats.TopLeft);
            gfx.DrawString(DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt"), normalFont, XBrushes.Black,
                new XRect(margin + 335, y + 25, 180, 12), XStringFormats.TopLeft);

            y += 60;

            // ===== EMPLOYEE LOOP =====
            foreach (var employee in reportData.EmployeeHistories)
            {
                // Employee Header Card
                gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 30);
                gfx.DrawRectangle(blackPen, margin, y, pageWidth, 30);

                gfx.DrawString($"Employee: {employee.EmployeeName} ({employee.EmployeeCode})", boldFont, XBrushes.Black,
                    new XRect(margin + 10, y + 5, 300, 12), XStringFormats.TopLeft);
                gfx.DrawString($"Dept: {employee.Department}", normalFont, XBrushes.Black,
                    new XRect(margin + 10, y + 18, 200, 12), XStringFormats.TopLeft);

                // Current Shift Badge
                if (employee.CurrentShift != null)
                {
                    gfx.DrawString("CURRENT SHIFT:", smallFont, XBrushes.Black,
                        new XRect(margin + 350, y + 8, 100, 10), XStringFormats.TopLeft);
                    gfx.DrawString($"{employee.CurrentShift.ShiftCode} - {employee.CurrentShift.ShiftName}",
                        boldFont, XBrushes.Black, new XRect(margin + 450, y + 8, 200, 12), XStringFormats.TopLeft);
                }

                y += 35;

                // Timeline Header
                string[] timelineHeaders = { "SL", "SHIFT", "TYPE", "FROM DATE", "TO DATE", "DURATION", "STATUS", "RETURN TO" };
                double[] colWidths = { 30, 90, 60, 70, 70, 60, 50, 80 };

                double x = margin;
                gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 18);
                gfx.DrawRectangle(blackPen, margin, y, pageWidth, 18);

                for (int i = 0; i < timelineHeaders.Length; i++)
                {
                    gfx.DrawRectangle(blackPen, x, y, colWidths[i], 18);
                    gfx.DrawString(timelineHeaders[i], headerFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[i] - 4, 12), XStringFormats.Center);
                    x += colWidths[i];
                }

                y += 18;

                // Timeline Rows
                int sl = 0;
                foreach (var history in employee.ShiftHistory.OrderByDescending(h => h.EffectiveFrom))
                {
                    sl++;
                    if (sl % 2 == 0)
                        gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 18);

                    x = margin;

                    // SL
                    gfx.DrawRectangle(blackPen, x, y, colWidths[0], 18);
                    gfx.DrawString(sl.ToString(), normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[0] - 4, 12), XStringFormats.Center);
                    x += colWidths[0];

                    // SHIFT
                    gfx.DrawRectangle(blackPen, x, y, colWidths[1], 18);
                    string shiftDisplay = $"{history.ShiftCode} - {history.ShiftName}";
                    if (shiftDisplay.Length > 15) shiftDisplay = shiftDisplay.Substring(0, 12) + "...";
                    gfx.DrawString(shiftDisplay, normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[1] - 4, 12), XStringFormats.TopLeft);
                    x += colWidths[1];

                    // TYPE
                    gfx.DrawRectangle(blackPen, x, y, colWidths[2], 18);
                    gfx.DrawString(history.ShiftType, normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[2] - 4, 12), XStringFormats.Center);
                    x += colWidths[2];

                    // FROM DATE
                    gfx.DrawRectangle(blackPen, x, y, colWidths[3], 18);
                    gfx.DrawString(history.EffectiveFrom.ToString("dd-MMM-yy"), normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[3] - 4, 12), XStringFormats.Center);
                    x += colWidths[3];

                    // TO DATE
                    gfx.DrawRectangle(blackPen, x, y, colWidths[4], 18);
                    string toDateStr = history.EffectiveTo?.ToString("dd-MMM-yy") ?? "Present";
                    gfx.DrawString(toDateStr, normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[4] - 4, 12), XStringFormats.Center);
                    x += colWidths[4];

                    // DURATION
                    gfx.DrawRectangle(blackPen, x, y, colWidths[5], 18);
                    gfx.DrawString(history.DurationDays + " days", normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[5] - 4, 12), XStringFormats.Center);
                    x += colWidths[5];

                    // STATUS
                    gfx.DrawRectangle(blackPen, x, y, colWidths[6], 18);
                    string status = history.IsCurrent ? "Current" : "Past";
                    gfx.DrawString(status, normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[6] - 4, 12), XStringFormats.Center);
                    x += colWidths[6];

                    // RETURN TO
                    gfx.DrawRectangle(blackPen, x, y, colWidths[7], 18);
                    string returnTo = history.ReturnToShiftName ?? "-";
                    if (returnTo.Length > 10) returnTo = returnTo.Substring(0, 8) + "...";
                    gfx.DrawString(returnTo, normalFont, XBrushes.Black,
                        new XRect(x + 2, y + 3, colWidths[7] - 4, 12), XStringFormats.Center);

                    y += 18;

                    // Page Break
                    if (y > page.Height - 50)
                    {
                        page = document.AddPage();
                        page.Size = PageSize.A4;
                        page.Orientation = PageOrientation.Landscape;
                        gfx = XGraphics.FromPdfPage(page);
                        y = margin;
                    }
                }

                // Next Shift Info
                if (employee.NextShift != null)
                {
                    y += 5;
                    gfx.DrawString($"➡ Next Shift: {employee.NextShift.ShiftName} from {employee.NextShiftDate:dd-MMM-yyyy}",
                        normalFont, XBrushes.Black, new XRect(margin + 20, y, 400, 12), XStringFormats.TopLeft);
                    y += 15;
                }

                y += 10;

                // Page Break between employees
                if (y > page.Height - 80)
                {
                    page = document.AddPage();
                    page.Size = PageSize.A4;
                    page.Orientation = PageOrientation.Landscape;
                    gfx = XGraphics.FromPdfPage(page);
                    y = margin;
                }
            }

            // ===== SUMMARY STATISTICS =====
            y += 15;

            gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 50);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 50);

            gfx.DrawString("📊 SUMMARY STATISTICS", boldFont, XBrushes.Black,
                new XRect(margin + 10, y + 5, pageWidth - 20, 12), XStringFormats.TopLeft);

            gfx.DrawString($"Total Employees: {reportData.TotalEmployees}", normalFont, XBrushes.Black,
                new XRect(margin + 20, y + 22, 200, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Total Shift Changes: {reportData.TotalShiftChanges}", normalFont, XBrushes.Black,
                new XRect(margin + 220, y + 22, 200, 12), XStringFormats.TopLeft);
            gfx.DrawString($"Avg Changes/Employee: {(reportData.TotalEmployees > 0 ? (reportData.TotalShiftChanges / (double)reportData.TotalEmployees).ToString("0.0") : "0")}",
                normalFont, XBrushes.Black, new XRect(margin + 420, y + 22, 200, 12), XStringFormats.TopLeft);

            y += 65;

            // ===== FOOTER =====
            double footerY = page.Height - 25;
            gfx.DrawLine(blackPen, margin, footerY, page.Width - margin, footerY);

            string userName = HttpContext.Session.GetString("UserName") ?? "Admin";
            gfx.DrawString($"Page {document.Pages.Count}", xSmallFont, XBrushes.Black,
                new XRect(margin, footerY + 5, 100, 10), XStringFormats.TopLeft);
            gfx.DrawString($"Generated by: {userName} | {DateTime.Now:dd-MMM-yyyy hh:mm:ss tt}",
                xSmallFont, XBrushes.Black, new XRect(margin + 200, footerY + 5, 300, 10), XStringFormats.Center);
            gfx.DrawString("CONFIDENTIAL", xSmallFont, XBrushes.Black,
                new XRect(rightX - 100, footerY + 5, 100, 10), XStringFormats.TopRight);

            using var stream = new MemoryStream();
            document.Save(stream, false);

            return File(
                stream.ToArray(),
                "application/pdf",
                $"Shift_History_Report_{DateTime.Now:yyyyMMddHHmmss}.pdf");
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