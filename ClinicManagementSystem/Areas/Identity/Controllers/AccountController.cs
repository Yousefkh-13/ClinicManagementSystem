using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Resources;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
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
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly IRepository<Patient> _patientRepository;


        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IRepository<ApplicationUserOTP> applicationUserOTPRepository,
            IEmailSender emailSender,
            PasswordResetCookieHelper passwordResetCookieHelper,
            IStringLocalizer<SharedResource> localizer,
            IRepository<Patient> patientRepository
            )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _applicationUserOTPRepository = applicationUserOTPRepository;
            _emailSender = emailSender;
            _passwordResetCookieHelper = passwordResetCookieHelper;
            _localizer = localizer;
            _patientRepository = patientRepository;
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
        [EnableRateLimiting(RateLimitConstants.REGISTER_POLICY)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM registerVM)
        {            
            // Validate existing patient information if the user indicates they are an existing patient
            if (registerVM.IsExistingPatient &&
                (string.IsNullOrWhiteSpace(registerVM.NationalId) || string.IsNullOrWhiteSpace(registerVM.Phone)))
                ModelState.AddModelError(string.Empty, _localizer["Enter your national ID and phone number."]);

            if (!ModelState.IsValid)
                return View(registerVM);

            ApplicationUser user = registerVM.Adapt<ApplicationUser>();

            var result = await _userManager.CreateAsync(user, registerVM.Password);

            if (!result.Succeeded)
            {

                foreach (var item in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, _localizer[item.Description]);
                }
                return View(registerVM);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, RoleConstants.PATIENT_ROLE);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(string.Empty, _localizer["Failed to create account, please try again"]);
                return View(registerVM);
            }

            // If the user is an existing patient, attempt to find the patient record and add a claim for pending patient ID
            if (registerVM.IsExistingPatient)
            {
                var nationalId = registerVM.NationalId!.Trim();
                var phone = registerVM.Phone!.Trim();
                var patient = _patientRepository.GetOne(p => p.NationalId == nationalId && p.Phone == phone, tracked: false);

                if (patient is not null)
                    await _userManager.AddClaimAsync(user, new Claim(PatientClaimConstants.PENDING_PATIENT_ID, patient.Id.ToString()));
            }

            {
                //Generate email confirmation token
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = Url.Action(nameof(Confirm), ControllerConstants.ACCOUNT_CONTROLLER, new { area = AreaConstants.IDENTITY_CONSTANT, user.Id, token }, Request.Scheme);
                string body = $"<h1 dir='auto'>{_localizer["Please confirm your account by clicking"]} <b><a href='{link}'>{_localizer["here"]}</a></b></h1>";
                await _emailSender.SendEmailAsync(user.Email!, _localizer["Confirm Your Account"].Value, body);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Account created successfully, please verify your account"].Value;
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
                await ActivatePatientLinkAsync(user);
                TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Email confirmed, you can now login"].Value;
            }
            return RedirectToAction(nameof(Login));
        }

        // If the user has a pending patient ID claim,
        // this method will activate the patient link by adding a patient ID claim and a records locked claim,
        // and removing the pending patient ID claim.
        private async Task ActivatePatientLinkAsync(ApplicationUser user)
        {
            var pending = (await _userManager.GetClaimsAsync(user))
                .FirstOrDefault(c => c.Type == PatientClaimConstants.PENDING_PATIENT_ID);
            if (pending is null) return;

            var link = new Claim(PatientClaimConstants.PATIENT_ID, pending.Value);
            var owners = await _userManager.GetUsersForClaimAsync(link);

            if (owners.Count == 0)
                await _userManager.AddClaimsAsync(user, [link, new Claim(PatientClaimConstants.RECORDS_LOCKED, "true")]);

            await _userManager.RemoveClaimAsync(user, pending);
        }

        [HttpGet]
        public async Task<IActionResult> ResendConfirmation()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            return View();
        }

        [HttpPost]
        [EnableRateLimiting(RateLimitConstants.AUTH_POLICY)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(ResendEmailConfirmationVM resendEmailConfirmationVM)
        {
            if (!ModelState.IsValid)
                return View(resendEmailConfirmationVM);

            var user = await _userManager.FindByEmailAsync(resendEmailConfirmationVM.Email);

            // If the user is not found or the email is already confirmed,
            // we don't reveal this information to the user for security reasons.
            if (user is not null && !user.EmailConfirmed)
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = Url.Action(nameof(Confirm), ControllerConstants.ACCOUNT_CONTROLLER,
                    new { area = AreaConstants.IDENTITY_CONSTANT, user.Id, token }, Request.Scheme);
                string body = $"<h1 dir='auto'>{_localizer["Please confirm your account by clicking"]} <b><a href='{link}'>{_localizer["here"]}</a></b></h1>";
                await _emailSender.SendEmailAsync(user.Email!, _localizer["Confirm Your Account"].Value, body);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["If this email needs confirmation, we sent you a link"].Value;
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
        [EnableRateLimiting(RateLimitConstants.AUTH_POLICY)]
        public async Task<IActionResult> Login(LoginVM loginVM)
        {
            if (!ModelState.IsValid)
                return View(loginVM);

            var user = await _userManager.FindByNameAsync(loginVM.UserNameOrEmail) ??
                       await _userManager.FindByEmailAsync(loginVM.UserNameOrEmail);

            if (user is null)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), _localizer["Invalid User Name or Email"]);
                ModelState.AddModelError(nameof(LoginVM.Password), _localizer["Invalid Password"]);
                return View(loginVM);
            }

            var signInResult = await _signInManager.PasswordSignInAsync(user, loginVM.Password, loginVM.RememberMe, lockoutOnFailure: true);

            if (signInResult.IsLockedOut)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), _localizer["Too many failed attempts, please try again later"]);
                return View(loginVM);
            }

            if (signInResult.IsNotAllowed)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), _localizer["Verify your account"]);
                return View(loginVM);
            }

            if (!signInResult.Succeeded)
            {
                ModelState.AddModelError(nameof(LoginVM.UserNameOrEmail), _localizer["Invalid User Name or Email"]);
                ModelState.AddModelError(nameof(LoginVM.Password), _localizer["Invalid Password"]);
                return View(loginVM);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Welcome Back {0} {1}", user.FirstName, user.LastName].Value;
            return await RedirectBasedOnRoleAsync(user);

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Logout successfully"].Value;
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
        [EnableRateLimiting(RateLimitConstants.AUTH_POLICY)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordVM forgetPasswordVM, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return View(forgetPasswordVM);

            var user = await _userManager.FindByEmailAsync(forgetPasswordVM.Email);

            if (user is null)
            {
                TempData["RedirectToValidateOTP"] = Guid.NewGuid();
                _passwordResetCookieHelper.Delete(CookieConstants.RESET_COOKIE);
                _passwordResetCookieHelper.Write(CookieConstants.OTP_COOKIE, Guid.NewGuid().ToString());
                return RedirectToAction(nameof(ValidateOTP));

            }

            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            await _applicationUserOTPRepository.CreateAsync(new()
            {
                ApplicationUserId = user.Id,
                OTP = otp,
            }, ct);
            await _applicationUserOTPRepository.CommitAsync(ct);

            string body = $"<h1 dir='auto'>{_localizer["Your OTP number is: {0}. Don't share it.", otp]}</h1>";
            await _emailSender.SendEmailAsync(user.Email!, _localizer["Reset your account"].Value, body);

            TempData["RedirectToValidateOTP"] = Guid.NewGuid();

            _passwordResetCookieHelper.Delete(CookieConstants.RESET_COOKIE);
            _passwordResetCookieHelper.Write(CookieConstants.OTP_COOKIE, user.Id);

            return RedirectToAction(nameof(ValidateOTP));
        }

        [HttpGet]
        public async Task<IActionResult> ValidateOTP()
        {
            var redirect = await RedirectIfAuthenticatedAsync();
            if (redirect is not null) return redirect;

            if (TempData["RedirectToValidateOTP"] is null &&
                _passwordResetCookieHelper.Read(CookieConstants.OTP_COOKIE) is null)
                return NotFound();

            return View();

        }

        [HttpPost]
        [EnableRateLimiting(RateLimitConstants.AUTH_POLICY)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidateOTP(ValidateOTPVM validateOTP)
        {
            if (!ModelState.IsValid)
                return View(validateOTP);

            var userId = _passwordResetCookieHelper.Read(CookieConstants.OTP_COOKIE);
            if (userId is null) return RedirectToAction(nameof(ForgetPassword));

            var user = await _userManager.FindByIdAsync(userId);

            if (user is null || await _userManager.IsLockedOutAsync(user))
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Invalid OTP"].Value;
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

                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Invalid OTP"].Value;

                TempData["RedirectToValidateOTP"] = Guid.NewGuid();
                return RedirectToAction(nameof(ValidateOTP));
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Change your password"].Value;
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

            var parts = _passwordResetCookieHelper.Read(CookieConstants.RESET_COOKIE)?.Split('|', 2);
            if (parts is not { Length: 2 }) return RedirectToAction(nameof(ForgetPassword));

            var user = await _userManager.FindByIdAsync(parts[0]);


            if (user is null) return NotFound();

            var result = await _userManager.ResetPasswordAsync(user, parts[1], newPasswordVM.Password);


            if (!result.Succeeded)
            {
                foreach (var item in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, _localizer[item.Description]);
                }
                return View(newPasswordVM);
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Password successfully changed"].Value;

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


