using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class ValidateOTPVM
{
    //[Required]
    //[EmailAddress]
    //public string Email { get; set; } = string.Empty;
    [Required]
    public string OTP { get; set; } = string.Empty;
}
