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

        public ZktecoSyncService(
            DatabaseConnection context,
            AttendanceService attendanceService)
        {
            _context = context;
            _attendanceService = attendanceService;
        }

        public async Task<int> SyncAttendanceAsync()
        {
            int savedCount = 0;

            try
            {
                // 1️⃣ Connect to device
                if (!_device.Connect_Net(DeviceIp, DevicePort))
                    throw new Exception("Unable to connect to ZKTeco device");

                _device.RegEvent(DeviceId, 65535);
                _device.ReadAllGLogData(DeviceId);

                // 2️⃣ Get last synced punch time
                DateTime lastSyncedTime = await _context.Attendances
                        .Where(a => a.DeviceId == DeviceId)
                        .Select(a => (DateTime?)a.PunchTime)
                        .MaxAsync()
                    ?? DateTime.MinValue;

                string userId;
                int verifyMode, inOutMode;
                int year, month, day, hour, minute, second;
                int workCode = 0;

                // 3️⃣ Read punch logs from device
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

                    // Skip old punches
                    if (punchTime <= lastSyncedTime)
                        continue;

                    var employee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.EmployeeCode == userId);
                    if (employee == null)
                        continue;

                    // 4️⃣ Get last punch of the same day
                    var lastPunch = await _context.Attendances
                        .Where(a => a.EmployeeId == employee.EmployeeId &&
                                    a.PunchTime.Date == punchTime.Date)
                        .OrderByDescending(a => a.PunchTime)
                        .FirstOrDefaultAsync();

                    // 5️⃣ Ignore punches within 10 minutes
                    if (lastPunch != null &&
                        (punchTime - lastPunch.PunchTime).TotalMinutes < 10)
                        continue;

                    // 6️⃣ Determine punch type
                    string punchType = lastPunch == null ? "IN" : lastPunch.PunchType == "IN" ? "OUT" : "IN";

                    // 🔹 7️⃣ Update existing OUT punch if duplicate
                    if (punchType == "OUT" && lastPunch != null && lastPunch.PunchType == "OUT")
                    {
                        lastPunch.PunchTime = punchTime;
                        lastPunch.VerifyMode = verifyMode;
                        lastPunch.WorkCode = workCode;
                        lastPunch.Remarks = "Updated OUT punch from device";

                        _context.Attendances.Update(lastPunch);

                        // ✅ 8️⃣ Update DailyAttendance (calculate OutTime, WorkingHours, Late, Early)
                        await _attendanceService.UpdateDailyAttendanceAsync(
                            employee.EmployeeId,
                            userId,
                            punchTime,
                            "OUT");
                    }
                    else
                    {
                        // 🔹 9️⃣ Insert new attendance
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

                        // ✅ 10️⃣ Update DailyAttendance (InTime, OutTime, Late, WorkingHours)
                        await _attendanceService.UpdateDailyAttendanceAsync(
                            employee.EmployeeId,
                            userId,
                            punchTime,
                            punchType);
                    }

                    savedCount++;
                }

                // 11️⃣ Save all Attendances
                if (savedCount > 0)
                    await _context.SaveChangesAsync();

                // 12️⃣ Disconnect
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
