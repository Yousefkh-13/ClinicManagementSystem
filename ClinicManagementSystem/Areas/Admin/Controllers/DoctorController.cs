using ClinicManagementSystem.Repositories.IRepositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = RoleConstants.ADMIN_ROLE)]
public class DoctorController : Controller
{
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Specialty> _specialtyRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    public DoctorController
        (
            IRepository<Doctor> doctorRepository,
            IRepository<Specialty> specialtyRepository,
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender)
    {
        _doctorRepository = doctorRepository;
        _specialtyRepository = specialtyRepository;
        _userManager = userManager;
        _emailSender = emailSender;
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
        return View(new CreateDoctorVM()
        {
            specialties = specialties
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateDoctorVM createDoctorVM, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        var user = new ApplicationUser()
        {
            FirstName = createDoctorVM.FirstName,
            LastName = createDoctorVM.LastName,
            Email = createDoctorVM.Email,
            UserName = createDoctorVM.Email
        };

        var userResult = await _userManager.CreateAsync(user, createDoctorVM.Password);


        if (!userResult.Succeeded)
        {
            foreach (var item in userResult.Errors)
                ModelState.AddModelError(string.Empty, item.Description);

            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        await _userManager.AddToRoleAsync(user, RoleConstants.DOCTOR_ROLE);

        var doctor = new Doctor()
        {
            UserId = user.Id,
            WorkingHours = createDoctorVM.WorkingHours,
            SpecialtyId = createDoctorVM.SpecialtyId
        };

        var doctorResult = await _doctorRepository.CreateAsync(doctor, ct);

        if (!doctorResult)
        {
            var deleteResult = await _userManager.DeleteAsync(user);

            if (!deleteResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty,
                    "Doctor creation failed, and User deletion failed.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Doctor creation failed.");
            }

            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }

        TempData["success"] = "Doctor Created Successfully";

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

        await _emailSender.SendEmailAsync(user.Email!,"Activate Your Doctor Account", body);

        await _doctorRepository.CommitAsync(ct);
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

        var updateDoctorVM = new UpdateDoctorVM()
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

        // Update User Data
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

        // Update Doctor Data
        doctor.WorkingHours = updateDoctorVM.WorkingHours;
        doctor.SpecialtyId = updateDoctorVM.SpecialtyId;

        await _doctorRepository.CommitAsync();

        TempData["success"] = "Doctor Updated Successfully";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var doctor = _doctorRepository.Get()
            .FirstOrDefault(d => d.Id == id);

        if (doctor == null)
            return NotFound();

        doctor.IsDeleted = true;

        await _doctorRepository.CommitAsync();

        TempData["success"] = "Doctor Deleted Successfully";

        return RedirectToAction(nameof(Index));
    }
}
