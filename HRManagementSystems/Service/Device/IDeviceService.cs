namespace HRManagementSystems.Service.Device
{
    public interface IDeviceService
    {
        // Task<int> SyncAttendanceAsync(string deviceIp, int port, int deviceId);
        Task<int> SyncAttendanceAsync();
    }

    public class DeviceAttendanceDto
    {
        public string EmployeeCode { get; set; }
        public DateTime PunchTime { get; set; }
        public string PunchType { get; set; } // IN / OUT
        public int DeviceId { get; set; }
    }
}
