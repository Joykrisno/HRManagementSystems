namespace HRManagementSystems.Service.Device
{
    public interface IDeviceService
    {
        // Device থেকে data fetch করবে
        Task<List<DeviceAttendanceDto>> GetAttendanceFromDeviceAsync();

        // Fetch করা data DB তে insert করবে
        Task<int> SyncAttendanceToDatabaseAsync();
    }

    public class DeviceAttendanceDto
    {
        public string EmployeeCode { get; set; }
        public DateTime PunchTime { get; set; }
        public string PunchType { get; set; } // IN / OUT
        public int DeviceId { get; set; }
    }
}
