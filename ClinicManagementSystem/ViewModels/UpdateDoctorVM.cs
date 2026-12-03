using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicManagementSystem.ViewModels
{
    public class UpdateDoctorVM
    {
        public int Id { get; set; }
        // User Data
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Doctor Data
        public string? WorkingHours { get; set; }
        public int SpecialtyId { get; set; }

        [ValidateNever]
        public IEnumerable<Specialty> specialties { get; set; }
            = Enumerable.Empty<Specialty>();
    }
}
