using System;
using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models
{
    public class LeaveApply
    {
        [Key]
        public int LeaveId { get; set; }
        public int EmployeeId { get; set; }
        public int LeaveTypeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int TotalDays { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; } // Pending, Approved, Rejected
        public DateTime AppliedDate { get; set; }
        public int? ApprovedBy { get; set; } // EmployeeId
        public DateTime? ApprovedDate { get; set; }

        // Navigation Properties
        public Employee Employee { get; set; }
        public LeaveType LeaveType { get; set; }
    }
}
