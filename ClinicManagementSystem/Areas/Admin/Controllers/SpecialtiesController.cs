using ClinicManagementSystem.Repositories;
using ClinicManagementSystem.Repositories.IRepositories;
using ClinicManagementSystem.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = RoleConstants.ADMIN_ROLE)]
public class SpecialtiesController : Controller
{
    private readonly IRepository<Specialty> _repository;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public SpecialtiesController(IRepository<Specialty> repository, 
        IStringLocalizer<SharedResource> localizer)
    {
        _repository = repository;
        _localizer = localizer;
    }


    [HttpGet]
    public IActionResult Index()
    {
        var specialties = _repository.Get();
        return View(specialties);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Specialty specialty, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(specialty);

        var checkName = _repository.GetOne(e => e.Name.ToLower().Trim() == specialty.Name.ToLower().Trim());
        if (checkName is not null)
        {
            ModelState.AddModelError("Name", _localizer["This specialty already exists."]);
            return View(specialty);
        }


        var result = await _repository.CreateAsync(specialty, ct);

        if (!result)
            return BadRequest();

        await _repository.CommitAsync(ct);
        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Specialty created successfully."].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Update(int id)
    {
        var specialty = _repository.GetOne(e => e.Id == id);

        if (specialty is null)
            return NotFound();

        return View(specialty);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, Specialty specialty, CancellationToken ct)
    {
        if (specialty is null)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(specialty);

        var checkName = _repository.GetOne(e =>
        e.Id != id &&
        e.Name.ToLower().Trim() == specialty.Name.ToLower().Trim());

        if (checkName is not null)
        {
            ModelState.AddModelError("Name", _localizer["This specialty already exists."]);
            return View(specialty);
        }



        var specialtyInDb = _repository.GetOne(e => e.Id == id);
        if (specialtyInDb is null)
            return NotFound();

        specialtyInDb.Name = specialty.Name.Trim();
        specialtyInDb.NameAr = specialty.NameAr?.Trim();

        specialtyInDb.CheckupPrice = specialty.CheckupPrice;
        specialtyInDb.IsActive = specialty.IsActive;

        await _repository.CommitAsync(ct);
        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Specialty updated successfully."].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id, CancellationToken ct)
    {
        var specialty = _repository.GetOne(e => e.Id == id);

        if (specialty is null)
            return NotFound();

        specialty.IsActive = !specialty.IsActive;

        await _repository.CommitAsync(ct);

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Specialty status updated successfully."].Value;

        return RedirectToAction(nameof(Index));
    }
}
