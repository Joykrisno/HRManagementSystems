using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;
using zkemkeeper;

namespace HRManagementSystems.Service.Device
{
    public class ZktecoSyncService : IDeviceService
    {
        private readonly DatabaseConnection _context;
        private readonly CZKEM _device = new CZKEM();

        private const string DeviceIp = "192.168.0.201";
        private const int DevicePort = 4370;
        private const int DeviceId = 1; // your machine number in the SDK

        public ZktecoSyncService(DatabaseConnection context)
        {
            _context = context;
        }

        public async Task<int> SyncAttendanceAsync()
        {
            int savedCount = 0;

            try
            {
                // Connect Device
                bool connected = _device.Connect_Net(DeviceIp, DevicePort);
                if (!connected) throw new Exception("❌ Device connection failed");

                // Register all events
                _device.RegEvent(DeviceId, 65535);

                // Variables for SDK
                string userId;
                int verifyMode, inOutMode;
                int year, month, day, hour, minute, second;
                int workCode = 0; // must initialize since it's passed as ref

                // Read logs
                while (_device.SSR_GetGeneralLogData(
                    DeviceId,
                    out userId,
                    out verifyMode,
                    out inOutMode,
                    out year,
                    out month,
                    out day,
                    out hour,
                    out minute,
                    out second,
                    ref workCode))
                {
                    DateTime punchTime;
                    try
                    {
                        punchTime = new DateTime(year, month, day, hour, minute, second);
                    }
                    catch
                    {
                        continue; // skip invalid datetime
                    }

                    // Skip if already in DB
                    bool exists = await _context.Attendances.AnyAsync(a =>
                        a.EmployeeCode == userId && a.PunchTime == punchTime);

                    if (exists) continue;

                    // Get employee
                    var employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeCode == userId);
                    if (employee == null) continue;

                    // Add attendance record
                    _context.Attendances.Add(new Attendances
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeCode = userId,
                        PunchTime = punchTime,
                        PunchType = inOutMode == 0 ? "IN" : "OUT",
                        DeviceId = DeviceId,
                        CreatedDate = DateTime.Now
                    });

                    savedCount++;
                }

                // Save all new records to DB
                await _context.SaveChangesAsync();

                // Disconnect device
                _device.Disconnect();

                return savedCount;
            }
            catch (Exception ex)
            {
                _device.Disconnect();
                throw new Exception("Error syncing attendance: " + ex.Message);
            }
        }
    }
}
