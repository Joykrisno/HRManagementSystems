namespace HRManagementSystems
{
    using HRManagementSystems.LeaveManagementDBContext;
    using HRManagementSystems.Service.EmployeeService;
    using HRManagementSystems.Service.LeaveApply;
    using Microsoft.EntityFrameworkCore;


    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // ===== Add DbContext =====
            builder.Services.AddDbContext<DatabaseConnection>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // ===== Add LeaveApply Service =====
            builder.Services.AddScoped<ILeaveApply, LeaveApply>();
            builder.Services.AddScoped<IEmployeeService, EmployeeService>();
      
            builder.Services.AddScoped<DatabaseConnection>();


            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
