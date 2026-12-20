using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.Data.SqlClient;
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
                    .Where(l => l.EmployeeId == employeeId) // ✅ KEY POINT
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
                await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var leave = await _context.LeaveApplications.FindAsync(leaveId);

                if (leave == null || leave.Status != "Pending") return false;
                var balance = await _context.LeaveBalances.SingleOrDefaultAsync(b =>
                    b.EmployeeId == leave.EmployeeId && b.LeaveTypeId == leave.LeaveTypeId &&
                    b.LeaveYear == leave.FromDate.Year);
                if (balance == null)
                {
                    var type = await _context.LeaveTypes.FindAsync(leave.LeaveTypeId);
                    if (type == null) return false;
                    balance = new LeaveBalance {
                        EmployeeId = leave.EmployeeId, LeaveTypeId = leave.LeaveTypeId,
                        LeaveYear = leave.FromDate.Year, TotalDays = type.TotalDays,
                        UsedDays = await _context.LeaveApplications.Where(l => l.EmployeeId == leave.EmployeeId &&
                            l.LeaveTypeId == leave.LeaveTypeId && l.FromDate.Year == leave.FromDate.Year &&
                            l.Status == "Approved").SumAsync(l => l.TotalDays)
                    };
                    _context.LeaveBalances.Add(balance);
                }
                if (balance.UsedDays + leave.TotalDays > balance.TotalDays) return false;
                balance.UsedDays += leave.TotalDays;
                balance.RemainingDays = balance.TotalDays - balance.UsedDays;

                // Update status
                leave.Status = "Approved";
                leave.ApprovedBy = approvedByUserId;
                leave.ApprovedDate = DateTime.Now;

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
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

                if (leave == null || leave.Status != "Pending") return false;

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
                var employees = new List<Employee>();
                var sql = @"SELECT EmployeeId, EmployeeCode, FullName, Department, Designation, Email, Phone, JoinDate, IsActive, CreatedDate
                    FROM Employees
                    WHERE IsActive = 1";

                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            employees.Add(new Employee
                            {
                                EmployeeId = reader["EmployeeId"] != DBNull.Value ? Convert.ToInt32(reader["EmployeeId"]) : 0,
                                EmployeeCode = reader["EmployeeCode"]?.ToString() ?? string.Empty,
                                FullName = reader["FullName"]?.ToString() ?? string.Empty,
                                Department = reader["Department"]?.ToString() ?? string.Empty,
                                Designation = reader["Designation"]?.ToString() ?? string.Empty,
                                Email = reader["Email"]?.ToString() ?? string.Empty,
                                Phone = reader["Phone"]?.ToString() ?? string.Empty,
                                JoinDate = reader["JoinDate"] == DBNull.Value ? null : (DateTime?)reader["JoinDate"],
                                IsActive = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"]),
                                CreatedDate = reader["CreatedDate"] == DBNull.Value ? DateTime.Now : Convert.ToDateTime(reader["CreatedDate"])
                            });
                        }
                    }
                }

                return employees;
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
                    // Update total days & remaining days
                    existing.TotalDays = leaveBalance.TotalDays;
                    existing.RemainingDays = existing.TotalDays - existing.UsedDays;
                }
                else
                {
                    // New record: UsedDays = 0, RemainingDays = TotalDays
                    leaveBalance.UsedDays = 0;
                    leaveBalance.RemainingDays = leaveBalance.TotalDays;
                    _context.LeaveBalances.Add(leaveBalance);
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                
                return false;
            }
        }



    }
}
