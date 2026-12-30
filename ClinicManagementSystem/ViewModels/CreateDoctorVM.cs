using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicManagementSystem.ViewModels;

public class CreateDoctorVM
{
    // User Data
    [Required(ErrorMessage = "The {0} field is required."), 
    Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;


    [Required(ErrorMessage = "The {0} field is required."), 
    Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;


    [Required(ErrorMessage = "The {0} field is required."), 
    EmailAddress(ErrorMessage = "Please enter a valid email address."), 
    Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;


    [Required(ErrorMessage = "The {0} field is required."), 
    Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;


    // Doctor Data

    [AllowedValues(ClinicShifts.Morning, ClinicShifts.Evening, ErrorMessage = "Please select a shift.")]
    [Display(Name = "Working hours")]
    public string? WorkingHours { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Specialty")]
    public int SpecialtyId { get; set; }

    [ValidateNever]
     public IEnumerable<Specialty> specialties { get; set; }
       = Enumerable.Empty<Specialty>();
}
