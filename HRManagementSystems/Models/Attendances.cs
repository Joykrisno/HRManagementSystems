using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRManagementSystems.Models
{
    public class Attendances
    {
        [Key]
        public int AttendanceId { get; set; }

        [Required]
        [ForeignKey("Employee")]
        public int EmployeeId { get; set; }

        [Required]
        [MaxLength(50)]
        public string EmployeeCode { get; set; }

        [Required]
        public DateTime PunchTime { get; set; }

        [MaxLength(10)]
        public string PunchType { get; set; } // IN / OUT

        [ForeignKey("Device")]
        public int? DeviceId { get; set; }

        public int? VerifyMode { get; set; }

        public int? WorkCode { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }

        // Navigation properties
        public virtual Employee Employee { get; set; }
        public virtual Device Device { get; set; }
    }
}
