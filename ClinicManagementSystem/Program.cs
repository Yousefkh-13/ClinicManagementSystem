using ClinicManagementSystem.Data;
using ClinicManagementSystem.Data.DbInitializer;
using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Repositories;
using ClinicManagementSystem.Resources;
using ClinicManagementSystem.Servies;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace ClinicManagementSystem
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            //builder.Services.AddControllersWithViews();

            // Add localization services
            builder.Services.AddLocalization();
            builder.Services.AddControllersWithViews()
                .AddViewLocalization()
                .AddDataAnnotationsLocalization(options =>
                    options.DataAnnotationLocalizerProvider = (type, factory) =>
                        factory.Create(typeof(SharedResource)));

            // Configure model binding error messages for localization
            builder.Services.AddOptions<MvcOptions>()
                .Configure<IStringLocalizerFactory>((options, factory) =>
                {
                    var localizer = factory.Create(typeof(SharedResource));
                    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
                        _ => localizer["This field is required."].Value);
                    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
                        (value, name) => localizer["The value '{0}' is not valid for {1}.", value, name].Value);
                });

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddScoped<IRepository<ApplicationUser>, Repository<ApplicationUser>>();
            builder.Services.AddScoped<IRepository<Specialty>, Repository<Specialty>>();
            builder.Services.AddScoped<IRepository<Doctor>, Repository<Doctor>>();
            builder.Services.AddScoped<IRepository<Patient>, Repository<Patient>>();
            builder.Services.AddScoped<IRepository<Appointment>, Repository<Appointment>>();
            builder.Services.AddScoped<IRepository<MedicalRecord>, Repository<MedicalRecord>>();
            builder.Services.AddScoped<IRepository<ApplicationUserOTP>, Repository<ApplicationUserOTP>>();

            builder.Services.AddScoped<IDbInitializer, DbInitializer>();
            builder.Services.AddScoped<ClinicAccessHelper>();

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<PasswordResetCookieHelper>();

            // Add Identity Services (without Roles)
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.SignIn.RequireConfirmedEmail = true;
            })

            .AddEntityFrameworkStores<ApplicationDbContext>()

            .AddErrorDescriber<LocalizedIdentityErrorDescriber>()

            .AddDefaultTokenProviders();

            builder.Services.AddTransient<IEmailSender, EmailSender>();

            builder.Services.ConfigureApplicationCookie(option =>
            {
                option.LoginPath = "/identity/account/login";
                option.AccessDeniedPath = "/identity/account/AccessDenied";
            });

            // Limit login/registration attempts per IP address
            builder.Services.AddRateLimiter(options =>
            {
                static RateLimitPartition<string> PerIp(HttpContext context, int limit, int minutes) =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(minutes) });

                options.AddPolicy(RateLimitConstants.AUTH_POLICY, context => PerIp(context, 5, 1));
                options.AddPolicy(RateLimitConstants.REGISTER_POLICY, context => PerIp(context, 5, 10));

                options.OnRejected = async (context, token) =>
                {
                    var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                    await context.HttpContext.Response.WriteAsync(
                        localizer["Too many attempts. Please wait a few minutes and try again."], token);
                };
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            // Configure localization
            app.UseRequestLocalization(new RequestLocalizationOptions()
                .SetDefaultCulture("en")
                .AddSupportedCultures("en")
                .AddSupportedUICultures("en", "ar"));

            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{area=Admin}/{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            using (var scope = app.Services.CreateScope())
            {
                var dbInitializer = scope.ServiceProvider.GetRequiredService<IDbInitializer>();
                dbInitializer.Initialize(); // Runs migrations and seeds data
            }

            app.Run();
        }
    }
}
