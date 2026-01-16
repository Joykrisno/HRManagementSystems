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
                // Connect to device
                bool connected = _device.Connect_Net(DeviceIp, DevicePort);
                if (!connected)
                    throw new Exception("❌ Device connection failed");

                // Register all events
                _device.RegEvent(DeviceId, 65535);

                // SDK variables
                string userId;
                int verifyMode, inOutMode;
                int year, month, day, hour, minute, second;
                int workCode = 0; // ref parameter

                // Loop through device logs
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

                    // Normalize milliseconds to 0
                    punchTime = punchTime.AddMilliseconds(0);

                    // Get employee
                    var employee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.EmployeeCode == userId);
                    if (employee == null)
                        continue;

                    // Check last punch for this employee
                    var lastPunch = await _context.Attendances
                        .Where(a => a.EmployeeId == employee.EmployeeId)
                        .OrderByDescending(a => a.PunchTime)
                        .FirstOrDefaultAsync();

                    string punchType;

                    if (lastPunch != null)
                    {
                        // Ignore if within 10 minutes
                        var diffMinutes = (punchTime - lastPunch.PunchTime).TotalMinutes;
                        if (diffMinutes < 10)
                            continue;

                        // Determine punch type based on last punch
                        punchType = lastPunch.PunchType == "IN" ? "OUT" : "IN";
                    }
                    else
                    {
                        // First punch for the day = IN
                        punchType = "IN";
                    }

                    // Add attendance record
                    _context.Attendances.Add(new Attendances
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeCode = userId,
                        PunchTime = punchTime,
                        PunchType = punchType,
                        DeviceId = DeviceId,
                        Remarks = "Office punch from main device",
                        CreatedDate = DateTime.Now
                    });

                    savedCount++;
                }

                // Save all new records
                await _context.SaveChangesAsync();

                // Disconnect device
                _device.Disconnect();

                return savedCount;
            }
            catch (Exception ex)
            {
                try { _device.Disconnect(); } catch { }
                throw new Exception("Error syncing attendance: " + ex.Message);
            }
        }

        //public async Task<int> SyncAttendanceAsync()
        //{
        //    int savedCount = 0;

        //    try
        //    {
        //        // Connect to device
        //        bool connected = _device.Connect_Net(DeviceIp, DevicePort);
        //        if (!connected)
        //            throw new Exception("❌ Device connection failed");

        //        // Register all events
        //        _device.RegEvent(DeviceId, 65535);

        //        // SDK variables
        //        string userId;
        //        int verifyMode, inOutMode;
        //        int year, month, day, hour, minute, second;
        //        int workCode = 0; // ref parameter

        //        // Loop through device logs
        //        while (_device.SSR_GetGeneralLogData(
        //            DeviceId,
        //            out userId,
        //            out verifyMode,
        //            out inOutMode,
        //            out year,
        //            out month,
        //            out day,
        //            out hour,
        //            out minute,
        //            out second,
        //            ref workCode))
        //        {
        //            DateTime punchTime;
        //            try
        //            {
        //                punchTime = new DateTime(year, month, day, hour, minute, second);
        //            }
        //            catch
        //            {
        //                continue; // skip invalid datetime
        //            }

        //            // Normalize milliseconds to 0 to avoid duplicates
        //            punchTime = punchTime.AddMilliseconds(0);

        //            // Check if punch already exists (same second)
        //            bool exists = await _context.Attendances.AnyAsync(a =>
        //                a.EmployeeCode == userId &&
        //                a.PunchTime.Year == punchTime.Year &&
        //                a.PunchTime.Month == punchTime.Month &&
        //                a.PunchTime.Day == punchTime.Day &&
        //                a.PunchTime.Hour == punchTime.Hour &&
        //                a.PunchTime.Minute == punchTime.Minute &&
        //                a.PunchTime.Second == punchTime.Second);

        //            if (exists)
        //                continue;

        //            // Get employee
        //            var employee = await _context.Employees
        //                .FirstOrDefaultAsync(e => e.EmployeeCode == userId);
        //            if (employee == null)
        //                continue;

        //            // Add attendance record
        //            _context.Attendances.Add(new Attendances
        //            {
        //                EmployeeId = employee.EmployeeId,
        //                EmployeeCode = userId,
        //                PunchTime = punchTime,
        //                PunchType = inOutMode == 0 ? "IN" : "OUT",
        //                DeviceId = DeviceId,
        //                Remarks = "Office punch in from main device",
        //                CreatedDate = DateTime.Now
        //            });

        //            savedCount++;
        //        }

        //        // Save to DB
        //        await _context.SaveChangesAsync();

        //        // Disconnect device
        //        _device.Disconnect();

        //        return savedCount;
        //    }
        //    catch (Exception ex)
        //    {
        //        try { _device.Disconnect(); } catch { }
        //        throw new Exception("Error syncing attendance: " + ex.Message);
        //    }
        //}
    }
}
