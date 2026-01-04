using System;
using System.Collections.Generic;

namespace HRManagementSystems.Models
{
    public class Employee
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string FullName { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
    }
}
