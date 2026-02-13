using HRManagementSystems.Models;
using HRManagementSystems.Service.Attendance;
using Microsoft.AspNetCore.Mvc;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly ILogger<AttendanceController> _logger;

        public AttendanceController(
            IAttendanceService attendanceService,
            ILogger<AttendanceController> logger)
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
        public async Task<IActionResult> GenerateReport(
            string? employeeCode,
            DateTime? fromDate,
            DateTime? toDate,
            string format,
            string? companyName = "Your Company Name",
            string? companyPhone = "Phone: 01XXXXXXXXX")
        {
            if (format != "pdf")
                return BadRequest();

            var reportData = await _attendanceService
                .GetAttendanceReportAsync(employeeCode, fromDate, toDate);

            if (reportData == null || !reportData.Any())
                return BadRequest("No data found");

            using var document = new PdfDocument();
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);

            var titleFont = new XFont("Arial", 14, XFontStyle.Bold);
            var headerFont = new XFont("Arial", 9, XFontStyle.Bold);
            var textFont = new XFont("Arial", 9, XFontStyle.Regular);

            double marginX = 30;
            double y = 30;

            void DrawHeader()
            {
                // Company Name
                gfx.DrawString(
                    companyName ?? "",
                    titleFont,
                    XBrushes.Black,
                    new XRect(0, y, page.Width, 20),
                    XStringFormats.TopCenter);

                y += 20;

                // Phone
                gfx.DrawString(
                    companyPhone ?? "",
                    textFont,
                    XBrushes.Black,
                    new XRect(0, y, page.Width, 15),
                    XStringFormats.TopCenter);

                y += 25;

                // Report Title
                gfx.DrawString(
                    "Attendance Report",
                    headerFont,
                    XBrushes.Black,
                    new XRect(0, y, page.Width, 20),
                    XStringFormats.TopCenter);

                y += 30;

                // Table Header
                string[] headers =
                {
            "Date","Emp Code","Name","In","Out","Hours","Status","Late","Early"
        };

                double[] widths = { 70, 60, 100, 45, 45, 45, 55, 40, 40 };
                double x = marginX;

                for (int i = 0; i < headers.Length; i++)
                {
                    gfx.DrawString(
                        headers[i],
                        headerFont,
                        XBrushes.Black,
                        new XRect(x, y, widths[i], 20),
                        XStringFormats.TopLeft);

                    x += widths[i];
                }

                y += 22;
            }

            // First page header
            DrawHeader();

            // ===== Table Rows =====
            foreach (var item in reportData)
            {
                double x = marginX;

                string[] row =
                {
            item.Date.ToString("dd-MMM-yyyy"),
            item.EmployeeCode ?? "",
            item.EmployeeName ?? "",
            item.InTime?.ToString("hh:mm tt") ?? "-",
            item.OutTime?.ToString("hh:mm tt") ?? "-",
            (item.WorkingMinutes / 60.0).ToString("0.00"),
            item.Status ?? "",
            item.LateBy ?? "",
            item.EarlyBy ?? ""
        };

                double[] widths = { 70, 60, 100, 45, 45, 45, 55, 40, 40 };

                for (int i = 0; i < row.Length; i++)
                {
                    gfx.DrawString(
                        row[i],
                        textFont,
                        XBrushes.Black,
                        new XRect(x, y, widths[i], 20),
                        XStringFormats.TopLeft);

                    x += widths[i];
                }

                y += 20;

                // Page break
                if (y > page.Height - 50)
                {
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    y = 30;
                    DrawHeader();
                }
            }

            using var stream = new MemoryStream();
            document.Save(stream, false);

            return File(
                stream.ToArray(),
                "application/pdf",
                $"Attendance_Report_{DateTime.Now:yyyyMMddHHmmss}.pdf");
        }


    }
}