using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Service.Accounts;
using HRManagementSystems.Service.Attendance;
using HRManagementSystems.Service.Dashboard;
using HRManagementSystems.Service.Device;
using HRManagementSystems.Service.EmployeeService;
using HRManagementSystems.Service.LeaveApply;
using HRManagementSystems.Service.Report;
using HRManagementSystems.Service.Shift;
using HRManagementSystems.Service.UserManagement;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystems
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ===== Add services to the container =====
            builder.Services.AddControllersWithViews();

            // ===== Add DbContext =====
            builder.Services.AddDbContext<DatabaseConnection>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // ===== Add Session =====
            builder.Services.AddDistributedMemoryCache(); // Required for session
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30); // session timeout
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // ===== Add Services (Dependency Injection) =====
            builder.Services.AddScoped<ILeaveApply, LeaveApplyService>();
            builder.Services.AddScoped<IEmployeeService, EmployeeService>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            // Add this to your Program.cs
            builder.Services.AddScoped<IDashboardService, DashboardService>();
            builder.Services.AddScoped<IAttendanceService, AttendanceService>();
           
           // builder.Services.AddScoped<ZktecoSyncService>();
            builder.Services.AddScoped<IDeviceService, ZktecoSyncService>();
            // Program.cs
            builder.Services.AddScoped<IShiftService, ShiftService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IReport, ReportService>();

            // Attendance service
            builder.Services.AddScoped<AttendanceService>();
            var app = builder.Build();

            // ===== Configure HTTP request pipeline =====
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            // ===== Add Session Middleware =====
            app.UseSession(); // ?? MUST before UseAuthorization

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Account}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
