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
            var sql = @"SELECT EmployeeCode, FullName, Department, Designation, Email, Phone, JoinDate, IsActive, CreatedDate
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
                            EmployeeCode = reader["EmployeeCode"]?.ToString() ?? string.Empty,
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

        public bool Insert(Employee employee)
        {
          
            var sql = @"INSERT INTO Employees 
                (EmployeeCode, FullName, Department, Designation, Email, Phone, JoinDate, IsActive, CreatedDate)
                VALUES (@EmployeeCode, @FullName, @Department, @Designation, @Email, @Phone, @JoinDate, @IsActive, @CreatedDate)";

            using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@EmployeeCode", employee.EmployeeCode??"");
                cmd.Parameters.AddWithValue("@FullName", employee.FullName ?? "");
                cmd.Parameters.AddWithValue("@Department", employee.Department ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Designation", employee.Designation ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Email", employee.Email ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Phone", employee.Phone ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@JoinDate", employee.JoinDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@IsActive", employee.IsActive);
                cmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);

                conn.Open();
                int rows = cmd.ExecuteNonQuery();
                return rows > 0;
            }
        }

 


    }
}
