using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRManagementSystems.Models
{
    public class LeaveBalance
    {
        [Key]
        public int BalanceId { get; set; }

        [Required]
        [ForeignKey("Employee")]
        public int EmployeeId { get; set; }

        [Required]
        [ForeignKey("LeaveType")]
        public int LeaveTypeId { get; set; }

        [Required]
        public int LeaveYear { get; set; }

        [Required]
        public int TotalDays { get; set; }

        [Required]
        public int UsedDays { get; set; }

        [Required]
        public int RemainingDays { get; set; }

        // Navigation properties
        public virtual Employee Employee { get; set; }
        public virtual LeaveType LeaveType { get; set; }
    }
}
