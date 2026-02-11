namespace HRManagementSystems.Models.ViewModels
{
    public class TemporaryShiftAssignDto
    {
        public int EmployeeId { get; set; }
        public int ShiftId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? ReturnToShiftId { get; set; }
    }

}
