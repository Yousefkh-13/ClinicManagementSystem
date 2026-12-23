using ClinicManagementSystem.Areas.PatientPortal.ViewModels;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class HomeController(UserManager<ApplicationUser> users,
    IRepository<Models.Patient> patients, IRepository<Appointment> appointments)
    : PatientAccountController(users, patients)
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var id = (await ProfileAsync(ct)).PatientId;
        if (id is not > 0) return View(new DashboardVM(null, 0, 0, 0));

        var now = DateTime.Now;
        var mine = appointments.Get(a => a.PatientId == id, tracked: false, ignoreFilters: true);
        var upcoming = mine.Where(a => a.AppointmentDate > now &&
            a.AppointmentStatus == AppointmentConstants.Scheduled);
        var next = await Visits(upcoming.OrderBy(a => a.AppointmentDate)).FirstOrDefaultAsync(ct);
        return View(new DashboardVM(next, await upcoming.CountAsync(ct),
            await mine.CountAsync(a => a.AppointmentStatus == AppointmentConstants.Completed, ct),
            await mine.CountAsync(a => a.AppointmentStatus == AppointmentConstants.Cancelled, ct)));
    }
}
