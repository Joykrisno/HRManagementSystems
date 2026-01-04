using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.LeaveApply
{
    public class LeaveApply :ILeaveApply
    {
        private readonly DatabaseConnection _context;

        public LeaveApply(DatabaseConnection context)
        {
            _context = context;
        }

        public async Task<List<LeaveType>> GetLeaveTypesAsync()
        {
            return await _context.LeaveTypes
                .Where(l => l.IsActive)
                .ToListAsync();
        }

        public async Task<List<LeaveBalance>> GetLeaveBalancesAsync(int employeeId)
        {
            return await _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .Where(lb => lb.EmployeeId == employeeId)
                .ToListAsync();
        }


        public async Task<bool> ApplyLeaveAsync(Models.LeaveApply leaveApplication)
        {
            _context.LeaveApplications.Add(leaveApplication);
            var result = await _context.SaveChangesAsync();
            return result > 0;
        }

    }
}
