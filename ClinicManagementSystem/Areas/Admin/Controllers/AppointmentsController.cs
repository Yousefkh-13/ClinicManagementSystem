using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
public class AppointmentsController : Controller
{
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly IRepository<Patient> _patientRepository;
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IStringLocalizer<SharedResource> _localizer;
    public AppointmentsController(
        IRepository<Appointment> appointmentRepository,
        IRepository<Patient> patientRepository,
        IRepository<Doctor> doctorRepository,
        IStringLocalizer<SharedResource> localizer)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        var appointments = await _appointmentRepository.Get(
                includes: [a => a.Patient, a => a.Doctor, a => a.Doctor.User, a => a.CreatedByUser, a => a.UpdatedByUser!, a => a.MedicalRecord!],
                tracked: false,
                ignoreFilters: true)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync(ct);

        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        await LoadSelectListsAsync(ct: ct);
        return View(new Appointment
        {
            AppointmentDate = DateTime.Today.AddDays(1).AddHours(9),
            AppointmentStatus = "Scheduled"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Appointment appointment, CancellationToken ct = default)
    {
        ModelState.Remove(nameof(Appointment.Patient));
        ModelState.Remove(nameof(Appointment.Doctor));
        ModelState.Remove(nameof(Appointment.CreatedByUser));
        ModelState.Remove(nameof(Appointment.CreatedByUserId));
        ModelState.Remove(nameof(Appointment.MedicalRecord));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        appointment.CreatedByUserId = userId;

        await ValidateAppointmentAsync(appointment, ct: ct);

        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        var created = await _appointmentRepository.CreateAsync(appointment, ct);
        if (!created)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save the appointment."].Value;
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        var savedRows = await _appointmentRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not commit the appointment to the database."].Value;
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Appointment created successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Update(int id, CancellationToken ct = default)
    {
        var appointment = _appointmentRepository.GetOne(
            a => a.Id == id,
            includes: [a => a.MedicalRecord!],
            tracked: false,
            ignoreFilters: true);

        if (appointment is null)
            return NotFound();

        await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, Appointment appointment, CancellationToken ct = default)
    {
        if (id != appointment.Id)
            return BadRequest();

        ModelState.Remove(nameof(Appointment.Patient));
        ModelState.Remove(nameof(Appointment.Doctor));
        ModelState.Remove(nameof(Appointment.CreatedByUser));
        ModelState.Remove(nameof(Appointment.CreatedByUserId));
        ModelState.Remove(nameof(Appointment.MedicalRecord));

        var existing = _appointmentRepository.GetOne(a => a.Id == id, tracked: true, ignoreFilters: true);
        if (existing is null)
            return NotFound();

        appointment.CreatedByUserId = existing.CreatedByUserId;

        await ValidateAppointmentAsync(appointment, ignoreAppointmentId: appointment.Id, ct: ct);

        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        existing.PatientId = appointment.PatientId;
        existing.DoctorId = appointment.DoctorId;
        existing.AppointmentDate = appointment.AppointmentDate;
        existing.AppointmentStatus = appointment.AppointmentStatus;
        existing.IsPaid = appointment.IsPaid;

        existing.UpdatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var updated = _appointmentRepository.Update(existing);
        if (!updated)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not update the appointment."].Value;
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        var savedRows = await _appointmentRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save appointment changes."].Value;
            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId, appointment.AppointmentStatus, ct);
            return View(appointment);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Appointment updated successfully"].Value;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var appointment = _appointmentRepository.GetOne(
            a => a.Id == id,
            includes: [a => a.MedicalRecord!],
            tracked: true,
            ignoreFilters: true);

        if (appointment is null)
            return NotFound();

        if (appointment.MedicalRecord is not null)
        {
            appointment.AppointmentStatus = "Cancelled";
            appointment.UpdatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            _appointmentRepository.Update(appointment);
            await _appointmentRepository.CommitAsync(ct);
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Appointment has a medical record, so its status was set to Cancelled instead of deleting."].Value; // [CHG] توحيد مفتاح الخطأ/التحذير مع NotificationConstants
            return RedirectToAction(nameof(Index));
        }

        var deleted = _appointmentRepository.Delete(appointment);
        if (!deleted)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not delete the appointment."].Value;
            return RedirectToAction(nameof(Index));
        }

