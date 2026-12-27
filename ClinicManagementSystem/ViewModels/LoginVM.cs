using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class LoginVM
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Email or Username")]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}
