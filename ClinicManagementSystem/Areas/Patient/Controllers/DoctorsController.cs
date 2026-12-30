using ClinicManagementSystem.Areas.PatientPortal.ViewModels;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class DoctorsController(IRepository<Doctor> doctors, IRepository<Specialty> specialties) : PortalController
{
    [HttpGet]
    public async Task<IActionResult> Index(int? specialtyId, string? search, CancellationToken ct)
    {
        var options = await specialties.Get(s => s.IsActive, tracked: false).OrderBy(s => s.Name)
            .Select(s => new SpecialtyVM(s.Id, IsArabic && s.NameAr != null ? s.NameAr : s.Name, s.CheckupPrice)).ToListAsync(ct);
        var query = doctors.Get(tracked: false);
        if (specialtyId.HasValue) query = query.Where(d => d.SpecialtyId == specialtyId);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(d => d.Specialty.Name.Contains(search) ||
            (d.Specialty.NameAr != null && d.Specialty.NameAr.Contains(search)) ||
                (d.User.FirstName + " " + d.User.LastName).Contains(search));
        return View(new DirectoryVM(options, await Cards(query).ToListAsync(ct), specialtyId, search));
    }
}
