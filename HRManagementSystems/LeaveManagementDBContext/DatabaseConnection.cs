using HRManagementSystems.Models;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems.LeaveManagementDBContext
{
    public class DatabaseConnection : DbContext
    {
        public DatabaseConnection(DbContextOptions<DatabaseConnection> options)
            : base(options)
        {
        }

        public DbSet<LeaveApply> LeaveApplications { get; set; }
        public DbSet<LeaveType> LeaveTypes { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<User> Users { get; set; }

        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //    base.OnModelCreating(modelBuilder);

        //    modelBuilder.Entity<LeaveApply>()
        //        .HasKey(x => x.LeaveId);
        //}

    }
}
