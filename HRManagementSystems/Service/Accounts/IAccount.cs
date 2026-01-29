using HRManagementSystems.Models;
namespace HRManagementSystems.Service.Accounts
{
    public interface IAccountService
    {
        User? Login(string username, string password);

        Employee GetEmployeeProfile(int employeeId);

    }
}
