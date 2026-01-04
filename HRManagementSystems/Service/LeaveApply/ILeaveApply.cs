using HRManagementSystems.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.LeaveApply
{
    public interface ILeaveApply
    {
        Task<List<LeaveType>> GetLeaveTypesAsync();

        Task<List<LeaveBalance>> GetLeaveBalancesAsync(int employeeId);

        Task<bool> ApplyLeaveAsync(Models.LeaveApply leaveApplication);

    }
}
