using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicManagementSystem.ViewModels;

public class UpdatePatientVM
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "First Name")]
    public string FName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Last Name")]
    public string LName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "National ID")]
    public string NationalId { get; set; } = string.Empty;

    [Required]
    [Phone]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [Range(0, 100)]
    public int Age { get; set; }

    [Required]
    public string Gender { get; set; } = string.Empty;

}
