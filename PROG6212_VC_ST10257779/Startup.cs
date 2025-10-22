using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PROG6212_VC_ST10257779.Middleware;
using PROG6212_VC_ST10257779.Services;
using PROG6212_VC_ST10257779.Infrastructure;

namespace PROG6212_VC_ST10257779
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    }

    public static class Roles
    {
        public const string Lecturer = "Lecturer";
        public const string ProgrammeCoordinator = "ProgrammeCoordinator";
        public const string AcademicManager = "AcademicManager";
    }

    public class Startup
    {
        public IConfiguration Configuration { get; }
        public Startup(IConfiguration configuration) => Configuration = configuration;

        public void ConfigureServices(IServiceCollection services)
        {
            var dataDir = DataPath.ResolveWritableDataDir();
            Directory.CreateDirectory(dataDir);

            var dbPath = Path.Combine(dataDir, "vc_identity.db");
            var conn = "Data Source=" + dbPath;
            services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(conn));

            services.AddIdentity<IdentityUser, IdentityRole>(o =>
            {
                o.Password.RequiredLength = 6;
                o.Password.RequireDigit = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireNonAlphanumeric = true;
                o.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();

            services.ConfigureApplicationCookie(o =>
            {
                o.LoginPath = "/Account/Login";
                o.AccessDeniedPath = "/Account/AccessDenied";
                o.SlidingExpiration = true;
            });

            services.AddControllersWithViews(options =>
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
                options.Filters.Add(new AuthorizeFilter(policy));
            });

            services.AddSingleton<IClaimRepository>(sp => new JsonClaimRepository(dataDir));
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
                app.UseDeveloperExceptionPage();
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseMiddleware<ErrorHandlingMiddleware>();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });

            using var scope = app.ApplicationServices.CreateScope();
            SeedIdentityAsync(scope.ServiceProvider).GetAwaiter().GetResult();
        }

        private static async Task SeedIdentityAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var pending = (await db.Database.GetPendingMigrationsAsync()).Any();
            if (pending) await db.Database.MigrateAsync(); else await db.Database.EnsureCreatedAsync();

            var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userMgr = services.GetRequiredService<UserManager<IdentityUser>>();

            async Task EnsureRole(string r) { if (!await roleMgr.RoleExistsAsync(r)) await roleMgr.CreateAsync(new IdentityRole(r)); }
            await EnsureRole(Roles.Lecturer);
            await EnsureRole(Roles.ProgrammeCoordinator);
            await EnsureRole(Roles.AcademicManager);

            async Task EnsureUser(string email, string pass, string role)
            {
                var u = await userMgr.FindByEmailAsync(email);
                if (u == null)
                {
                    u = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                    var created = await userMgr.CreateAsync(u, pass);
                    if (!created.Succeeded) return;
                }
                if (!await userMgr.IsInRoleAsync(u, role)) await userMgr.AddToRoleAsync(u, role);
            }

            await EnsureUser("lecturer@vc.ac.za", "VcLecturer#1", Roles.Lecturer);
            await EnsureUser("coordinator@vc.ac.za", "VcCoordinator#1", Roles.ProgrammeCoordinator);
            await EnsureUser("manager@vc.ac.za", "VcManager#1", Roles.AcademicManager);
        }
    }
}
