using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using ClinicManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

[Area(AreaConstants.PATIENT_CONSTANT)]
[Authorize(Roles = RoleConstants.PATIENT_ROLE)]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class PortalController : Controller
{
    protected const string ProfileClaim = "clinic:patient-id";
    protected string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Missing account identifier.");

    // Read the server-side Identity link on each request, even before cookie renewal.
    // Never infer ownership from contact details or the appointment creator.
    protected async Task<int?> ProfileIdAsync(ApplicationDbContext db, CancellationToken ct)
    {
        var account = AccountId;
        var links = await db.UserClaims.AsNoTracking()
            .Where(c => c.UserId == account && c.ClaimType == ProfileClaim)
            .Select(c => c.ClaimValue).Take(2).ToListAsync(ct);

        if (links.Count == 0) return null;
        if (links.Count != 1 || !int.TryParse(links[0], out int id) || id <= 0)
            return 0; // Invalid links must not create another profile.

        // A deleted file or a link shared by different accounts requires staff review.
        var value = id.ToString();
        if (!await db.Patients.AnyAsync(p => p.Id == id, ct) ||
            await db.UserClaims.AnyAsync(c => c.ClaimType == ProfileClaim &&
                c.ClaimValue == value && c.UserId != account, ct))
            return 0;

        return id;
    }

    protected static IQueryable<DoctorVM> Cards(IQueryable<Doctor> doctors) =>
        doctors.Where(d => !d.IsDeleted && d.Specialty.IsActive)
            .OrderBy(d => d.User.FirstName).ThenBy(d => d.User.LastName)
            .Select(d => new DoctorVM(d.Id, d.User.FirstName + " " + d.User.LastName,
                d.Specialty.Name, d.Specialty.CheckupPrice, d.WorkingHours));

    protected static IQueryable<VisitVM> Visits(IQueryable<Appointment> appointments) =>
        appointments.Select(a => new VisitVM(a.Id, a.AppointmentDate, a.AppointmentStatus,
            a.Doctor.User.FirstName + " " + a.Doctor.User.LastName, a.Doctor.Specialty.Name,
            a.CreatedByUser.FirstName + " " + a.CreatedByUser.LastName, a.MedicalRecord != null));
}
