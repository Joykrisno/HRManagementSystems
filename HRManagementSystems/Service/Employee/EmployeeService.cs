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

        public bool Update(Employee employee)
        {
            var sql = @"UPDATE Employees SET 
                    FullName=@FullName,
                    Department=@Department,
                    Designation=@Designation,
                    Email=@Email,
                    Phone=@Phone,
                    JoinDate=@JoinDate,
                    IsActive=@IsActive
                WHERE EmployeeCode=@EmployeeCode";

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@FullName", employee.FullName ?? "");
            cmd.Parameters.AddWithValue("@Department", employee.Department ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Designation", employee.Designation ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Email", employee.Email ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Phone", employee.Phone ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@JoinDate", employee.JoinDate ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@IsActive", employee.IsActive);
            cmd.Parameters.AddWithValue("@EmployeeCode", employee.EmployeeCode);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public Employee GetByCode(string code)
        {
            var sql = "SELECT * FROM Employees WHERE EmployeeCode=@Code";
            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Code", code);
            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Employee
                {
                    EmployeeCode = reader["EmployeeCode"].ToString(),
                    FullName = reader["FullName"].ToString(),
                    Department = reader["Department"].ToString(),
                    Designation = reader["Designation"].ToString(),
                    Email = reader["Email"].ToString(),
                    Phone = reader["Phone"].ToString(),
                    JoinDate = reader["JoinDate"] == DBNull.Value ? null : (DateTime?)reader["JoinDate"],
                    //IsActive = reader["IsActive"].ToString()
                };
            }
            return null;
        }

        public bool Delete(string employeeCode, out string message)
        {
            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            conn.Open();

            // Check if linked Users exist
            var checkSql = "SELECT COUNT(*) FROM Users WHERE EmployeeId = (SELECT EmployeeId FROM Employees WHERE EmployeeCode=@code)";
            using var checkCmd = new SqlCommand(checkSql, conn);
            checkCmd.Parameters.AddWithValue("@code", employeeCode);
            int count = (int)checkCmd.ExecuteScalar();

            if (count > 0)
            {
                message = "Cannot delete this employee. Linked users exist.";
                return false;
            }

            // Delete employee
            var sql = "DELETE FROM Employees WHERE EmployeeCode=@code";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@code", employeeCode);
            int rows = cmd.ExecuteNonQuery();

            message = rows > 0 ? "Employee deleted successfully" : "Employee not found";
            return rows > 0;
        }




    }
}
