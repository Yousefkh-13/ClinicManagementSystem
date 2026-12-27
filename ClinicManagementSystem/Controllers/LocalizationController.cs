using Microsoft.AspNetCore.Localization;

namespace ClinicManagementSystem.Controllers
{
    public class LocalizationController : Controller
    {

        // GET: /Localization/SetLanguage
        //[HttpPost]
        [HttpPost("/Localization/SetLanguage")]
        [ValidateAntiForgeryToken]
        public IActionResult SetLanguage(string culture, string returnUrl = "/")
        {
            if (culture != "ar") culture = "en";

            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("en", culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });

            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
        }
    }
}

