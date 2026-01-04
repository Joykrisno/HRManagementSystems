using System;

namespace HRManagementSystems.Models
{
    public class LeaveBalance
    {
        public int Id { get; set; } // Primary Key
        public int EmployeeId { get; set; }
        public int LeaveTypeId { get; set; }
        public int LeaveYear { get; set; }
        public int TotalDays { get; set; }
        public int UsedDays { get; set; }
        public int RemainingDays { get; set; }

        // Navigation Properties
        public Employee Employee { get; set; }
        public LeaveType LeaveType { get; set; }
    }
}
