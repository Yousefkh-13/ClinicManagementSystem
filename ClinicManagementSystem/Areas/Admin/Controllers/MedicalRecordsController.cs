using ClinicManagementSystem.Helpers;
using Microsoft.AspNetCore.Authorization;
using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.DOCTOR_ROLE}")]
public class MedicalRecordsController : Controller
{
    private readonly IRepository<MedicalRecord> _medicalRecordRepository;
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly ClinicAccessHelper _accessHelper;
    private readonly IStringLocalizer<SharedResource> _localizer;
    public MedicalRecordsController(
        IRepository<MedicalRecord> medicalRecordRepository,
        IRepository<Appointment> appointmentRepository,
        ClinicAccessHelper accessHelper,
        IStringLocalizer<SharedResource> localizer)
    {
        _medicalRecordRepository = medicalRecordRepository;
        _appointmentRepository = appointmentRepository;
        _accessHelper = accessHelper;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        var query = _medicalRecordRepository.Get(
            includes: [m => m.Appointment],
            tracked: false);

        if (!ClinicAccessHelper.IsAdmin(User))
        {
            var doctorId = await _accessHelper.GetCurrentDoctorIdAsync(User, ct);
            if (!doctorId.HasValue)
                return Forbid();

            query = query.Where(m => m.Appointment.DoctorId == doctorId.Value);
        }

        var records = await query
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(ct);

        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct = default)
    {
        var record = _medicalRecordRepository.GetOne(
            expression: m => m.Id == id,
            includes: [m => m.Appointment],
            tracked: false);

        if (record is null)
            return NotFound();

        if (!await _accessHelper.CanAccessAppointmentAsync(User, record.Appointment, ct))
            return Forbid();

        return View(record);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        await PopulateAppointmentsDropDownAsync(ct: ct);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MedicalRecord model, CancellationToken ct = default)
    {
        ModelState.Remove(nameof(MedicalRecord.Appointment));

        var appointment = _appointmentRepository.GetOne(
            expression: a => a.Id == model.AppointmentId,
            tracked: false);

        if (appointment is null)
        {
            ModelState.AddModelError(nameof(MedicalRecord.AppointmentId), _localizer["Selected appointment does not exist."]);
        }
        else if (!await _accessHelper.CanAccessAppointmentAsync(User, appointment, ct))
        {
            return Forbid();
        }

        var existingRecord = _medicalRecordRepository.GetOne(
            expression: m => m.AppointmentId == model.AppointmentId,
            tracked: false);

        if (existingRecord is not null)
        {
            ModelState.AddModelError(nameof(MedicalRecord.AppointmentId), _localizer["This appointment already has a medical record."]);
        }

        if (!ModelState.IsValid)
        {
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;

        var created = await _medicalRecordRepository.CreateAsync(model, ct);
        if (!created)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not create the medical record."].Value;
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        var savedRows = await _medicalRecordRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save the medical record to the database."].Value;
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Medical record created successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
    {
        var record = _medicalRecordRepository.GetOne(
            expression: m => m.Id == id,
            includes: [m => m.Appointment],
            tracked: false);

        if (record is null)
            return NotFound();

        if (!await _accessHelper.CanAccessAppointmentAsync(User, record.Appointment, ct))
            return Forbid();

        await PopulateAppointmentsDropDownAsync(record.AppointmentId, ct);
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MedicalRecord model, CancellationToken ct = default)
    {
        if (id != model.Id)
            return BadRequest();

        ModelState.Remove(nameof(MedicalRecord.Appointment));

        var existingRecord = _medicalRecordRepository.GetOne(
            expression: m => m.Id == id,
            includes: [m => m.Appointment],
            tracked: true);

        if (existingRecord is null)
            return NotFound();

        if (!await _accessHelper.CanAccessAppointmentAsync(User, existingRecord.Appointment, ct))
            return Forbid();

        if (!ModelState.IsValid)
        {
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        if (model.AppointmentId != existingRecord.AppointmentId)
        {
            var newAppointment = _appointmentRepository.GetOne(a => a.Id == model.AppointmentId, tracked: false);
            if (newAppointment is null)
            {
                ModelState.AddModelError(nameof(MedicalRecord.AppointmentId), _localizer["Selected appointment does not exist."]);
                await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
                return View(model);
            }

            if (!await _accessHelper.CanAccessAppointmentAsync(User, newAppointment, ct))
                return Forbid();
        }

        existingRecord.Symptoms = model.Symptoms;
        existingRecord.Diagnosis = model.Diagnosis;
        existingRecord.Prescription = model.Prescription;
        existingRecord.DoctorNotes = model.DoctorNotes;
        existingRecord.AppointmentId = model.AppointmentId;

        var updated = _medicalRecordRepository.Update(existingRecord);
        if (!updated)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not update the medical record."].Value;
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        var savedRows = await _medicalRecordRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save medical record changes."].Value;
            await PopulateAppointmentsDropDownAsync(model.AppointmentId, ct);
            return View(model);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Medical record updated successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var record = _medicalRecordRepository.GetOne(
            expression: m => m.Id == id,
            includes: [m => m.Appointment],
            tracked: true);

        if (record is null)
            return NotFound();

        if (!await _accessHelper.CanAccessAppointmentAsync(User, record.Appointment, ct))
            return Forbid();

        var deleted = _medicalRecordRepository.Delete(record);
        if (!deleted)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not delete the medical record."].Value;
            return RedirectToAction(nameof(Index));
        }

        var savedRows = await _medicalRecordRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Unable to delete the medical record."].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Medical record deleted successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateAppointmentsDropDownAsync(object? selectedAppointment = null, CancellationToken ct = default)
    {
        var query = _appointmentRepository.Get(tracked: false);

        if (!ClinicAccessHelper.IsAdmin(User))
        {
            var doctorId = await _accessHelper.GetCurrentDoctorIdAsync(User, ct);
            query = doctorId.HasValue
                ? query.Where(a => a.DoctorId == doctorId.Value)
                : query.Where(a => false);
        }

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync(ct);

        ViewBag.Appointments = new SelectList(appointments, nameof(Appointment.Id), nameof(Appointment.Id), selectedAppointment);
    }
}