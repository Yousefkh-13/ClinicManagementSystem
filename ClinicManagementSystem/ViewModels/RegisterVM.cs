
namespace ClinicManagementSystem.ViewModels;

public class RegisterVM
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [MinLength(2, ErrorMessage = "{0} must be at least {1} characters.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    
    [Required(ErrorMessage = "The {0} field is required.")]
    [MinLength(2, ErrorMessage = "{0} must be at least {1} characters.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;


    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [DataType(DataType.EmailAddress)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    
    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;


    [Required(ErrorMessage = "The {0} field is required.")]
    [MinLength(6, ErrorMessage = "{0} must be at least {1} characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    
    [Required(ErrorMessage = "The {0} field is required.")]
    [Display(Name = "Confirm Password")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
