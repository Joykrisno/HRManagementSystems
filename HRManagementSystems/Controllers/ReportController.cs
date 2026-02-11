using HRManagementSystems.Models.ViewModels;
using HRManagementSystems.Service.Report;
using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystems.Controllers
{
    public class ReportController : Controller
    {
        private readonly IReport _reportService;

        public ReportController(IReport reportService)
        {
            _reportService = reportService;
        }
        public IActionResult Index()
        {
            return View();
        }



        // ================= ATTENDANCE REPORT PAGE =================
        [HttpGet]
        public IActionResult AttendanceReport()
        {
            var model = new AttendanceReportViewModel
            {
                FromDate = DateTime.Today.AddDays(-7),
                ToDate = DateTime.Today
            };
            return View(model);
        }

        // ================= GENERATE REPORT =================
        // ================= GENERATE REPORT =================
        [HttpPost]
        public async Task<IActionResult> AttendanceReport(AttendanceReportFilter filter)
        {
            var report = await _reportService.GenerateAttendanceReportAsync(
                filter.FromDate,
                filter.ToDate,
                filter.ShiftId,
                filter.Department
            );

            // Filter information ViewBag-এ সংরক্ষণ
            ViewBag.Filter = filter;
            return View(report);
        }

        // ================= PDF EXPORT =================
        [HttpPost]
        public async Task<IActionResult> ExportAttendancePDF(AttendanceReportFilter filter)
        {
            try
            {
                var report = await _reportService.GenerateAttendanceReportAsync(
                    filter.FromDate,
                    filter.ToDate,
                    filter.ShiftId,
                    filter.Department
                );

                // Check if report has data
                if (report.ReportItems == null || !report.ReportItems.Any())
                {
                    TempData["ErrorMessage"] = "No data found for the selected criteria. Cannot generate PDF.";
                    return RedirectToAction("AttendanceReport", new
                    {
                        fromDate = filter.FromDate.ToString("yyyy-MM-dd"),
                        toDate = filter.ToDate.ToString("yyyy-MM-dd"),
                        shiftId = filter.ShiftId,
                        department = filter.Department
                    });
                }

                var pdfBytes = await _reportService.GenerateAttendancePDFReportAsync(report);

                return File(pdfBytes, "application/pdf",
                    $"AttendanceReport_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            }
            catch (Exception ex)
            {
               // _logger.LogError(ex, "Error generating PDF");
                TempData["ErrorMessage"] = $"Error generating PDF: {ex.Message}";
                return RedirectToAction("AttendanceReport");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportAttendanceExcel(AttendanceReportFilter filter)
        {
            try
            {
                var report = await _reportService.GenerateAttendanceReportAsync(
                    filter.FromDate,
                    filter.ToDate,
                    filter.ShiftId,
                    filter.Department
                );

                // Check if report has data
                if (report.ReportItems == null || !report.ReportItems.Any())
                {
                    TempData["ErrorMessage"] = "No data found for the selected criteria. Cannot generate Excel.";
                    return RedirectToAction("AttendanceReport", new
                    {
                        fromDate = filter.FromDate.ToString("yyyy-MM-dd"),
                        toDate = filter.ToDate.ToString("yyyy-MM-dd"),
                        shiftId = filter.ShiftId,
                        department = filter.Department
                    });
                }

                var excelBytes = await _reportService.ExportAttendanceToExcelAsync(report);

                return File(
                    excelBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"AttendanceReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
                );
            }
            catch (Exception ex)
            {
              //  _logger.LogError(ex, "Error generating Excel");
                TempData["ErrorMessage"] = $"Error generating Excel: {ex.Message}";
                return RedirectToAction("AttendanceReport");
            }
        }

        // ================= EXCEL EXPORT =================
    }
}
