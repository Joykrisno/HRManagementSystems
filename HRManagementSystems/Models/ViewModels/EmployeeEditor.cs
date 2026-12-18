using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models;

public class EmployeeEditor
{
    public int EmployeeId { get; set; }
    [MaxLength(50)] public string? EmployeeCode { get; set; }
    public string? SuggestedCode { get; set; }
    [Required, MaxLength(150)] public string FullName { get; set; } = "";
    [EmailAddress, MaxLength(150)] public string? Email { get; set; }
    [Required, MaxLength(20), RegularExpression(@"\+?[0-9](?:[ ()-]*[0-9]){6,14}", ErrorMessage = "Enter a phone number with 7 to 15 digits.")]
    public string Phone { get; set; } = "";
    [MaxLength(100)] public string? Department { get; set; }
    [MaxLength(100)] public string? Designation { get; set; }
    [MaxLength(150)] public string? FatherName { get; set; }
    [MaxLength(150)] public string? MotherName { get; set; }
    [MaxLength(150)] public string? SpouseName { get; set; }
    [MaxLength(300)] public string? PresentAddress { get; set; }
    [MaxLength(300)] public string? PermanentAddress { get; set; }
    [MaxLength(20)] public string? Gender { get; set; }
    public bool IsMarried { get; set; }
    public bool IsActive { get; set; } = true;
    public int ShiftId { get; set; }
    public DateTime? JoinDate { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? Salary { get; set; }
    public EmployeeProfile Profile { get; set; } = new();
    public IFormFile? ImageFile { get; set; }
    public IFormFile? CVFile { get; set; }
}
