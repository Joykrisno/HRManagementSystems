using HRManagementSystems.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.LeaveApply
{
    public interface ILeaveApply
    {
        Task<List<LeaveType>> GetLeaveTypesAsync();
        Task<bool> AddLeaveTypeAsync(LeaveType leaveType);
        Task<bool> AddOrUpdateLeaveBalanceAsync(LeaveBalance leaveBalance);
        Task<List<LeaveBalance>> GetAllLeaveBalancesAsync(int year);
        Task<List<Employee>> GetAllEmployeesAsync();
        Task<List<LeaveBalance>> GetLeaveBalancesAsync(int employeeId);
        Task<List<Models.LeaveApply>> GetAllLeavesAsync();
        Task<List<Models.LeaveApply>> GetEmployeeLeavesAsync(int employeeId);
        Task<Models.LeaveApply> GetLeaveByIdAsync(int leaveId);
        Task<bool> ApplyLeaveAsync(Models.LeaveApply leaveApplication);
        Task<bool> UpdateLeaveAsync(Models.LeaveApply leaveApplication);
        Task<bool> DeleteLeaveAsync(int leaveId);
        Task<bool> ApproveLeaveAsync(int leaveId, int approvedByUserId);
        Task<bool> RejectLeaveAsync(int leaveId, int approvedByUserId);
    }
}