using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HRManagementSystems.Service.LeaveApply
{
    public class LeaveApplyService : ILeaveApply
    {
        private readonly DatabaseConnection _context;

        public LeaveApplyService(DatabaseConnection context)
        {
            _context = context;
        }

        public async Task<List<LeaveType>> GetLeaveTypesAsync()
        {
            try
            {
                // Simple query
                return await _context.LeaveTypes
                    .Where(l => l.IsActive)
                    .OrderBy(l => l.LeaveName)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                // Log error
                Console.WriteLine($"Error getting leave types: {ex.Message}");

                // Return empty list instead of throwing
                return new List<LeaveType>();
            }
        }

        public async Task<List<LeaveBalance>> GetLeaveBalancesAsync(int employeeId)
        {
            try
            {
                var currentYear = DateTime.Now.Year;
                return await _context.LeaveBalances
                    .Where(lb => lb.EmployeeId == employeeId && lb.LeaveYear == currentYear)
                    .ToListAsync();
            }
            catch (Exception)
            {
                return new List<LeaveBalance>();
            }
        }

        public async Task<List<Models.LeaveApply>> GetAllLeavesAsync()
        {
            try
            {
                return await _context.LeaveApplications
                    .Include(l => l.Employee)
                    .Include(l => l.LeaveType)
                    .OrderByDescending(l => l.AppliedDate)
                    .ToListAsync();
            }
            catch (Exception)
            {
                return new List<Models.LeaveApply>();
            }
        }

        public async Task<List<Models.LeaveApply>> GetEmployeeLeavesAsync(int employeeId)
        {
            try
            {
                return await _context.LeaveApplications
                    .Include(l => l.LeaveType)
                    .Where(l => l.EmployeeId == employeeId)
                    .OrderByDescending(l => l.AppliedDate)
                    .ToListAsync();
            }
            catch (Exception)
            {
                return new List<Models.LeaveApply>();
            }
        }

        public async Task<Models.LeaveApply> GetLeaveByIdAsync(int leaveId)
        {
            try
            {
                return await _context.LeaveApplications
                    .Include(l => l.LeaveType)
                    .FirstOrDefaultAsync(l => l.LeaveId == leaveId);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<bool> ApplyLeaveAsync(Models.LeaveApply leaveApplication)
        {
            try
            {
                // Simple validation
                if (leaveApplication.FromDate > leaveApplication.ToDate)
                    return false;

                if (leaveApplication.TotalDays <= 0)
                    return false;

                // Set default values
                leaveApplication.Status = "Pending";
                leaveApplication.AppliedDate = DateTime.Now;

                // Save to database
                _context.LeaveApplications.Add(leaveApplication);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> UpdateLeaveAsync(Models.LeaveApply leaveApplication)
        {
            try
            {
                // Only allow update if pending
                var existing = await _context.LeaveApplications
                    .FirstOrDefaultAsync(l => l.LeaveId == leaveApplication.LeaveId);

                if (existing == null || existing.Status != "Pending")
                    return false;

                // Update fields
                existing.LeaveTypeId = leaveApplication.LeaveTypeId;
                existing.FromDate = leaveApplication.FromDate;
                existing.ToDate = leaveApplication.ToDate;
                existing.TotalDays = leaveApplication.TotalDays;
                existing.Reason = leaveApplication.Reason;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> DeleteLeaveAsync(int leaveId)
        {
            try
            {
                var leave = await _context.LeaveApplications.FindAsync(leaveId);

                if (leave == null || leave.Status != "Pending")
                    return false;

                _context.LeaveApplications.Remove(leave);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> ApproveLeaveAsync(int leaveId, int approvedByUserId)
        {
            try
            {
                var leave = await _context.LeaveApplications.FindAsync(leaveId);

                if (leave == null) return false;

                // Update status
                leave.Status = "Approved";
                leave.ApprovedBy = approvedByUserId;
                leave.ApprovedDate = DateTime.Now;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> RejectLeaveAsync(int leaveId, int approvedByUserId)
        {
            try
            {
                var leave = await _context.LeaveApplications.FindAsync(leaveId);

                if (leave == null) return false;

                // Update status
                leave.Status = "Rejected";
                leave.ApprovedBy = approvedByUserId;
                leave.ApprovedDate = DateTime.Now;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> AddLeaveTypeAsync(LeaveType leaveType)
        {
            try
            {
                _context.LeaveTypes.Add(leaveType);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Get all active employees
        public async Task<List<Employee>> GetAllEmployeesAsync()
        {
            try
            {
                return await _context.Employees
                    .Where(e => e.IsActive)
                    .OrderBy(e => e.FullName)
                    .ToListAsync();
            }
            catch (Exception)
            {
                return new List<Employee>();
            }
        }

        // Get all leave balances for a given year
        public async Task<List<LeaveBalance>> GetAllLeaveBalancesAsync(int year)
        {
            try
            {
                return await _context.LeaveBalances
                    .Include(lb => lb.Employee)
                    .Include(lb => lb.LeaveType)
                    .Where(lb => lb.LeaveYear == year)
                    .OrderBy(lb => lb.Employee.FullName)
                    .ToListAsync();
            }
            catch (Exception)
            {
                return new List<LeaveBalance>();
            }
        }

        // Add or update leave balance
        public async Task<bool> AddOrUpdateLeaveBalanceAsync(LeaveBalance leaveBalance)
        {
            try
            {
                var existing = await _context.LeaveBalances
                    .FirstOrDefaultAsync(lb => lb.EmployeeId == leaveBalance.EmployeeId
                                               && lb.LeaveTypeId == leaveBalance.LeaveTypeId
                                               && lb.LeaveYear == leaveBalance.LeaveYear);

                if (existing != null)
                {
                    existing.TotalDays = leaveBalance.TotalDays;
                }
                else
                {
                    _context.LeaveBalances.Add(leaveBalance);
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }


    }
}