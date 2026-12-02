
namespace ClinicManagementSystem.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [MaxLength(200)]
        public string? WorkingHours { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Foreign Keys
        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; } = null!;

        public int SpecialtyId { get; set; }
        [ForeignKey("SpecialtyId")]
        public Specialty Specialty { get; set; } = null!;

        // Navigation Property
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
