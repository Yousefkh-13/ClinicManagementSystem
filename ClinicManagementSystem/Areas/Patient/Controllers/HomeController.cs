using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using ClinicManagementSystem.Data;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class HomeController(ApplicationDbContext db, IRepository<Appointment> appointments) : PortalController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var id = await ProfileIdAsync(db, ct);
        if (id is not > 0) return View(new DashboardVM(null, 0, 0));

        var now = DateTime.Now;
        var mine = appointments.Get(a => a.PatientId == id, tracked: false, ignoreFilters: true);
        var upcoming = mine.Where(a => a.AppointmentDate > now &&
            a.AppointmentStatus == AppointmentConstants.Scheduled);
        var next = await Visits(upcoming.OrderBy(a => a.AppointmentDate)).FirstOrDefaultAsync(ct);
        return View(new DashboardVM(next, await upcoming.CountAsync(ct),
            await mine.CountAsync(a => a.AppointmentDate <= now, ct)));
    }
}
