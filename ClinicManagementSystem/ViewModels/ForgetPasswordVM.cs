using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class ForgetPasswordVM
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
