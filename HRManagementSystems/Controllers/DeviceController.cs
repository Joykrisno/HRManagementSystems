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

        public async Task<IActionResult> Sync()
        {
            int count = await _deviceService.SyncAttendanceAsync();
            return Content("Attendance synced successfully");
        }
    }
}
