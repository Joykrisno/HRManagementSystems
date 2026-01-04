using HRManagementSystems.LeaveManagementDBContext;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using HRManagementSystems.Models;

namespace HRManagementSystems.Service.EmployeeService
{
    public class EmployeeService :IEmployeeService
    {
        private readonly DatabaseConnection _context;

        public EmployeeService(DatabaseConnection context)
        {
            _context = context;
        }

        public List<Employee> GetAll()
        {
            return _context.Employees
                           .Where(e => e.IsActive)
                           .ToList();
        }
    }
}
