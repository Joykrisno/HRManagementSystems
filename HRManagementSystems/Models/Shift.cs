using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models
{
    public class Shift
    {
        public int ShiftId { get; set; }

        [Required]
        [StringLength(50)]
        public string ShiftName { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string ShiftCode { get; set; } = string.Empty;

        [Required]
        public TimeSpan StartTime { get; set; } // 09:00:00

        [Required]
        public TimeSpan EndTime { get; set; }   // 18:00:00

        public int GraceIn { get; set; } = 15;  // minutes
        public int GraceOut { get; set; } = 15; // minutes

        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation
        public virtual ICollection<EmployeeShift> EmployeeShifts { get; set; } = new List<EmployeeShift>();
    }

}
