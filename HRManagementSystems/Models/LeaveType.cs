using System;
using System.Collections.Generic;

namespace HRManagementSystems.Models
{
    public class LeaveType
    {
        public int Id { get; set; } // Primary Key
        public string LeaveName { get; set; }
        public int TotalDays { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<LeaveApply> LeaveApplications { get; set; }
        public ICollection<LeaveBalance> LeaveBalances { get; set; }
    }
}
