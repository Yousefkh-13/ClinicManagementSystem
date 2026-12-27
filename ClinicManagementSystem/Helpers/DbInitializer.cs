using ClinicManagementSystem.Helpers;

namespace ClinicManagementSystem.Data.DbInitializer;

public class DbInitializer : IDbInitializer
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;

    public DbInitializer(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _context = context;
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
    }

    public void Initialize()
    {
        // 1. Migrate DB
        if (_context.Database.GetPendingMigrations().Any())
            _context.Database.Migrate();

        // 2. Seed Roles
        string[] roles =
        [
            RoleConstants.ADMIN_ROLE,
            RoleConstants.DOCTOR_ROLE,
            RoleConstants.RECEPTIONIST_ROLE,
            RoleConstants.PATIENT_ROLE
        ];

        foreach (var role in roles)
        {
            if (!_roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        // 3. Seed Admin and Receptionist Accounts using SeedUser method
        SeedUser("admin@clinic.com", "Admin", RoleConstants.ADMIN_ROLE,
            _configuration["SeedUsers:AdminPassword"]);

        SeedUser("reception@clinic.com", "Receptionist", RoleConstants.RECEPTIONIST_ROLE,
            _configuration["SeedUsers:ReceptionistPassword"]);

        SeedUser("doctor@clinic.com", "Doctor", RoleConstants.DOCTOR_ROLE,
            _configuration["SeedUsers:DoctorPassword"]);

        SeedUser("patient@clinic.com", "Patient", RoleConstants.PATIENT_ROLE,
            _configuration["SeedUsers:PatientPassword"]);
    }

    // Helper method to retrieve seed passwords from configuration
    private void SeedUser(string email, string lastName, string role, string? password)
    {
        if (string.IsNullOrEmpty(password)) return; 
        if (_userManager.FindByEmailAsync(email).GetAwaiter().GetResult() is not null) return;

        ApplicationUser user = new()
        {
            UserName = email,
            Email = email,
            FirstName = "Clinic",
            LastName = lastName,
            EmailConfirmed = true
        };

        var result = _userManager.CreateAsync(user, password).GetAwaiter().GetResult();
        if (result.Succeeded)
            _userManager.AddToRoleAsync(user, role).GetAwaiter().GetResult();
    }

}
