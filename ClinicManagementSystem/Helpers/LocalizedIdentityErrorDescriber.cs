using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Helpers
{
    public class LocalizedIdentityErrorDescriber: IdentityErrorDescriber
    {
        private readonly IStringLocalizer<SharedResource> _localizer;
        public LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
        }
        private IdentityError Error(string code, string message, params object[] args) =>
            new() { Code = code, Description = _localizer[message, args].Value };

        public override IdentityError DuplicateUserName(string userName) =>
            Error(nameof(DuplicateUserName), "Username '{0}' is already taken.", userName);

        public override IdentityError DuplicateEmail(string email) =>
            Error(nameof(DuplicateEmail), "Email '{0}' is already taken.", email);

        public override IdentityError PasswordTooShort(int length) =>
            Error(nameof(PasswordTooShort), "Passwords must be at least {0} characters.", length);

        public override IdentityError PasswordRequiresDigit() =>
            Error(nameof(PasswordRequiresDigit), "Passwords must have at least one digit ('0'-'9').");

        public override IdentityError PasswordRequiresLower() =>
            Error(nameof(PasswordRequiresLower), "Passwords must have at least one lowercase ('a'-'z').");

        public override IdentityError PasswordRequiresUpper() =>
            Error(nameof(PasswordRequiresUpper), "Passwords must have at least one uppercase ('A'-'Z').");

        public override IdentityError PasswordMismatch() =>
            Error(nameof(PasswordMismatch), "Incorrect password.");

        public override IdentityError InvalidToken() =>
            Error(nameof(InvalidToken), "Invalid token.");

    }
    {

    }
}