        var savedRows = await _appointmentRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Unable to delete the appointment."].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Appointment deleted successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAppointmentAsync(Appointment appointment, int? ignoreAppointmentId = null, CancellationToken ct = default)
    {
        if (appointment.AppointmentDate < DateTime.Now.AddMinutes(-5) && appointment.AppointmentStatus == "Scheduled")
        {
            ModelState.AddModelError(nameof(Appointment.AppointmentDate), _localizer["Appointment date cannot be in the past."]);
        }

        var patientExists = await _patientRepository.Get(p => p.Id == appointment.PatientId, tracked: false).AnyAsync(ct);
        if (!patientExists)
        {
            ModelState.AddModelError(nameof(Appointment.PatientId), _localizer["Selected patient does not exist."]);
        }

        var doctor = await _doctorRepository.Get(d => d.Id == appointment.DoctorId, tracked: false)
            .FirstOrDefaultAsync(ct);
        if (doctor is null)
        {
            ModelState.AddModelError(nameof(Appointment.DoctorId), _localizer["Selected active doctor does not exist."]);
        }
        else if (appointment.AppointmentStatus == AppointmentConstants.Scheduled)
        {
            var date = appointment.AppointmentDate;
            var schedule = Areas.PatientPortal.ViewModels.WorkingSchedule.Parse(doctor.WorkingHours);

            if (schedule is null)
                ModelState.AddModelError(nameof(Appointment.DoctorId), _localizer["This doctor has no shift set."]);
            else if (!schedule.Allows(date) ||
                     (date.Hour * 60 + date.Minute - schedule.StartMinute) % ClinicShifts.SlotMinutes != 0)
                ModelState.AddModelError(nameof(Appointment.AppointmentDate),
                    _localizer["Choose a time within the doctor's shift ({0}), every 30 minutes.", doctor.WorkingHours!]);
        }

        if (appointment.AppointmentStatus != "Cancelled")
        {
            var hasConflict = await _appointmentRepository.Get(
                a => a.DoctorId == appointment.DoctorId
                     && a.AppointmentDate == appointment.AppointmentDate
                     && a.AppointmentStatus != "Cancelled"
                     && (!ignoreAppointmentId.HasValue || a.Id != ignoreAppointmentId.Value),
                tracked: false,
                ignoreFilters: true).AnyAsync(ct);

            if (hasConflict)
            {
                ModelState.AddModelError(nameof(Appointment.AppointmentDate), _localizer["This doctor already has an appointment at this exact time."]);
            }
        }
    }

    private async Task LoadSelectListsAsync(
        int? selectedPatientId = null,
        int? selectedDoctorId = null,
        string? selectedStatus = null,
        CancellationToken ct = default)
    {
        var patients = await _patientRepository.Get(tracked: false)
            .OrderBy(p => p.FName)
            .ThenBy(p => p.LName)
            .Select(p => new
            {
                p.Id,
                FullName = p.FName + " " + p.LName + " (" + p.Phone + ")"
            })
            .ToListAsync(ct);

        var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        var doctors = await _doctorRepository.Get(includes: [d => d.User, d => d.Specialty], tracked: false)
            .Select(d => new
            {
                d.Id,
                DisplayName = d.User.FirstName + " " + d.User.LastName + " - " + (isArabic && d.Specialty.NameAr != null ? d.Specialty.NameAr : d.Specialty.Name)
            })
            .ToListAsync(ct);

        ViewBag.Patients = new SelectList(patients, "Id", "FullName", selectedPatientId);
        ViewBag.Doctors = new SelectList(doctors, "Id", "DisplayName", selectedDoctorId);
        ViewBag.Statuses = new SelectList(new[] { "Scheduled", "Completed", "Cancelled" }.Select(s => new { Value = s, Text = _localizer[s].Value }),
    "Value", "Text", selectedStatus);
    }
}