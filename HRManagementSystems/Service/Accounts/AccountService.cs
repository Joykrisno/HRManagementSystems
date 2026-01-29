using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.Service.Accounts
{
    public class AccountService : IAccountService
    {
        private readonly DatabaseConnection _context;

        public AccountService(DatabaseConnection context)
        {
            _context = context;
        }

        public User? Login(string username, string password)
        {
            return _context.Users
                .Include(u => u.Employee)
                .Where(u => u.IsActive)
                .FirstOrDefault(u =>
                    u.UserName == username &&
                    u.PasswordHash == password);
        }


        public Employee GetEmployeeProfile(int employeeId)
        {
            return _context.Employees
                .FirstOrDefault(e => e.EmployeeId == employeeId);
        }


    }
}
