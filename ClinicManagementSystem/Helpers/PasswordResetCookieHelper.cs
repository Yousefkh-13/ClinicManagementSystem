using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace ClinicManagementSystem.Helpers
{
    public class PasswordResetCookieHelper
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
        private readonly ITimeLimitedDataProtector _protector;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PasswordResetCookieHelper( IDataProtectionProvider dataProtectionProvider, IHttpContextAccessor httpContextAccessor)
        {
            _protector = dataProtectionProvider.CreateProtector("PasswordReset").ToTimeLimitedDataProtector();
            _httpContextAccessor = httpContextAccessor;
        }

        public void Write(string name, string value)
        {
            _httpContextAccessor.HttpContext!.Response.Cookies.Append(name, _protector.Protect(value, Lifetime), new CookieOptions
            {
                HttpOnly = true,  
                Secure = true, 
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                MaxAge = Lifetime
            });
        }
        public string? Read(string name)
        {
            var value = _httpContextAccessor.HttpContext!.Request.Cookies[name];
            if (string.IsNullOrEmpty(value)) return null;

            try { return _protector.Unprotect(value); }
            catch (CryptographicException) { return null; }
        }

        public void Delete(string name) => _httpContextAccessor.HttpContext!.Response.Cookies.Delete(name);

    }
}
