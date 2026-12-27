using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class ResendEmailConfirmationVM
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}
