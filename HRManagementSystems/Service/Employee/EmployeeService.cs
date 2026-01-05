using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HRManagementSystems.Service.EmployeeService
{
    public class EmployeeService : IEmployeeService
    {
        private readonly DatabaseConnection _context;

        public EmployeeService(DatabaseConnection context)
        {
            _context = context;
        }

        public List<Employee> GetAll()
        {
            var employees = new List<Employee>();
            var sql = @"SELECT FullName, Department, Designation, Email, Phone, JoinDate, IsActive, CreatedDate
                FROM Employees
                WHERE IsActive = 1";

            using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        employees.Add(new Employee
                        {                          
                            FullName = reader["FullName"]?.ToString() ?? string.Empty,
                            Department = reader["Department"]?.ToString(),
                            Designation = reader["Designation"]?.ToString(),
                            Email = reader["Email"]?.ToString(),
                            Phone = reader["Phone"]?.ToString(),
                            JoinDate = reader["JoinDate"] == DBNull.Value ? null : (DateTime?)reader["JoinDate"],
                            IsActive = Convert.ToBoolean(reader["IsActive"]),
                            CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
                        });
                    }
                }
            }

            return employees;
        }

    }
}
