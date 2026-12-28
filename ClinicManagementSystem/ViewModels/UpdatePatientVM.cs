using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicManagementSystem.ViewModels;

public class UpdatePatientVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "First Name")]
    public string FName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Last Name")]
    public string LName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required.")]
    [RegularExpression(@"^[0-9]{14}$", ErrorMessage = "Enter the 14 digits of your national ID.")]
    [Display(Name = "National ID")]
    public string NationalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required.")]
    [Range(0, 100, ErrorMessage = "{0} must be between {1} and {2}.")]
    [Display(Name = "Age")]
    public int Age { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Gender")]
    public string Gender { get; set; } = string.Empty;

}
