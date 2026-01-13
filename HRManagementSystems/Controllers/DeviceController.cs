using HRManagementSystems.Service.Device;
using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystems.Controllers
{
    public class DeviceController : Controller
    {
        private readonly IDeviceService _deviceService;

        public DeviceController(IDeviceService deviceService)
        {
            _deviceService = deviceService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Sync()
        {
            try
            {
                int synced = await _deviceService.SyncAttendanceToDatabaseAsync();
                TempData["Success"] = $"{synced} attendance records synced successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Sync failed: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
