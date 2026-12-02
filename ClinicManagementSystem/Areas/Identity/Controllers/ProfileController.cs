using Microsoft.AspNetCore.Identity;

namespace ClinicManagementSystem.Areas.Identity.Controllers
{
    [Area(AreaConstants.IDENTITY_CONSTANT)]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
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
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Profile updated successfully";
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
                TempData[NotificationConstants.ERROR_NOTIFICATION] = "Please check password fields and try again.";
                return View(nameof(Index), user);
            }

            var result = await _userManager.ChangePasswordAsync(user, changePasswordVM.OldPassword, changePasswordVM.NewPassword);

            if (!result.Succeeded)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = String.Join(", ", result.Errors.Select(e => e.Description));
                return View(nameof(Index), user);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Password changed successfully";
            return RedirectToAction(nameof(Index));
        }
    }

}

