using ClinicManagementSystem.Helpers;
using Microsoft.AspNetCore.Identity;

namespace ClinicManagementSystem.Data.DbInitializer;

public class DbInitializer : IDbInitializer
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public DbInitializer(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _roleManager = roleManager;
        _userManager = userManager;
    }

    public void Initialize()
    {
        // 1. Migrate DB
        if (_context.Database.GetPendingMigrations().Any())
            _context.Database.Migrate();

        // 2. Seed Roles
        string[] roles =
        [
            RoleConstants.ADMIN,
            RoleConstants.DOCTOR,
            RoleConstants.RECEPTIONIST,
            RoleConstants.PATIENT
        ];

        foreach (var role in roles)
        {
            if (!_roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        // 3. Seed Admin Account
        const string adminEmail = "admin@clinic.com";
        if (_userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult() is null)
        {
            ApplicationUser adminUser = new()
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Clinic",
                LastName = "Admin",
                EmailConfirmed = true
            };

            var createResult = _userManager.CreateAsync(adminUser, "Abcd@1234#").GetAwaiter().GetResult();
            if (createResult.Succeeded)
            {
                _userManager.AddToRoleAsync(adminUser, RoleConstants.ADMIN).GetAwaiter().GetResult();
            }
        }

        // 4. Seed Receptionist Account
        const string receptionEmail = "reception@clinic.com";
        if (_userManager.FindByEmailAsync(receptionEmail).GetAwaiter().GetResult() is null)
        {
            ApplicationUser receptionUser = new()
            {
                UserName = receptionEmail,
                Email = receptionEmail,
                FirstName = "Clinic",
                LastName = "Receptionist",
                EmailConfirmed = true
            };

            var createResult = _userManager.CreateAsync(receptionUser, "Reception123#").GetAwaiter().GetResult();
            if (createResult.Succeeded)
            {
                _userManager.AddToRoleAsync(receptionUser, RoleConstants.RECEPTIONIST).GetAwaiter().GetResult();
            }
        }
    }
}