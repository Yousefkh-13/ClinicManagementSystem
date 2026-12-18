using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = RoleConstants.ADMIN_ROLE)]
public class DoctorController : Controller
{
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Specialty> _specialtyRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    public DoctorController
        (
            IRepository<Doctor> doctorRepository,
            IRepository<Specialty> specialtyRepository,
            UserManager<ApplicationUser> userManager
        )
    {
        _doctorRepository = doctorRepository;
        _specialtyRepository = specialtyRepository;
        _userManager = userManager;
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
        #region Without try and catch to check user deletion if doctor creation fails
        //var user = new ApplicationUser()
        //{
        //    FirstName = createDoctorVM.FirstName,
        //    LastName = createDoctorVM.LastName,
        //    Email = createDoctorVM.Email,
        //    UserName = createDoctorVM.Email
        //};

        //var userResult = await _userManager.CreateAsync(user, createDoctorVM.Password);


        //if (!userResult.Succeeded)
        //{
        //    foreach (var item in userResult.Errors)
        //        ModelState.AddModelError(string.Empty, item.Description);

        //    createDoctorVM.specialties = _specialtyRepository.Get();
        //    return View(createDoctorVM);
        //}

        //await _userManager.AddToRoleAsync(user, RoleConstants.DOCTOR_ROLE);

        //var doctor = new Doctor()
        //{
        //    UserId = user.Id,
        //    WorkingHours = createDoctorVM.WorkingHours,
        //    SpecialtyId = createDoctorVM.SpecialtyId
        //};

        //var doctorResult = await _doctorRepository.CreateAsync(doctor, ct);

        //if (!doctorResult)
        //{
        //    var deleteResult = await _userManager.DeleteAsync(user);

        //    if (!deleteResult.Succeeded)
        //    {
        //        ModelState.AddModelError(string.Empty,
        //            "Doctor creation failed, and User deletion failed.");
        //    }
        //    else
        //    {
        //        ModelState.AddModelError(string.Empty, "Doctor creation failed.");
        //    }

        //    createDoctorVM.specialties = _specialtyRepository.Get();
        //    return View(createDoctorVM);
        //}

        //TempData["success"] = "Doctor Created Successfully";
        //await _doctorRepository.CommitAsync(ct);
        //return RedirectToAction(nameof(Index));
        #endregion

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
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Failed to assign Doctor role.";
            ModelState.AddModelError(string.Empty, "Failed to assign Doctor role.");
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
                TempData[NotificationConstants.ERROR_NOTIFICATION] = "Doctor creation failed.";
                ModelState.AddModelError(string.Empty, "Doctor creation failed.");
                createDoctorVM.specialties = _specialtyRepository.Get();
                return View(createDoctorVM);
            }

            await _doctorRepository.CommitAsync(ct);
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Doctor Created Successfully";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await _userManager.DeleteAsync(user);
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "An unexpected error occurred while creating the doctor.";
            ModelState.AddModelError(string.Empty, "An unexpected error occurred while creating the doctor.");
            createDoctorVM.specialties = _specialtyRepository.Get();
            return View(createDoctorVM);
        }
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
        try
        {
            // Update Doctor Data
            doctor.WorkingHours = updateDoctorVM.WorkingHours;
            doctor.SpecialtyId = updateDoctorVM.SpecialtyId;

            await _doctorRepository.CommitAsync();
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Doctor Updated Successfully";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "An unexpected error occurred while updating the doctor.";
            ModelState.AddModelError(string.Empty, "An unexpected error occurred while updating the doctor.");
            updateDoctorVM.specialties = _specialtyRepository.Get();
            return View(updateDoctorVM);
        }
    }

    [HttpPost]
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
            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Doctor Deleted Successfully";
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "An unexpected error occurred while deleting the doctor.";
        }
        return RedirectToAction(nameof(Index));
    }
}