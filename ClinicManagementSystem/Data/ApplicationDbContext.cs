using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace ClinicManagementSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        //replaced User with ApplicationUser
        //public DbSet<User> Users { get; set; }

        public DbSet<Specialty> Specialties { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Patient> Patients { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<MedicalRecord> MedicalRecords { get; set; }
        public DbSet<ApplicationUserOTP> ApplicationUserOTPs { get; set; }
        
        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //    base.OnModelCreating(modelBuilder);

        //    // Apply configurations from the assembly containing the ApplicationDbContext
        //    modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        //}

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);

            optionsBuilder.UseSqlServer("Server=db86857.public.databaseasp.net; Database=db86857; User Id=db86857; " +
                "Password=4s-XkH3=?wC8; Encrypt=True; TrustServerCertificate=True; MultipleActiveResultSets=True;");
        }
    }
}