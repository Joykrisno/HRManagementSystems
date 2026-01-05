using HRManagementSystems.Models;

namespace HRManagementSystems.Service.EmployeeService
{
    public interface IEmployeeService
    {
        List<Employee> GetAll();
        bool Insert(Employee employee);
        bool Update(Employee employee);
        Employee GetByCode(string code);
  
        bool Delete(string employeeCode, out string message);
    }
}
