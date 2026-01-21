using HRManagementSystems.Models;
using HRManagementSystems.Service.EmployeeService;
using HRManagementSystems.Service.UserManagement;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;

namespace HRManagementSystems.Controllers
{
    public class UserManagementController : Controller
    {
        private readonly IUserService _userService;
        private readonly IEmployeeService _employeeService;

        public UserManagementController(IUserService userService, IEmployeeService employeeService)
        {
            _userService = userService;
            _employeeService = employeeService;
        }

        public IActionResult Index()
        {
            var employees = _employeeService.GetAll();
            ViewBag.Employees = employees;
            return View();
        }

        // Get all users for DataTable
        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            var data = users.Select(u => new
            {
                u.EmployeeId,
                u.UserId,
                u.UserName,
                u.Role,
                u.IsActive,
                Employee = new
                {
                    u.Employee?.EmployeeId,
                    u.Employee?.FullName
                }
            });
            return Json(data);
        }

        // Add User
        [HttpPost]
        public async Task<IActionResult> AddUser([FromBody] User user)
        {
            if (user.EmployeeId == 0)
                return Json(new { success = false, message = "Please select a valid employee" });

            var result = await _userService.AddUserAsync(user);
            return Json(new { success = result, message = result ? "User added successfully" : "Failed to add user" });
        }

        // Update User
        [HttpPost]
        public async Task<IActionResult> UpdateUser([FromBody] User user)
        {
            if (user.UserId == 0)
                return Json(new { success = false, message = "Invalid user" });

            var existing = await _userService.GetUserByIdAsync(user.UserId);
            if (existing == null)
                return Json(new { success = false, message = "User not found" });

            if (user.EmployeeId == 0)
                return Json(new { success = false, message = "Please select a valid employee" });

            existing.EmployeeId = user.EmployeeId;
            existing.UserName = user.UserName;

            if (!string.IsNullOrEmpty(user.PasswordHash))
                existing.PasswordHash = user.PasswordHash; // optionally hash

            existing.Role = user.Role;
            existing.IsActive = user.IsActive;

            var result = await _userService.UpdateUserAsync(existing);
            return Json(new { success = result, message = result ? "User updated successfully" : "Failed to update user" });
        }

        // Delete User
        [HttpPost]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var result = await _userService.DeleteUserAsync(id);
            return Json(new { success = result, message = result ? "User deleted successfully" : "Failed to delete user" });
        }
    }
}
