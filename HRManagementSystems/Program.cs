using Hangfire; // Hangfire namespace
using Hangfire.SqlServer; // SQL Server storage
using HRManagementSystems.LeaveManagementDBContext;
using HRManagementSystems.Models;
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
            builder.Services.AddSingleton<HRManagementSystems.Service.BankDirectory>();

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
            builder.Services.AddScoped<IDashboardService, DashboardService>();
            builder.Services.AddScoped<IAttendanceService, AttendanceService>();
#if ZKTECO
            builder.Services.AddScoped<IDeviceService, ZktecoSyncService>();
#endif
            builder.Services.AddScoped<IShiftService, ShiftService>(); // ShiftService DI
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IReport, ReportService>();
            builder.Services.AddScoped<AttendanceService>();


            builder.Services.Configure<CompanyInfo>(builder.Configuration.GetSection("CompanyInfo"));
            // ===== Hangfire Configuration for Auto Temporary Shift Return =====
            builder.Services.AddHangfire(config =>
            {
                config.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
                      .UseSimpleAssemblyNameTypeSerializer()
                      .UseRecommendedSerializerSettings()
                      .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"), new SqlServerStorageOptions
                      {
                          CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                          SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                          QueuePollInterval = TimeSpan.Zero,
                          UseRecommendedIsolationLevel = true,
                          UsePageLocksOnDequeue = true,
                          DisableGlobalLocks = true
                      });
            });

            builder.Services.AddHangfireServer(); // Hangfire background server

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

#if !ZKTECO
            app.Map("/Device/Sync", (HttpContext context) =>
                Results.Text("ZKTeco device sync requires the SDK-enabled build.",
                    statusCode: StatusCodes.Status503ServiceUnavailable));
#endif

            // ===== Add Session Middleware =====
            app.UseSession(); // MUST before UseAuthorization

            app.UseAuthorization();

            // ===== Hangfire Dashboard (Optional) =====
            app.UseHangfireDashboard("/hangfire"); // Access via /hangfire in browser

            // ===== Map Controller Routes =====
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Account}/{action=Index}/{id?}");

            // ===== Auto Temporary Shift Return Job Setup =====
            RecurringJob.AddOrUpdate<IShiftService>(
                "ProcessTemporaryShifts",
                x => x.ProcessDueTemporaryShiftsAsync(),
                Cron.Daily(0, 1) // Every day 1:00 AM
            );

            app.Run();
        }
    }
}
