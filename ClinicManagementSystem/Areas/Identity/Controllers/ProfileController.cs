using ClinicManagementSystem.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.Identity.Controllers
{

    [Authorize]
    [Area(AreaConstants.IDENTITY_CONSTANT)]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public ProfileController(UserManager<ApplicationUser> userManager, IStringLocalizer<SharedResource> localizer)
        {
            _userManager = userManager;
            _localizer = localizer;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ApplicationUser applicationUser)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return NotFound();

            user.FirstName = applicationUser.FirstName;
            user.LastName = applicationUser.LastName;
            user.Email = applicationUser.Email;
            user.PhoneNumber = applicationUser.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = string.Join(", ", result.Errors.Select(e => e.Description));
                return View(user);
            }
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Profile updated successfully"].Value;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM changePasswordVM)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return NotFound();

            if (!ModelState.IsValid)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Please check password fields and try again."].Value;
                return View(nameof(Index), user);
            }

            var result = await _userManager.ChangePasswordAsync(user, changePasswordVM.OldPassword, changePasswordVM.NewPassword);

            if (!result.Succeeded)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An error occurred while changing the password."].Value;
                return View(nameof(Index), user);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Password changed successfully"].Value;
            return RedirectToAction(nameof(Index));
        }
    }

}

