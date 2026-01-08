using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRManagementSystems.Models
{
    public class LeaveApply
    {
        [Key]
        public int LeaveId { get; set; }

        [Required]
        [ForeignKey("Employee")]
        public int EmployeeId { get; set; }

        [Required]
        [ForeignKey("LeaveType")]
        public int LeaveTypeId { get; set; }

        [Required]
        public DateTime FromDate { get; set; }

        [Required]
        public DateTime ToDate { get; set; }

        [Required]
        public int TotalDays { get; set; }

        [MaxLength(300)]
        public string Reason { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } // Pending / Approved / Rejected

        [Required]
        public DateTime AppliedDate { get; set; }

        // Nullable for admin approval
        [ForeignKey("ApprovedByUser")]
        public int? ApprovedBy { get; set; }

        public DateTime? ApprovedDate { get; set; }

        // Navigation properties
        public virtual Employee Employee { get; set; }
        public virtual LeaveType LeaveType { get; set; }
        public virtual User ApprovedByUser { get; set; }
    }
}
