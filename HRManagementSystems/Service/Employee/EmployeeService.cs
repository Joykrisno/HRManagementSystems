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
            var sql = @"SELECT EmployeeCode,EmployeeId, FullName, Department, Designation, Email, Phone, JoinDate, IsActive, CreatedDate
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
                            EmployeeId = Convert.ToInt32(reader["EmployeeId"]),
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

        public bool Insert(Employee e)
        {
            var sql = @"
        INSERT INTO Employees
        (
            EmployeeCode, FullName, Department, Designation,
            Email, Phone, JoinDate, IsActive, CreatedDate,
            ImagePath, PresentAddress, PermanentAddress, CVPath,
            FatherName, MotherName, SpouseName,
            Gender, IsMarried, Salary,ShiftId
        )
        VALUES
        (
            @EmployeeCode, @FullName, @Department, @Designation,
            @Email, @Phone, @JoinDate, @IsActive, @CreatedDate,
            @ImagePath, @PresentAddress, @PermanentAddress, @CVPath,
            @FatherName, @MotherName, @SpouseName,
            @Gender, @IsMarried, @Salary, @ShiftId
        )";

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@EmployeeCode", e.EmployeeCode ?? "");
            cmd.Parameters.AddWithValue("@FullName", e.FullName ?? "");
            cmd.Parameters.AddWithValue("@Department", (object?)e.Department ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Designation", (object?)e.Designation ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Email", (object?)e.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Phone", (object?)e.Phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@JoinDate", (object?)e.JoinDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsActive", e.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@CreatedDate", DateTime.Now);

            cmd.Parameters.AddWithValue("@ImagePath", (object?)e.ImagePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PresentAddress", (object?)e.PresentAddress ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PermanentAddress", (object?)e.PermanentAddress ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CVPath", (object?)e.CVPath ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@FatherName", (object?)e.FatherName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MotherName", (object?)e.MotherName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SpouseName", (object?)e.SpouseName ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@Gender", (object?)e.Gender ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsMarried", e.IsMarried ? 1 : 0);
            cmd.Parameters.AddWithValue("@Salary", (object?)e.Salary ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ShiftId", e.ShiftId == 0 ? 1 : e.ShiftId);


            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }


        /* ===================== UPDATE ===================== */
        public bool Update(Employee e)
        {
            var sql = @"
                UPDATE Employees SET
                    FullName=@FullName,
                    Department=@Department,
                    Designation=@Designation,
                    Email=@Email,
                    Phone=@Phone,
                    JoinDate=@JoinDate,
                    IsActive=@IsActive,
                    ImagePath=@ImagePath,
                    PresentAddress=@PresentAddress,
                    PermanentAddress=@PermanentAddress,
                    CVPath=@CVPath,
                    FatherName=@FatherName,
                    MotherName=@MotherName,
                    SpouseName=@SpouseName,
                    Gender=@Gender,
                    IsMarried=@IsMarried,
                    Salary=@Salary
                WHERE EmployeeCode=@EmployeeCode";

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@EmployeeCode", e.EmployeeCode);
            cmd.Parameters.AddWithValue("@FullName", e.FullName);
            cmd.Parameters.AddWithValue("@Department", (object?)e.Department ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Designation", (object?)e.Designation ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Email", (object?)e.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Phone", (object?)e.Phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@JoinDate", (object?)e.JoinDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsActive", e.IsActive);

            cmd.Parameters.AddWithValue("@ImagePath", (object?)e.ImagePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PresentAddress", (object?)e.PresentAddress ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PermanentAddress", (object?)e.PermanentAddress ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CVPath", (object?)e.CVPath ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@FatherName", (object?)e.FatherName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MotherName", (object?)e.MotherName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SpouseName", (object?)e.SpouseName ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@Gender", (object?)e.Gender ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsMarried", e.IsMarried ? 1 : 0);
            cmd.Parameters.AddWithValue("@Salary", (object?)e.Salary ?? DBNull.Value);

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
