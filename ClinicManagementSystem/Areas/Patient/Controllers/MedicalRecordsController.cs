using ClinicManagementSystem.Areas.PatientPortal.ViewModels;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class MedicalRecordsController(UserManager<ApplicationUser> users,
    IRepository<Models.Patient> patients, IRepository<MedicalRecord> records)
    : PatientAccountController(users, patients)
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var (account, patientId) = await ProfileAsync(ct);
        if (account == null) return Forbid();

        //if (patientId == null) return View(new List<RecordSummaryVM>());

        // Check if the patient's records are locked
        var locked = (await Users.GetClaimsAsync(account)).Any(c => c.Type == PatientClaimConstants.RECORDS_LOCKED);
        ViewBag.RecordsLocked = locked;
        if (patientId == null || locked) return View(new List<RecordSummaryVM>());

        var items = await records.Get(r => r.Appointment.PatientId == patientId,
                tracked: false, ignoreFilters: true)
            .OrderByDescending(r => r.Appointment.AppointmentDate)
            .Select(r => new RecordSummaryVM(r.AppointmentId, r.Appointment.AppointmentDate,
                r.Appointment.Doctor.User.FirstName + " " + r.Appointment.Doctor.User.LastName,
                r.Appointment.Doctor.Specialty.Name)).ToListAsync(ct);
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        //var patientId = (await ProfileAsync(ct)).PatientId;
        //if (patientId is not > 0) return NotFound();

        // Check if the patient's records are locked
        var (account, patientId) = await ProfileAsync(ct);
        if (account == null || patientId is not > 0) return NotFound();
        if ((await Users.GetClaimsAsync(account)).Any(c => c.Type == PatientClaimConstants.RECORDS_LOCKED))
            return NotFound();

        var record = await records.Get(r => r.AppointmentId == id && r.Appointment.PatientId == patientId,
                tracked: false, ignoreFilters: true)
            .Select(r => new RecordVM(r.AppointmentId, r.CreatedAt,
                r.Appointment.Doctor.User.FirstName + " " + r.Appointment.Doctor.User.LastName,
                r.Symptoms, r.Diagnosis, r.Prescription, r.DoctorNotes))
            .SingleOrDefaultAsync(ct);
        return record == null ? NotFound() : View(record);
    }
}
