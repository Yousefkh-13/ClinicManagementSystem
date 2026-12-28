using Microsoft.AspNetCore.Authorization;
using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = RoleConstants.ADMIN_ROLE)]
public class DoctorController : Controller
{
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Specialty> _specialtyRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly IRepository<Patient> _patientRepository;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public DoctorController(
        IRepository<Doctor> doctorRepository,
        IRepository<Specialty> specialtyRepository,
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        IRepository<Patient> patientRepository,
        IStringLocalizer<SharedResource> localizer
        )
    {
        _doctorRepository = doctorRepository;
        _specialtyRepository = specialtyRepository;
        _userManager = userManager;
        _emailSender = emailSender;
        _patientRepository = patientRepository;
        _localizer = localizer;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var doctors = _doctorRepository
            .Get()
            .Include(d => d.Specialty)
            .Include(d => d.User);

        return View(doctors);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var specialties = _specialtyRepository.Get();
        return View(new CreateDoctorVM
        {
            specialties = specialties
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDoctorVM createDoctorVM, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        var user = new ApplicationUser
        {
            FirstName = createDoctorVM.FirstName,
            LastName = createDoctorVM.LastName,
            Email = createDoctorVM.Email,
            UserName = createDoctorVM.Email,
        };

        var userResult = await _userManager.CreateAsync(user, createDoctorVM.Password);
        if (!userResult.Succeeded)
        {
            foreach (var item in userResult.Errors)
                ModelState.AddModelError(string.Empty, item.Description);

            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, RoleConstants.DOCTOR_ROLE);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Failed to assign Doctor role."].Value;
            ModelState.AddModelError(string.Empty, _localizer["Failed to assign Doctor role."]);
            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        try
        {
            var doctor = new Doctor
            {
                UserId = user.Id,
                WorkingHours = createDoctorVM.WorkingHours,
                SpecialtyId = createDoctorVM.SpecialtyId
            };

            var doctorResult = await _doctorRepository.CreateAsync(doctor, ct);
            if (!doctorResult)
            {
                await _userManager.DeleteAsync(user);
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Doctor creation failed."].Value;
                ModelState.AddModelError(string.Empty, _localizer["Doctor creation failed."]);
                createDoctorVM.specialties = _specialtyRepository.Get();
                return View(createDoctorVM);
            }

            await _doctorRepository.CommitAsync(ct);
        }
        catch
        {
            await _userManager.DeleteAsync(user);
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An unexpected error occurred while creating the doctor."].Value;
            ModelState.AddModelError(string.Empty, _localizer["An unexpected error occurred while creating the doctor."]);
            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        try
        {
            await SendDoctorActivationEmailAsync(user);
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Doctor Created Successfully. Activation email sent."].Value;
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] =
                _localizer["Failed to send activation email."].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendActivationEmail(int id)
    {
        var doctor = _doctorRepository.Get()
            .Include(d => d.User)
            .FirstOrDefault(d => d.Id == id && !d.IsDeleted);

        if (doctor?.User is null || string.IsNullOrWhiteSpace(doctor.User.Email))
            return NotFound();

        if (doctor.User.EmailConfirmed)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["This doctor account is already activated."].Value;
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await SendDoctorActivationEmailAsync(doctor.User);
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Activation email resent successfully."].Value;
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Failed to resend activation email."].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Update(int id)
    {
        var doctor = _doctorRepository.Get()
            .Include(d => d.User)
            .FirstOrDefault(d => d.Id == id);

        if (doctor == null)
            return NotFound();

        var updateDoctorVM = new UpdateDoctorVM
        {
            Id = doctor.Id,
            FirstName = doctor.User.FirstName,
            LastName = doctor.User.LastName,
            Email = doctor.User.Email!,
            WorkingHours = doctor.WorkingHours,
            SpecialtyId = doctor.SpecialtyId,
            specialties = _specialtyRepository.Get()
        };

        return View(updateDoctorVM);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(UpdateDoctorVM updateDoctorVM)
    {
        if (!ModelState.IsValid)
        {
            updateDoctorVM.specialties = _specialtyRepository.Get();
            return View(updateDoctorVM);
        }

        var doctor = _doctorRepository.Get()
            .Include(d => d.User)
            .FirstOrDefault(d => d.Id == updateDoctorVM.Id);

        if (doctor == null)
            return NotFound();

        doctor.User.FirstName = updateDoctorVM.FirstName;
        doctor.User.LastName = updateDoctorVM.LastName;
        doctor.User.Email = updateDoctorVM.Email;
        doctor.User.UserName = updateDoctorVM.Email;

        var userResult = await _userManager.UpdateAsync(doctor.User);
        if (!userResult.Succeeded)
        {
            foreach (var item in userResult.Errors)
                ModelState.AddModelError(string.Empty, item.Description);

            updateDoctorVM.specialties = _specialtyRepository.Get();
            return View(updateDoctorVM);
        }

        try
        {
            doctor.WorkingHours = updateDoctorVM.WorkingHours;
            doctor.SpecialtyId = updateDoctorVM.SpecialtyId;

            await _doctorRepository.CommitAsync();
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Doctor Updated Successfully"].Value;
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An unexpected error occurred while updating the doctor."].Value;
            ModelState.AddModelError(string.Empty, _localizer["An unexpected error occurred while updating the doctor."]);
            updateDoctorVM.specialties = _specialtyRepository.Get();
            return View(updateDoctorVM);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var doctor = _doctorRepository.Get()
            .FirstOrDefault(d => d.Id == id);

        if (doctor == null)
            return NotFound();

        try
        {
            doctor.IsDeleted = true;
            await _doctorRepository.CommitAsync();
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Doctor Deleted Successfully"].Value;
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An unexpected error occurred while deleting the doctor."].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task SendDoctorActivationEmailAsync(ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = Url.Action(
            nameof(AccountController.Confirm),
            ControllerConstants.ACCOUNT_CONTROLLER,
            new
            {
                area = AreaConstants.IDENTITY_CONSTANT,
                id = user.Id,
                token
            },
            Request.Scheme
        );

        var body = $@"
            <h2>Welcome Doctor</h2>
            <p>Your account has been created.</p>
            <p>Please click the link below to activate your account and set your password.</p>
            <a href='{link}'>Activate Account</a>";

        await _emailSender.SendEmailAsync(user.Email!, _localizer["Activate Your Doctor Account"].Value, body);
    }

}