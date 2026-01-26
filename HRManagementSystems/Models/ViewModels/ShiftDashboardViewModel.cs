namespace HRManagementSystems.Models.ViewModels
{
    public class ShiftDashboardViewModel
    {
        public List<Shift> Shifts { get; set; } = new();
        public Dictionary<string, int> ShiftEmployeeCounts { get; set; } = new();
        public int TotalShifts { get; set; }
        public int TotalEmployees { get; set; }
        public int ActiveShifts { get; set; }
        public int InactiveShifts { get; set; }
        public List<ShiftSummary> ShiftSummaries { get; set; } = new();

        public List<EmployeeShift> EmployeeShifts { get; set; } = new List<EmployeeShift>();
    }


}

