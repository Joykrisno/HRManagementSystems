using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models
{
    public class Device
    {
        [Key]
        public int DeviceId { get; set; }

        [MaxLength(100)]
        public string DeviceName { get; set; }

        [MaxLength(50)]
        public string IPAddress { get; set; }

        public int? Port { get; set; }

        [MaxLength(150)]
        public string Location { get; set; }

        [Required]
        public bool IsActive { get; set; }

        // Navigation property
        public virtual ICollection<Attendances> Attendances { get; set; }
    }
}
