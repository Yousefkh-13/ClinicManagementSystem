using ClinicManagementSystem.Areas.PatientPortal.ViewModels;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class SpecialtiesController(IRepository<Specialty> specialties) : PortalController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await specialties.Get(s => s.IsActive, tracked: false).OrderBy(s => s.Name)
            .Select(s => new SpecialtyVM(s.Id, IsArabic && s.NameAr != null ? s.NameAr : s.Name, s.CheckupPrice)).ToListAsync(ct));
}
