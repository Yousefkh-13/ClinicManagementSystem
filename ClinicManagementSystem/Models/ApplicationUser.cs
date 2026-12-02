using Microsoft.AspNetCore.Identity;

namespace ClinicManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        // Navigation properties
        public Doctor? DoctorProfile { get; set; }
        public ICollection<Appointment> CreatedAppointments { get; set; } = new List<Appointment>();
    }
}
