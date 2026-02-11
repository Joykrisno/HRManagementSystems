using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRManagementSystems.Models
{
    public class EmployeeShift
    {
        public int EmployeeShiftId { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public int ShiftId { get; set; }

        [Required]
        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        //public bool IsCurrent { get; set; } = true;
        public bool IsCurrent { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Add these properties to existing EmployeeShift class
        public bool IsTemporary { get; set; }
        public int? ReturnToShiftId { get; set; }
        public DateTime? ReturnDate { get; set; }
        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("ShiftId")]
        public virtual Shift Shift { get; set; }

        [ForeignKey("ReturnToShiftId")]
        public Shift? ReturnToShift { get; set; }

    }
}
