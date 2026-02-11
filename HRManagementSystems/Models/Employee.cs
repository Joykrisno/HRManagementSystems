using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models
{
    public class Employee
    {
        [Key]
        public int EmployeeId { get; set; }

        [Required]
        [MaxLength(50)]
        public string EmployeeCode { get; set; } // ZKTeco UserId

        [Required]
        [MaxLength(150)]
        public string FullName { get; set; }

        [MaxLength(100)]
        public string Department { get; set; }

        [MaxLength(100)]
        public string Designation { get; set; }

        [MaxLength(150)]
        public string Email { get; set; }

        [MaxLength(20)]
        public string Phone { get; set; }

        public DateTime? JoinDate { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }

        /* ===== Additional HR Fields ===== */

        [MaxLength(250)]
        public string ImagePath { get; set; }

        [MaxLength(300)]
        public string PresentAddress { get; set; }

        [MaxLength(300)]
        public string PermanentAddress { get; set; }

        [MaxLength(250)]
        public string CVPath { get; set; }

        [MaxLength(150)]
        public string FatherName { get; set; }

        [MaxLength(150)]
        public string MotherName { get; set; }

        [MaxLength(150)]
        public string SpouseName { get; set; }

        [MaxLength(20)]
        public string Gender { get; set; }

        public bool IsMarried { get; set; }

        [Required]
        public int ShiftId { get; set; }
        public decimal? Salary { get; set; }

        // Navigation properties

        public virtual Shift? Shift { get; set; }
        public virtual ICollection<EmployeeShift> EmployeeShifts { get; set; }
        public virtual ICollection<Attendances> Attendances { get; set; }
        public virtual ICollection<LeaveApply> LeaveApplications { get; set; }
        public virtual ICollection<LeaveBalance> LeaveBalances { get; set; }
        public virtual ICollection<Notification> Notifications { get; set; }
        public virtual ICollection<User> Users { get; set; }
    }
}
