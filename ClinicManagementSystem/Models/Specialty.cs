namespace ClinicManagementSystem.Models
{
    public class Specialty
    {
        public int Id { get; set; }


        [Required(ErrorMessage = "The {0} field is required."), MaxLength(100)]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;


        [Required(ErrorMessage = "The {0} field is required.")]
        [Display(Name = "Checkup Price")]
        public decimal CheckupPrice { get; set; }
        
        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        // Navigation property
        public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();

    }
}
