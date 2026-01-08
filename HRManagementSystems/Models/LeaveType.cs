using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRManagementSystems.Models
{
    public class LeaveType
    {
        [Key]
        public int LeaveTypeId { get; set; }

        [Required]
        [MaxLength(100)]
        public string LeaveName { get; set; }

        [Required]
        public int TotalDays { get; set; }

        [Required]
        public bool IsActive { get; set; } = true;
    }
}