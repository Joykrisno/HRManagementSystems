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

        // DbSets
        public DbSet<LeaveType> LeaveTypes { get; set; }
        public DbSet<LeaveApply> LeaveApplications { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeProfile> EmployeeProfiles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Attendances> Attendances { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Device> Devices { get; set; }
        public DbSet<Shift> shifts { get; set; }
        public DbSet<EmployeeShift> EmployeeShifts { get; set; }
        //public DbSet<DailyAttendance> dailyAttendances { get; set; }
        public DbSet<DailyAttendance> DailyAttendance { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<EmployeeProfile>().HasOne<Employee>().WithOne()
                .HasForeignKey<EmployeeProfile>(p => p.EmployeeId);

            // Avoid a second cascade path from shifts to EmployeeShifts via Employees.
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Shift)
                .WithMany()
                .HasForeignKey(e => e.ShiftId)
                .OnDelete(DeleteBehavior.Restrict);

            // LeaveApply configuration
            modelBuilder.Entity<LeaveApply>(entity =>
            {
                entity.HasKey(e => e.LeaveId);

                entity.HasOne(e => e.Employee)
                      .WithMany(e => e.LeaveApplications)
                      .HasForeignKey(e => e.EmployeeId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.LeaveType)
                      .WithMany()
                      .HasForeignKey(e => e.LeaveTypeId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ApprovedByUser)
                      .WithMany()
                      .HasForeignKey(e => e.ApprovedBy)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // LeaveBalance configuration
            modelBuilder.Entity<LeaveBalance>(entity =>
            {
                entity.HasKey(e => e.BalanceId);

                entity.HasIndex(e => new { e.EmployeeId, e.LeaveTypeId, e.LeaveYear })
                      .IsUnique();
            });
            // ================= EmployeeShift configuration =================
            modelBuilder.Entity<EmployeeShift>(entity =>
            {
                entity.HasOne(es => es.ReturnToShift)
                      .WithMany()
                      .HasForeignKey(es => es.ReturnToShiftId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

  
        }

    }
}
