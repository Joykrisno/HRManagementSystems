using HRManagementSystems.Models;

namespace HRManagementSystems.Service.EmployeeService
{
    public interface IEmployeeService
    {
        List<Employee> GetAll();
        bool Insert(Employee employee);
    }
}
