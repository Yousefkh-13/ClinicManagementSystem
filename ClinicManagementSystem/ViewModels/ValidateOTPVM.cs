using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels;

public class ValidateOTPVM
{
    
    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "OTP")]
    public string OTP { get; set; } = string.Empty;
}
