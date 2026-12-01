using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class ResendEmailConfirmationVM
{
    [Required]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}
