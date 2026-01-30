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
        private const int DeviceId = 1;

        public ZktecoSyncService(DatabaseConnection context)
        {
            _context = context;
        }

        public async Task<int> SyncAttendanceAsync()
        {
            int savedCount = 0;

            try
            {
                // 1️⃣ Connect device
                bool connected = _device.Connect_Net(DeviceIp, DevicePort);
                if (!connected)
                    throw new Exception("Device connection failed");

                _device.RegEvent(DeviceId, 65535);

                // 🔥 2️⃣ VERY IMPORTANT (without this old logs will come)
                _device.ReadAllGLogData(DeviceId);

                // SDK variables
                string userId;
                int verifyMode, inOutMode;
                int year, month, day, hour, minute, second;
                int workCode = 0;

                // 3️⃣ Last synced punch time from DB
                DateTime lastSyncedTime = await _context.Attendances
                    .Where(a => a.DeviceId == DeviceId)
                    .Select(a => (DateTime?)a.PunchTime)
                    .MaxAsync() ?? DateTime.MinValue;

                // 4️⃣ Read logs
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
                        continue;
                    }

                    // ⛔ Skip old logs
                    if (punchTime <= lastSyncedTime)
                        continue;

                    // 5️⃣ Find employee
                    var employee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.EmployeeCode == userId);

                    if (employee == null)
                        continue;

                    // 6️⃣ Duplicate protection
                    bool exists = await _context.Attendances.AnyAsync(a =>
                        a.EmployeeCode == userId &&
                        a.PunchTime == punchTime &&
                        a.DeviceId == DeviceId
                    );

                    if (exists)
                        continue;

                    // 7️⃣ Punch type from device
                    string punchType = inOutMode == 0 ? "IN" : "OUT";

                    // 8️⃣ Insert attendance
                    _context.Attendances.Add(new Attendances
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeCode = userId,
                        PunchTime = punchTime,
                        PunchType = punchType,
                        DeviceId = DeviceId,
                        VerifyMode = verifyMode,
                        WorkCode = workCode,
                        Remarks = "Office punch from main device",
                        CreatedDate = DateTime.Now,
                        Status = "Present",
                        IsSynced = true
                    });

                    savedCount++;
                }

                // 9️⃣ Save DB
                if (savedCount > 0)
                    await _context.SaveChangesAsync();

                // 🔥 10️⃣ Clear device logs AFTER successful save
                _device.ClearGLog(DeviceId);

                // 11️⃣ Disconnect
                _device.Disconnect();

                return savedCount;
            }
            catch
            {
                try { _device.Disconnect(); } catch { }
                throw;
            }
        }



    }
}
