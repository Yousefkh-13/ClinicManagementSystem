namespace ClinicManagementSystem.Models
{
    public class MedicalRecord
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Symptoms")]
        public string Symptoms { get; set; } = string.Empty;

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Diagnosis")]
        public string Diagnosis { get; set; } = string.Empty;

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Prescription")]
        public string Prescription { get; set; } = string.Empty;

        [Display(Name = "Doctor notes")]
        public string? DoctorNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Foreign Key
        public int AppointmentId { get; set; }
        [ForeignKey("AppointmentId")]

        // Navigation property
        public Appointment Appointment { get; set; } = null!;
    }
}
