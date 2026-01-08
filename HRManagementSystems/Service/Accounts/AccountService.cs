using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;

namespace HRManagementSystems.Service.Accounts
{
    public class AccountService : IAccountService
    {
        private readonly DatabaseConnection _context;

        public AccountService(DatabaseConnection context)
        {
            _context = context;
        }

        public User? Login(string username, string password)
        {
            return _context.Users
                .FirstOrDefault(x =>
                    x.UserName == username &&
                    x.PasswordHash == password &&
                    x.IsActive);
        }
    }
}
