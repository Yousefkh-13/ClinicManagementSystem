using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using ClinicManagementSystem.Data;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class MedicalRecordsController(ApplicationDbContext db, IRepository<MedicalRecord> records) : PortalController
{
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var patientId = await ProfileIdAsync(db, ct);
        if (patientId is not > 0) return NotFound();

        var record = await records.Get(r => r.AppointmentId == id && r.Appointment.PatientId == patientId,
                tracked: false, ignoreFilters: true)
            .Select(r => new RecordVM(r.AppointmentId, r.CreatedAt,
                r.Appointment.Doctor.User.FirstName + " " + r.Appointment.Doctor.User.LastName,
                r.Symptoms, r.Diagnosis, r.Prescription, r.DoctorNotes))
            .SingleOrDefaultAsync(ct);
        return record == null ? NotFound() : View(record);
    }
}
