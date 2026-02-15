using HRManagementSystems.Models;
using HRManagementSystems.Service.Attendance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class AttendanceController : BaseController
    {
        private readonly IAttendanceService _attendanceService;
        private readonly ILogger<AttendanceController> _logger;

        public AttendanceController(
            IAttendanceService attendanceService,
            ILogger<AttendanceController> logger,
            IOptions<CompanyInfo> companyInfo) : base(companyInfo)

        {
            _attendanceService = attendanceService;
            _logger = logger;
        }

        // GET: Attendance/Index (Admin Report)
        public async Task<IActionResult> Index()
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                var employeeId = HttpContext.Session.GetString("EmployeeId");
                var employeeCode = HttpContext.Session.GetString("EmployeeCode");

                if (string.IsNullOrEmpty(employeeId))
                {
                    return RedirectToAction("Index", "Account");
                }

                ViewBag.Role = role;
                ViewBag.EmployeeId = Convert.ToInt32(employeeId);
                ViewBag.EmployeeCode = employeeCode;
                ViewBag.UserName = HttpContext.Session.GetString("UserName");

                // Get TodaySummary for stats
                var todaySummary = await _attendanceService.GetTodaySummaryAsync();
                ViewBag.TodaySummary = todaySummary;
                // Admin sees all, Employee sees only their own
                if (role == "Admin")
                {
                    var allAttendance = await _attendanceService.GetAllAttendanceAsync();
                    return View(allAttendance);
                }
                else
                {
                    var myAttendance = await _attendanceService.GetAttendanceByEmployeeAsync(Convert.ToInt32(employeeId));
                    return View("MyAttendance", myAttendance);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Attendance Index");
                TempData["ErrorMessage"] = "Error loading attendance data";
                return View(new List<HRManagementSystems.Models.Attendances>());
            }
        }

 
        public async Task<IActionResult> MyAttendance()
        {
            try
            {
                var employeeId = HttpContext.Session.GetString("EmployeeId");
                if (string.IsNullOrEmpty(employeeId))
                {
                    return RedirectToAction("Login", "Account");
                }

                ViewBag.EmployeeId = Convert.ToInt32(employeeId);
                var employeeCode = HttpContext.Session.GetString("EmployeeCode");
                if (string.IsNullOrEmpty(employeeCode))
                {
                    _logger.LogWarning("EmployeeCode session is empty");
                    employeeCode = "N/A";
                }

                ViewBag.EmployeeCode = employeeCode;
                ViewBag.UserName = HttpContext.Session.GetString("UserName");

                var attendance = await _attendanceService.GetAttendanceByEmployeeAsync(Convert.ToInt32(employeeId));
                return View(attendance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MyAttendance");
                TempData["ErrorMessage"] = "Error loading your attendance";
                return View(new List<HRManagementSystems.Models.Attendances>());
            }
        }


        // GET: Attendance/Report (Admin Report with filters)
        public async Task<IActionResult> Report(string? employeeCode, DateTime? fromDate, DateTime? toDate)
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

                var report = await _attendanceService.GetAttendanceReportAsync(employeeCode, fromDate, toDate);
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Attendance Report");
                TempData["ErrorMessage"] = "Error generating report";
                return View(new List<AttendanceReport>());
            }
        }

        // GET: Attendance/Sync (Sync from ZKTeco Device)
        public IActionResult Sync()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied";
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Attendance/SyncFromDevice
        [HttpPost]
        public async Task<IActionResult> SyncFromDevice(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    return Json(new { success = false, message = "Access denied" });
                }

                var result = await _attendanceService.SyncFromDeviceAsync(fromDate, toDate);

                if (result.Success)
                {
                    return Json(new
                    {
                        success = true,
                        message = $"Successfully synced {result.SyncedCount} records"
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = false,
                        message = result.Message
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing attendance");
                return Json(new
                {
                    success = false,
                    message = "Error syncing attendance data"
                });
            }
        }

        // GET: Attendance/ManualEntry (Admin only)
        public IActionResult ManualEntry()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied";
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Attendance/CreateManual
        [HttpPost]
        public async Task<IActionResult> CreateManual(
            string employeeCode,
            DateTime punchTime,
            string punchType,
            string? remarks)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    return Json(new { success = false, message = "Access denied" });
                }

                var result = await _attendanceService.CreateManualAttendanceAsync(
                    employeeCode, punchTime, punchType, remarks);

                return Json(new
                {
                    success = result.Success,
                    message = result.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating manual attendance");
                return Json(new
                {
                    success = false,
                    message = "Error creating attendance record"
                });
            }
        }

        // GET: Attendance/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var attendance = await _attendanceService.GetAttendanceByIdAsync(id);
                if (attendance == null)
                {
                    return NotFound();
                }

                return View(attendance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting attendance details for ID: {id}");
                TempData["ErrorMessage"] = "Error loading attendance details";
                return RedirectToAction("Index");
            }
        }

        // POST: Attendance/Delete/5 (Admin only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var role = HttpContext.Session.GetString("UserRole");
                if (role != "Admin")
                {
                    TempData["ErrorMessage"] = "Access denied";
                    return RedirectToAction("Index");
                }

                var result = await _attendanceService.DeleteAttendanceAsync(id);
                if (result)
                {
                    TempData["SuccessMessage"] = "Attendance record deleted successfully";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error deleting attendance record";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting attendance ID: {id}");
                TempData["ErrorMessage"] = "Error deleting attendance record";
                return RedirectToAction("Index");
            }
        }

        // GET: Attendance/TodaySummary (Dashboard widget)
        public async Task<IActionResult> TodaySummary()
        {
            try
            {
                var summary = await _attendanceService.GetTodaySummaryAsync();
                return PartialView("_TodaySummary", summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting today's summary");
                return PartialView("_TodaySummary", new TodaySummary());
            }
        }

        // GET: Attendance/GetLastPunch
        public async Task<IActionResult> GetLastPunch()
        {
            try
            {
                var employeeId = HttpContext.Session.GetString("EmployeeId");
                if (string.IsNullOrEmpty(employeeId))
                {
                    return Json(new { success = false });
                }

                var lastPunch = await _attendanceService.GetLastPunchAsync(Convert.ToInt32(employeeId));
                return Json(new
                {
                    success = true,
                    lastPunch = lastPunch?.PunchTime.ToString("hh:mm tt"),
                    punchType = lastPunch?.PunchType,
                    date = lastPunch?.PunchTime.ToString("dd-MMM-yyyy")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting last punch");
                return Json(new { success = false });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetMonthlySummary(int employeeId, int month, int year)
        {
            try
            {
                var summary = await _attendanceService.GetEmployeeMonthlySummaryAsync(employeeId, month, year);
                return Json(new
                {
                    success = true,
                    presentDays = summary.PresentDays,
                    lateDays = summary.LateDays,
                    absentDays = summary.AbsentDays,
                    totalHours = summary.WorkingHours
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly summary");
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CalculateWorkingHours(int employeeId, string date)
        {
            try
            {
                var targetDate = DateTime.Parse(date);
                var hours = await _attendanceService.CalculateWorkingHoursAsync(employeeId, targetDate);
                return Json(new
                {
                    success = true,
                    hours = hours
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating working hours");
                return Json(new
                {
                    success = false,
                    hours = 0
                });
            }
        }


        [HttpGet]
        public async Task<IActionResult> GenerateReport(string? employeeCode,DateTime? fromDate,DateTime? toDate,string format)
        {
            if (format != "pdf")
                return BadRequest();

            var reportData = await _attendanceService
                .GetAttendanceReportAsync(employeeCode, fromDate, toDate);

            if (reportData == null || !reportData.Any())
                return BadRequest("No data found");

            using var document = new PdfDocument();

            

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

            // Font Definitions - Professional Fonts
            var titleFont = new XFont("Arial", 16, XFontStyle.Bold);
            var subTitleFont = new XFont("Arial", 12, XFontStyle.Bold);
            var headerFont = new XFont("Arial", 9, XFontStyle.Bold);
            var boldFont = new XFont("Arial", 8, XFontStyle.Bold);  // ← FIXED: Added boldFont
            var normalFont = new XFont("Arial", 8, XFontStyle.Regular);
            var smallFont = new XFont("Arial", 7, XFontStyle.Regular);

            // Pens and Brushes - Clean Black & White
            var blackPen = new XPen(XColors.Black, 0.5);
            var lightGrayBrush = new XSolidBrush(XColor.FromArgb(245, 245, 245));
            var darkGrayBrush = new XSolidBrush(XColor.FromArgb(230, 230, 230));

            double margin = 25;
            double y = margin;
            double pageWidth = page.Width - (margin * 2);

            // ===== COMPANY HEADER (NO LOGO) =====
            gfx.DrawString(companyName, titleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 25), XStringFormats.TopLeft);
            y += 20;

            gfx.DrawString(companyAddress, normalFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 15), XStringFormats.TopLeft);
            y += 15;

            gfx.DrawString($"Phone: {companyPhone}  |  Email: {companyEmail}  |  Web: {companyWeb}",
                smallFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 15), XStringFormats.TopLeft);
            y += 20;

            // Horizontal Line
            gfx.DrawLine(blackPen, margin, y, page.Width - margin, y);
            y += 15;

            // ===== REPORT TITLE =====
            gfx.DrawString("ATTENDANCE REPORT", subTitleFont, XBrushes.Black,
                new XRect(margin, y, pageWidth, 20), XStringFormats.Center);
            y += 25;

            // ===== FILTER INFORMATION =====
            gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 45);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 45);

            string fromDateText = fromDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string toDateText = toDate?.ToString("dd-MMM-yyyy") ?? "All Records";
            string empCodeText = string.IsNullOrEmpty(employeeCode) ? "All Employees" : employeeCode;
            string reportDateText = DateTime.Now.ToString("dd-MMM-yyyy");
            string reportTimeText = DateTime.Now.ToString("hh:mm tt");

            // Left Column - Date Filters
            gfx.DrawString("FROM DATE:", headerFont, XBrushes.Black,
                new XRect(margin + 8, y + 6, 70, 14), XStringFormats.TopLeft);
            gfx.DrawString(fromDateText, normalFont, XBrushes.Black,
                new XRect(margin + 85, y + 6, 120, 14), XStringFormats.TopLeft);

            gfx.DrawString("TO DATE:", headerFont, XBrushes.Black,
                new XRect(margin + 8, y + 24, 70, 14), XStringFormats.TopLeft);
            gfx.DrawString(toDateText, normalFont, XBrushes.Black,
                new XRect(margin + 85, y + 24, 120, 14), XStringFormats.TopLeft);

            // Middle Column - Employee Filter
            gfx.DrawString("EMPLOYEE:", headerFont, XBrushes.Black,
                new XRect(margin + 220, y + 6, 70, 14), XStringFormats.TopLeft);
            gfx.DrawString(empCodeText, normalFont, XBrushes.Black,
                new XRect(margin + 295, y + 6, 150, 14), XStringFormats.TopLeft);

            // Right Column - Generation Info
            gfx.DrawString("GENERATED:", headerFont, XBrushes.Black,
                new XRect(margin + 470, y + 6, 80, 14), XStringFormats.TopLeft);
            gfx.DrawString(reportDateText, normalFont, XBrushes.Black,
                new XRect(margin + 555, y + 6, 100, 14), XStringFormats.TopLeft);

            gfx.DrawString("TIME:", headerFont, XBrushes.Black,
                new XRect(margin + 470, y + 24, 80, 14), XStringFormats.TopLeft);
            gfx.DrawString(reportTimeText, normalFont, XBrushes.Black,
                new XRect(margin + 555, y + 24, 100, 14), XStringFormats.TopLeft);

            y += 60;

            // ===== TABLE HEADER =====
            string[] headers = {
        "DATE", "EMP CODE", "EMPLOYEE NAME", "IN TIME", "OUT TIME",
        "WORK HRS", "STATUS", "LATE BY", "EARLY BY"
    };

            double[] widths = { 70, 65, 100, 60, 60, 50, 60, 50, 50 };
            double x = margin;

            // Header Background
            gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 20);
            gfx.DrawRectangle(blackPen, margin, y, pageWidth, 20);

            // Header Text
            for (int i = 0; i < headers.Length; i++)
            {
                gfx.DrawRectangle(blackPen, x, y, widths[i], 20);
                gfx.DrawString(headers[i], headerFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[i] - 4, 14),
                    i == 2 ? XStringFormats.TopLeft : XStringFormats.Center);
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

                // DATE
                gfx.DrawRectangle(blackPen, x, y, widths[0], 18);
                gfx.DrawString(item.Date.ToString("dd-MMM-yy"), normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[0] - 4, 12), XStringFormats.Center);
                x += widths[0];

                // EMPLOYEE CODE
                gfx.DrawRectangle(blackPen, x, y, widths[1], 18);
                gfx.DrawString(item.EmployeeCode ?? "-", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[1] - 4, 12), XStringFormats.Center);
                x += widths[1];

                // EMPLOYEE NAME
                gfx.DrawRectangle(blackPen, x, y, widths[2], 18);
                string empName = item.EmployeeName ?? "-";
                if (empName.Length > 22) empName = empName.Substring(0, 19) + "...";
                gfx.DrawString(empName, normalFont, XBrushes.Black,
                    new XRect(x + 4, y + 3, widths[2] - 8, 12), XStringFormats.TopLeft);
                x += widths[2];

                // IN TIME
                gfx.DrawRectangle(blackPen, x, y, widths[3], 18);
                string inTime = item.InTime?.ToString("hh:mm tt") ?? "-";
                if (inTime.Length > 5) inTime = inTime.ToUpper().Replace(" ", "");
                gfx.DrawString(inTime, normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[3] - 4, 12), XStringFormats.Center);
                x += widths[3];

                // OUT TIME
                gfx.DrawRectangle(blackPen, x, y, widths[4], 18);
                string outTime = item.OutTime?.ToString("hh:mm tt") ?? "-";
                if (outTime.Length > 5) outTime = outTime.ToUpper().Replace(" ", "");
                gfx.DrawString(outTime, normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[4] - 4, 12), XStringFormats.Center);
                x += widths[4];

                // WORK HOURS
                gfx.DrawRectangle(blackPen, x, y, widths[5], 18);
                double workHours = item.WorkingMinutes / 60.0;
                gfx.DrawString(workHours.ToString("0.00"), normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[5] - 4, 12), XStringFormats.Center);
                x += widths[5];

                // STATUS
                gfx.DrawRectangle(blackPen, x, y, widths[6], 18);
                gfx.DrawString(item.Status ?? "-", normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[6] - 4, 12), XStringFormats.Center);
                x += widths[6];

                // LATE BY
                gfx.DrawRectangle(blackPen, x, y, widths[7], 18);
                string lateBy = FormatMinutes(item.LateBy);
                gfx.DrawString(lateBy, normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[7] - 4, 12), XStringFormats.Center);
                x += widths[7];

                // EARLY BY
                gfx.DrawRectangle(blackPen, x, y, widths[8], 18);
                string earlyBy = FormatMinutes(item.EarlyBy);
                gfx.DrawString(earlyBy, normalFont, XBrushes.Black,
                    new XRect(x + 2, y + 3, widths[8] - 4, 12), XStringFormats.Center);

                y += 18;
                rowCount++;

                // ===== PAGE BREAK =====
                if (y > page.Height - 80)
                {
                    page = document.AddPage();
                    page.Size = PageSize.A4;
                    page.Orientation = PageOrientation.Landscape;
                    gfx = XGraphics.FromPdfPage(page);
                    y = margin;

                    // Redraw table header
                    gfx.DrawRectangle(darkGrayBrush, margin, y, pageWidth, 20);
                    gfx.DrawRectangle(blackPen, margin, y, pageWidth, 20);

                    x = margin;
                    for (int i = 0; i < headers.Length; i++)
                    {
                        gfx.DrawRectangle(blackPen, x, y, widths[i], 20);
                        gfx.DrawString(headers[i], headerFont, XBrushes.Black,
                            new XRect(x + 2, y + 3, widths[i] - 4, 14),
                            i == 2 ? XStringFormats.TopLeft : XStringFormats.Center);
                        x += widths[i];
                    }
                    y += 20;
                }
            }

            // ===== SUMMARY STATISTICS =====
            //y += 20;

            //gfx.DrawRectangle(lightGrayBrush, margin, y, pageWidth, 70);
            //gfx.DrawRectangle(blackPen, margin, y, pageWidth, 70);

            //gfx.DrawString("SUMMARY STATISTICS", headerFont, XBrushes.Black,
            //    new XRect(margin + 10, y + 6, pageWidth - 20, 14), XStringFormats.TopLeft);

            //// Calculate statistics
            //int totalRecords = reportData.Count();
            //int totalEmployees = reportData.Select(m => m.EmployeeCode).Distinct().Count();
            //int presentDays = reportData.Count(m => m.Status == "Present");
            //int absentDays = reportData.Count(m => m.Status == "Absent");
            //int halfDays = reportData.Count(m => m.Status == "Half Day");
            //int lateDays = reportData.Count(m => !string.IsNullOrEmpty(m.LateBy) && m.LateBy != "0" && m.LateBy != "-");

            //double avgWorkHours = 0;
            //var workingRecords = reportData.Where(m => m.WorkingMinutes > 0);
            //if (workingRecords.Any())
            //{
            //    avgWorkHours = workingRecords.Average(m => m.WorkingMinutes / 60.0);
            //}

            //// First Row
            //gfx.DrawString("Total Records:", normalFont, XBrushes.Black,
            //    new XRect(margin + 15, y + 25, 80, 12), XStringFormats.TopLeft);
            //gfx.DrawString(totalRecords.ToString(), boldFont, XBrushes.Black,  // ← FIXED: boldFont works now
            //    new XRect(margin + 100, y + 25, 50, 12), XStringFormats.TopLeft);

            //gfx.DrawString("Total Employees:", normalFont, XBrushes.Black,
            //    new XRect(margin + 180, y + 25, 90, 12), XStringFormats.TopLeft);
            //gfx.DrawString(totalEmployees.ToString(), boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 275, y + 25, 50, 12), XStringFormats.TopLeft);

            //gfx.DrawString("Present Days:", normalFont, XBrushes.Black,
            //    new XRect(margin + 360, y + 25, 80, 12), XStringFormats.TopLeft);
            //gfx.DrawString(presentDays.ToString(), boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 445, y + 25, 50, 12), XStringFormats.TopLeft);

            //// Second Row
            //gfx.DrawString("Absent Days:", normalFont, XBrushes.Black,
            //    new XRect(margin + 15, y + 40, 80, 12), XStringFormats.TopLeft);
            //gfx.DrawString(absentDays.ToString(), boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 100, y + 40, 50, 12), XStringFormats.TopLeft);

            //gfx.DrawString("Half Days:", normalFont, XBrushes.Black,
            //    new XRect(margin + 180, y + 40, 70, 12), XStringFormats.TopLeft);
            //gfx.DrawString(halfDays.ToString(), boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 255, y + 40, 50, 12), XStringFormats.TopLeft);

            //gfx.DrawString("Late Days:", normalFont, XBrushes.Black,
            //    new XRect(margin + 360, y + 40, 70, 12), XStringFormats.TopLeft);
            //gfx.DrawString(lateDays.ToString(), boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 435, y + 40, 50, 12), XStringFormats.TopLeft);

            //// Third Row
            //gfx.DrawString("Avg Work Hours:", normalFont, XBrushes.Black,
            //    new XRect(margin + 15, y + 55, 95, 12), XStringFormats.TopLeft);
            //gfx.DrawString($"{avgWorkHours:0.00} hrs", boldFont, XBrushes.Black,  // ← FIXED
            //    new XRect(margin + 115, y + 55, 80, 12), XStringFormats.TopLeft);

            //y += 85;

            // ===== FOOTER =====
            gfx.DrawLine(blackPen, margin, page.Height - 25, page.Width - margin, page.Height - 25);

            gfx.DrawString($"Page {document.Pages.Count}", smallFont, XBrushes.Black,
                new XRect(margin, page.Height - 18, 100, 12), XStringFormats.TopLeft);

            string userName = HttpContext.Session.GetString("UserName") ?? "Admin";
            gfx.DrawString($"Generated by: {userName} on {DateTime.Now:dd-MMM-yyyy}", smallFont, XBrushes.Black,
                new XRect(margin + (pageWidth / 3), page.Height - 18, 200, 12), XStringFormats.Center);

            gfx.DrawString("Confidential - Internal Use Only", smallFont, XBrushes.Black,
                new XRect(page.Width - margin - 180, page.Height - 18, 180, 12), XStringFormats.TopRight);

            using var stream = new MemoryStream();
            document.Save(stream, false);

            return File(
                stream.ToArray(),
                "application/pdf",
                $"Attendance_Report_{DateTime.Now:yyyyMMddHHmmss}.pdf");
        }

        // Helper method
        private string FormatMinutes(string? minutesValue)
        {
            if (string.IsNullOrEmpty(minutesValue) || minutesValue == "-" || minutesValue == "0")
                return "-";

            if (int.TryParse(minutesValue, out int minutes))
            {
                if (minutes <= 0)
                    return "-";

                int hours = minutes / 60;
                int mins = minutes % 60;

                if (hours > 0)
                    return $"{hours}h {mins}m";
                else
                    return $"{mins}m";
            }

            return minutesValue;
        }
    }
}