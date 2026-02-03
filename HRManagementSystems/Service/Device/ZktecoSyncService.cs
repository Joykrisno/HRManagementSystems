using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using HRManagementSystems.Service.Attendance;
using Microsoft.EntityFrameworkCore;
using zkemkeeper;

namespace HRManagementSystems.Service.Device
{
    public class ZktecoSyncService : IDeviceService
    {
        private readonly DatabaseConnection _context;
        private readonly AttendanceService _attendanceService;
        private readonly CZKEM _device = new CZKEM();

        private const string DeviceIp = "192.168.0.201";
        private const int DevicePort = 4370;
        private const int DeviceId = 1;

        public ZktecoSyncService(DatabaseConnection context, AttendanceService attendanceService)
        {
            _context = context;
            _attendanceService = attendanceService;
        }

        public async Task<int> SyncAttendanceAsync()
        {
            int savedCount = 0;

            try
            {
                // 1️⃣ Connect device
                if (!_device.Connect_Net(DeviceIp, DevicePort))
                    throw new Exception("Device connection failed");

                _device.RegEvent(DeviceId, 65535);
                _device.ReadAllGLogData(DeviceId);

                string userId;
                int verifyMode, inOutMode;
                int year, month, day, hour, minute, second;
                int workCode = 0;

                // 2️⃣ Last synced punch time
                DateTime lastSyncedTime = await _context.Attendances
                    .Where(a => a.DeviceId == DeviceId)
                    .Select(a => (DateTime?)a.PunchTime)
                    .MaxAsync() ?? DateTime.MinValue;

                // 3️⃣ Read logs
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

                    // Skip old logs
                    if (punchTime <= lastSyncedTime)
                        continue;

                    var employee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.EmployeeCode == userId);

                    if (employee == null)
                        continue;

                    // 🔹 Duplicate check: last punch for the same employee on the same day
                    var lastPunch = await _context.Attendances
                        .Where(a => a.EmployeeId == employee.EmployeeId && a.PunchTime.Date == punchTime.Date)
                        .OrderByDescending(a => a.PunchTime)
                        .FirstOrDefaultAsync();

                    // 10-minute rule
                    if (lastPunch != null && (punchTime - lastPunch.PunchTime).TotalMinutes < 10)
                        continue;

                    string punchType;

                    if (lastPunch == null)
                    {
                        punchType = "IN"; // first punch of the day
                    }
                    else if (lastPunch.PunchType == "IN")
                    {
                        punchType = "OUT"; // toggle
                    }
                    else
                    {
                        punchType = "IN"; // toggle
                    }

                    // 🔹 If OUT punch and last OUT exists same day, update instead of insert
                    if (punchType == "OUT" && lastPunch != null && lastPunch.PunchType == "OUT")
                    {
                        lastPunch.PunchTime = punchTime;
                        lastPunch.VerifyMode = verifyMode;
                        lastPunch.WorkCode = workCode;
                        lastPunch.Remarks = "Updated OUT punch from device";
                        _context.Attendances.Update(lastPunch);
                    }
                    else
                    {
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
                    }

                    savedCount++;
                }

                if (savedCount > 0)
                    await _context.SaveChangesAsync();

                _device.ClearGLog(DeviceId);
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
