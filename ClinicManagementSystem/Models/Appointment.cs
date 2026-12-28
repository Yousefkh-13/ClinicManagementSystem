namespace ClinicManagementSystem.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Appointment Date")]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "The {0} field is required."), MaxLength(20)]
        [Display(Name = "Appointment Status")]
        public string AppointmentStatus { get; set; } = "Scheduled";

        [Display(Name = "Is Paid")]
        public bool IsPaid { get; set; } = false;


        // Foreign Keys

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Patient")]
        public int PatientId { get; set; }

        [ForeignKey("PatientId")]
        public Patient Patient { get; set; } = null!;

        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Doctor")]
        public int DoctorId { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor Doctor { get; set; } = null!;

        public string CreatedByUserId { get; set; } = string.Empty;

        [ForeignKey("CreatedByUserId")]
        public ApplicationUser CreatedByUser { get; set; } = null!;

        public string? UpdatedByUserId { get; set; }

        [ForeignKey("UpdatedByUserId")]
        public ApplicationUser? UpdatedByUser { get; set; }

        // Navigation Property 
        public MedicalRecord? MedicalRecord { get; set; }
    }
}
