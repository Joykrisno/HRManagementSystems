using System.ComponentModel.DataAnnotations;

namespace HRManagementSystems.Models;

public class EmployeeProfile
{
    [Key] public int EmployeeId { get; set; }
    public DateTime? BirthDate { get; set; }
    [MaxLength(30)] public string? NationalId { get; set; }
    [MaxLength(60)] public string? Nationality { get; set; }
    [MaxLength(8)] public string? BloodGroup { get; set; }
    [MaxLength(100)] public string? Education { get; set; }
    [MaxLength(120)] public string? EmergencyContact { get; set; }
    [MaxLength(30)] public string? EmergencyPhone { get; set; }
    [MaxLength(50)] public string? Relationship { get; set; }
    [MaxLength(50)] public string? EmploymentType { get; set; }
    [MaxLength(100)] public string? WorkLocation { get; set; }
    [MaxLength(100)] public string? Supervisor { get; set; }
    public DateTime? ConfirmationDate { get; set; }
    [MaxLength(150)] public string? AccountTitle { get; set; }
    [MaxLength(40)] public string? AccountNumber { get; set; }
    [MaxLength(30)] public string? AccountType { get; set; }
    [MaxLength(150)] public string? BankName { get; set; }
    [MaxLength(150)] public string? BranchName { get; set; }
    [MaxLength(9)] public string? RoutingNumber { get; set; }
}
