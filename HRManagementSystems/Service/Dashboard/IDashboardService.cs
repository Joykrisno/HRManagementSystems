using HRManagementSystems.Models;

namespace HRManagementSystems.Service.Dashboard
{
    public interface IDashboardService
    {
        AdminDashboardVM GetAdminDashboardData();
        EmployeeDashboardVM GetEmployeeDashboardData(int employeeId);
    }
}