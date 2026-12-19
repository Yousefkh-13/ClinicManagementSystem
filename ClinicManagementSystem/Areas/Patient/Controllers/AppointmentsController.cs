using System.Data;
using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using ClinicManagementSystem.Data;
using Microsoft.Data.SqlClient;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class AppointmentsController(ApplicationDbContext db, IRepository<Appointment> appointments,
    IRepository<Doctor> doctors, ILogger<AppointmentsController> logger) : PortalController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var patientId = await ProfileIdAsync(db, ct);
        if (patientId is not > 0) return View(new HistoryVM([], []));

        var mine = appointments.Get(a => a.PatientId == patientId, tracked: false, ignoreFilters: true);
        var visits = await Visits(mine.OrderBy(a => a.AppointmentDate)).ToListAsync(ct);
        var now = DateTime.Now;
        return View(new HistoryVM(visits.Where(v => v.Date > now).ToList(),
            visits.Where(v => v.Date <= now).Reverse().ToList()));
    }

    private Task<DoctorVM?> DoctorAsync(int id, CancellationToken ct) =>
        Cards(doctors.Get(d => d.Id == id, tracked: false)).SingleOrDefaultAsync(ct);

    [HttpGet]
    public async Task<IActionResult> Create(int id, CancellationToken ct)
    {
        var doctor = await DoctorAsync(id, ct);
        if (doctor == null) return NotFound();

        var model = new BookingVM { Doctor = doctor };
        var patientId = await ProfileIdAsync(db, ct);
        if (patientId == 0) return Forbid();
        if (patientId == null)
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == AccountId, ct);
            model.Details = new PatientDetailsVM
            {
                FirstName = user.FirstName, LastName = user.LastName, Phone = user.PhoneNumber ?? ""
            };
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, BookingVM model, CancellationToken ct)
    {
        try
        {
            // Keep the profile lookup, slot check and both inserts in one transaction.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            model.Doctor = await DoctorAsync(id, ct);
            if (model.Doctor == null) return NotFound();

            var patientId = await ProfileIdAsync(db, ct);
            if (patientId == 0) return Forbid();
            if (patientId == null && model.Details == null)
                return RedirectToAction(nameof(Create), new { id });
            if (patientId != null) model.Details = null;

            if (model.Date is not DateTime date || date <= DateTime.Now ||
                date >= DateTime.MaxValue.AddMinutes(-1) || date.Ticks % TimeSpan.TicksPerMinute != 0)
                ModelState.AddModelError(nameof(model.Date), "Choose a future time in whole minutes.");
            if (!ModelState.IsValid) return View(model);

            var start = model.Date!.Value;
            var end = start.AddMinutes(1);
            if (await appointments.Get(a => a.DoctorId == id &&
                    a.AppointmentDate >= start && a.AppointmentDate < end &&
                    a.AppointmentStatus != AppointmentConstants.Cancelled, tracked: false).AnyAsync(ct))
            {
                ModelState.AddModelError(nameof(model.Date), "This time is already booked. Choose another time.");
                return View(model);
            }

            if (patientId == null)
            {
                var details = model.Details!;
                var nationalId = details.NationalId.Trim();
                if (await db.Patients.AnyAsync(p => p.NationalId == nationalId, ct))
                {
                    ModelState.AddModelError("Details.NationalId",
                        "Please contact reception to verify your existing patient file.");
                    return View(model);
                }

                var patient = new Models.Patient
                {
                    FName = details.FirstName.Trim(), LName = details.LastName.Trim(),
                    Phone = details.Phone.Trim(), Age = details.Age!.Value,
                    Gender = details.Gender, NationalId = nationalId
                };
                db.Patients.Add(patient);
                await db.SaveChangesAsync(ct);
                patientId = patient.Id;
                db.UserClaims.Add(new IdentityUserClaim<string>
                {
                    UserId = AccountId, ClaimType = ProfileClaim, ClaimValue = patient.Id.ToString()
                });
            }

            db.Appointments.Add(new Appointment
            {
                PatientId = patientId.Value, DoctorId = id, AppointmentDate = start,
                AppointmentStatus = AppointmentConstants.Scheduled, CreatedByUserId = AccountId
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 or 2601 or 2627 })
        {
            TempData["Notice"] = "The booking changed while you were submitting. Check your appointments and retry.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Notice"] = "Your appointment is confirmed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var patientId = await ProfileIdAsync(db, ct);
        if (patientId is not > 0) return NotFound();

        var now = DateTime.Now;
        var changed = await appointments.Get(a => a.Id == id && a.PatientId == patientId &&
                a.AppointmentStatus == AppointmentConstants.Scheduled &&
                a.AppointmentDate > now && a.MedicalRecord == null, tracked: false)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.AppointmentStatus, AppointmentConstants.Cancelled), ct);
        if (changed == 0) return NotFound();

        logger.LogInformation("Appointment {AppointmentId} cancelled by patient account {UserId}", id, AccountId);
        TempData["Notice"] = "Appointment cancelled.";
        return RedirectToAction(nameof(Index));
    }
}
