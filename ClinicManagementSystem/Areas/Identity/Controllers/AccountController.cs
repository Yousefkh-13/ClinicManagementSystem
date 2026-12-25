using ClinicManagementSystem.Helpers;
using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;

namespace ClinicManagementSystem.Areas.Identity.Controllers
{
    [Area(AreaConstants.IDENTITY_CONSTANT)]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IRepository<ApplicationUserOTP> _applicationUserOTPRepository;
        private readonly IEmailSender _emailSender;
        private readonly PasswordResetCookieHelper _passwordResetCookieHelper;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IRepository<ApplicationUserOTP> applicationUserOTPRepository,
            IEmailSender emailSender,
            PasswordResetCookieHelper passwordResetCookieHelper)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _applicationUserOTPRepository = applicationUserOTPRepository;
            _emailSender = emailSender;
            _passwordResetCookieHelper = passwordResetCookieHelper;
        }

        private async Task<IActionResult?> RedirectIfAuthenticatedAsync()
        {
            if (User.Identity is { IsAuthenticated: true })
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser is not null)
                {
                    return await RedirectBasedOnRoleAsync(currentUser);
                }
            }

            return null;
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM registerVM)
        {
            if (!ModelState.IsValid)
                return View(registerVM);

            ApplicationUser user = registerVM.Adapt<ApplicationUser>();

            var result = await _userManager.CreateAsync(user, registerVM.Password);

            if (!result.Succeeded)
            {

                foreach (var item in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, item.Description);
                }
                return View(registerVM);
            }
            
            var roleResult = await _userManager.AddToRoleAsync(user, RoleConstants.PATIENT_ROLE);
            if (!roleResult.Succeeded) 
            {
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(string.Empty, "Failed to create account, please try again");
                return View(registerVM);
            }

            {
                //Generate email confirmation token
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = Url.Action(nameof(Confirm), ControllerConstants.ACCOUNT_CONTROLLER, new { area = AreaConstants.IDENTITY_CONSTANT, user.Id, token }, Request.Scheme);
                string body = $"<h1>Please confirm your account by clicking <b><a href='{link}'>here</a></b></h1>";
                await _emailSender.SendEmailAsync(user.Email!, "Confirm Your Account", body);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Account created successfully, please verify your account";
            return RedirectToAction(nameof(Login));
        }

        public async Task<IActionResult> Confirm(string id, string token)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user is null)
                return NotFound();

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
                TempData[NotificationConstants.ERROR_NOTIFICATION] = String.Join(", ", result.Errors.Select(e => e.Description));
            else
            {
                TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Email confirmed, you can now login";
            }
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> ResendConfirmation()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(ResendEmailConfirmationVM resendEmailConfirmationVM)
        {
            if (!ModelState.IsValid)
                return View(resendEmailConfirmationVM);

            var user = await _userManager.FindByEmailAsync(resendEmailConfirmationVM.Email);

            if (user is null)
            {
                ModelState.AddModelError(nameof(ResendEmailConfirmationVM.Email), "Invalid Email");
                return View(resendEmailConfirmationVM);
            }

            if (user.EmailConfirmed)
            {
                ModelState.AddModelError(nameof(ResendEmailConfirmationVM.Email), "Email already confirmed");
                return View(resendEmailConfirmationVM);
            }

            // 1. generate new token
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            // 2. generate link
            var link = Url.Action(
                nameof(Confirm),
                ControllerConstants.ACCOUNT_CONTROLLER,
                new { area = AreaConstants.IDENTITY_CONSTANT, user.Id, token },
                Request.Scheme);

            // 3. generate new body
            string body = $"<h1>Please confirm your account by clicking <b><a href='{link}'>here</a></b></h1>";

            // 4. send email
            await _emailSender.SendEmailAsync(user.Email!, "Confirm Your Account", body);

            // 5. redirect to login
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Confirmation email sent successfully, please verify your account";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> Login()
        {
            if (User.Identity is { IsAuthenticated: true })
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser is not null)
                {
                    return await RedirectBasedOnRoleAsync(currentUser);
                }
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM loginVM)
        {
            if (!ModelState.IsValid)
                return View(loginVM);

            var user = await _userManager.FindByNameAsync(loginVM.UserNameOrEmail) ??
                       await _userManager.FindByEmailAsync(loginVM.UserNameOrEmail);

            if (user is null)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), "Invalid User Name or Email");
                ModelState.AddModelError(nameof(LoginVM.Password), "Invalid Password");
                return View(loginVM);
            }

            var signInResult = await _signInManager.PasswordSignInAsync(user, loginVM.Password, loginVM.RememberMe, lockoutOnFailure: true);

            if (signInResult.IsLockedOut)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), "Too many failed attempts, please try again later");
                return View(loginVM);
            }

            if (signInResult.IsNotAllowed)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), "Verify your account");
                return View(loginVM);
            }

            if (!signInResult.Succeeded)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), "Invalid User Name or Email");
                ModelState.AddModelError(nameof(LoginVM.Password), "Invalid Password");
                return View(loginVM);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = $"Welcome Back {user.FirstName} {user.LastName}";
            return await RedirectBasedOnRoleAsync(user);

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Logout successfully";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> ForgetPassword()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordVM forgetPasswordVM, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return View(forgetPasswordVM);

            var user = await _userManager.FindByEmailAsync(forgetPasswordVM.Email);

            if (user is null)
            {
                ModelState.AddModelError(nameof(ForgetPasswordVM.Email), "Invalid Email");
                return View(forgetPasswordVM);
            }

            //string otp = new Random().Next(1000, 9999).ToString();
            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            await _applicationUserOTPRepository.CreateAsync(new()
            {
                ApplicationUserId = user.Id,
                OTP = otp,
            }, ct);
            await _applicationUserOTPRepository.CommitAsync(ct);

            string body = $"<h1>Your otp number is: {otp}. don't share it.</h1>";
            await _emailSender.SendEmailAsync(user.Email!, "Reset your account", body);

            TempData["RedirectToValidateOTP"] = Guid.NewGuid();
            //Response.Cookies.Append("userId", user.Id);

            _passwordResetCookieHelper.Delete(CookieConstants.RESET_COOKIE);
            _passwordResetCookieHelper.Write(CookieConstants.OTP_COOKIE, user.Id);

            return RedirectToAction(nameof(ValidateOTP));
        }

        [HttpGet]
        public async Task<IActionResult> ValidateOTP()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            if (TempData["RedirectToValidateOTP"] is null)
                return NotFound();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidateOTP(ValidateOTPVM validateOTP)
        {
            if (!ModelState.IsValid)
                return View(validateOTP);

            //var userId = Request.Cookies["userId"];
            //if (userId is null) return NotFound();

            var userId = _passwordResetCookieHelper.Read(CookieConstants.OTP_COOKIE);
            if (userId is null) return RedirectToAction(nameof(ForgetPassword));

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return NotFound();

            if (await _userManager.IsLockedOutAsync(user))
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = "Too many failed attempts, please try again later";
                TempData["RedirectToValidateOTP"] = Guid.NewGuid();
                return RedirectToAction(nameof(ValidateOTP));
            }

            var otpInDB = _applicationUserOTPRepository
                .Get(e => e.ApplicationUserId == userId && !e.IsUsed && e.ValidTo >= DateTime.UtcNow)
                .OrderBy(e => e.CreateAt)
                .LastOrDefault();

            if (otpInDB is null || otpInDB.OTP is null || validateOTP.OTP != otpInDB.OTP)
            {
                await _userManager.AccessFailedAsync(user);

                TempData[NotificationConstants.ERROR_NOTIFICATION] = $"Invalid OTP";

                TempData["RedirectToValidateOTP"] = Guid.NewGuid();
                return RedirectToAction(nameof(ValidateOTP));
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = $"Change your password";
            otpInDB.IsUsed = true;
            await _applicationUserOTPRepository.CommitAsync();

            await _userManager.ResetAccessFailedCountAsync(user);
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            _passwordResetCookieHelper.Delete(CookieConstants.OTP_COOKIE);
            _passwordResetCookieHelper.Write(CookieConstants.RESET_COOKIE, $"{user.Id}|{resetToken}");

            return RedirectToAction(nameof(NewPassword));
        }

        [HttpGet]
        public async Task<IActionResult> NewPassword()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            //var userId = Request.Cookies["userId"];
            //if (string.IsNullOrEmpty(userId))
            //    return RedirectToAction(nameof(ForgetPassword));

            if (_passwordResetCookieHelper.Read(CookieConstants.RESET_COOKIE) is null)
                return RedirectToAction(nameof(ForgetPassword));

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewPassword(NewPasswordVM newPasswordVM)
        {
            if (!ModelState.IsValid)
                return View(newPasswordVM);

            //var userId = Request.Cookies["userId"];
            //if (userId is null) return NotFound();

            //var user = await _userManager.FindByIdAsync(userId);

            var parts = _passwordResetCookieHelper.Read(CookieConstants.RESET_COOKIE)?.Split('|', 2);
            if (parts is not { Length: 2 }) return RedirectToAction(nameof(ForgetPassword));

            var user = await _userManager.FindByIdAsync(parts[0]);


            if (user is null) return NotFound();

            //DELETE var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            //var result = await _userManager.ResetPasswordAsync(user, token, newPasswordVM.Password);

            var result = await _userManager.ResetPasswordAsync(user, parts[1], newPasswordVM.Password);


            if (!result.Succeeded)
            {
                foreach (var item in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, item.Description);
                }
                return View(newPasswordVM);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = $"Password successfully changed";

            //Response.Cookies.Delete("userId");
            _passwordResetCookieHelper.Delete(CookieConstants.RESET_COOKIE);

            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        private async Task<IActionResult> RedirectBasedOnRoleAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains(RoleConstants.ADMIN_ROLE) || roles.Contains(RoleConstants.RECEPTIONIST_ROLE))
            {
                return RedirectToAction(nameof(Index), ControllerConstants.HOME_CONTROLLER, new { area = AreaConstants.ADMIN_CONSTANT });
            }

            if (roles.Contains(RoleConstants.DOCTOR_ROLE))
            {
                return RedirectToAction("Index", "Appointments", new { area = AreaConstants.DOCTOR_CONSTANT });
            }

            return RedirectToAction("Index", "Home", new { area = AreaConstants.PATIENT_CONSTANT });
        }
    }
}


