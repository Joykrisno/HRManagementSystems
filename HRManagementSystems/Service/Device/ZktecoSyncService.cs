using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Service.Device
{
    public class ZktecoSyncService : IDeviceService
    {
        private readonly DatabaseConnection _context;

        public ZktecoSyncService(DatabaseConnection context)
        {
            _context = context;
        }

    
        public async Task<List<DeviceAttendanceDto>> GetAttendanceFromDeviceAsync()
        {
            var attendanceList = new List<DeviceAttendanceDto>();

            // এখানে ZKTeco SDK ব্যবহার করো
            // উদাহরণ: deviceIP, devicePort দিয়ে connect
            string deviceIP = "192.168.1.201"; // Example IP
            int devicePort = 4370;

            // Pseudo-code (SDK code dependent)
            /*
            CZKEM device = new CZKEM();
            bool isConnected = device.Connect_Net(deviceIP, devicePort);
            if(isConnected)
            {
                var logs = device.GetAllLogData(); // SDK এর method
                foreach(var log in logs)
                {
                    attendanceList.Add(new DeviceAttendanceDto
                    {
                        EmployeeCode = log.UserID,
                        PunchTime = log.DateTime,
                        PunchType = log.PunchType,
                        DeviceId = log.DeviceId
                    });
                }
                device.Disconnect();
            }
            */

            return attendanceList;
        }

  
        public async Task<int> SyncAttendanceToDatabaseAsync()
        {
            var dataFromDevice = await GetAttendanceFromDeviceAsync();
            int insertedCount = 0;

            foreach (var item in dataFromDevice)
            {
                // Check duplicate
                bool exists = await _context.Attendances
                    .AnyAsync(a => a.EmployeeCode == item.EmployeeCode && a.PunchTime == item.PunchTime);

                if (!exists)
                {
                    var employee = await _context.Employees
                        .FirstOrDefaultAsync(e => e.EmployeeCode == item.EmployeeCode);

                    if (employee != null)
                    {
                        var attendance = new Attendances
                        {
                            EmployeeId = employee.EmployeeId,
                            EmployeeCode = item.EmployeeCode,
                            PunchTime = item.PunchTime,
                            PunchType = item.PunchType,
                            DeviceId = item.DeviceId,
                            CreatedDate = DateTime.Now
                        };

                        _context.Attendances.Add(attendance);
                        insertedCount++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return insertedCount;
        }
    }
}
