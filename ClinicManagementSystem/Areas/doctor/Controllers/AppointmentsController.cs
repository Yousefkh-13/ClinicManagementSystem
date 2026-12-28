using Microsoft.AspNetCore.Authorization;
using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.doctor.Controllers;

[Area(AreaConstants.DOCTOR_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.DOCTOR_ROLE}")]
public class AppointmentsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly IRepository<MedicalRecord> _medicalRecordRepository;
    private readonly IStringLocalizer<SharedResource> _localizer;
    public AppointmentsController(
        UserManager<ApplicationUser> userManager,
        IRepository<Doctor> doctorRepository,
        IRepository<Appointment> appointmentRepository,
        IRepository<MedicalRecord> medicalRecordRepository,
        IStringLocalizer<SharedResource> localizer)
    {
        _userManager = userManager;
        _doctorRepository = doctorRepository;
        _appointmentRepository = appointmentRepository;
        _medicalRecordRepository = medicalRecordRepository;
        _localizer = localizer;
    }

    private async Task<Doctor?> GetCurrentDoctorAsync()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return null;

        return _doctorRepository.GetOne(d => d.UserId == userId, tracked: false);
    }

    private async Task<List<Appointment>> GetDoctorAppointmentsAsync(DateTime date, CancellationToken ct)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor is null)
            return [];

        return await _appointmentRepository
            .Get(
                a => a.DoctorId == doctor.Id && a.AppointmentDate.Date == date.Date,
                includes: [a => a.Patient, a => a.CreatedByUser, a => a.UpdatedByUser!],
                tracked: false)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync(ct);
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? date, CancellationToken ct = default)
    {
        var selectedDate = date?.Date ?? DateTime.Today;
        ViewBag.SelectedDate = selectedDate;

        var appointments = await GetDoctorAppointmentsAsync(selectedDate, ct);
        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(DateTime? date, CancellationToken ct = default)
    {
        var selectedDate = date?.Date ?? DateTime.Today;
        ViewBag.SelectedDate = selectedDate;

        var appointments = await GetDoctorAppointmentsAsync(selectedDate, ct);
        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor is null)
            return Challenge();

        var appointment = _appointmentRepository.GetOne(
            a => a.Id == id && a.DoctorId == doctor.Id,
            includes: [a => a.Patient, a => a.CreatedByUser, a => a.UpdatedByUser!, a => a.MedicalRecord!],
            tracked: false);

        if (appointment is null)
            return NotFound();

        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(status) || !AppointmentConstants.AllowedStatuses.Contains(status))
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Invalid appointment status."].Value;
            return RedirectToAction(nameof(Details), new { id });
        }

        var doctor = await GetCurrentDoctorAsync();
        if (doctor is null)
            return Challenge();

        var appointment = _appointmentRepository.GetOne(
            a => a.Id == id && a.DoctorId == doctor.Id,
            tracked: true);

        if (appointment is null)
            return NotFound();

        try
        {
            appointment.AppointmentStatus = status;
            
            appointment.UpdatedByUserId = _userManager.GetUserId(User);

            _appointmentRepository.Update(appointment);
            var saved = await _appointmentRepository.CommitAsync(ct);

            if (saved <= 0)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not update appointment status."].Value;
                return RedirectToAction(nameof(Details), new { id = appointment.Id });
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Appointment status updated successfully."].Value;
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An unexpected error occurred while updating status."].Value;
        }

        return RedirectToAction(nameof(Details), new { id = appointment.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMedicalRecord(int appointmentId, MedicalRecord medicalRecord, CancellationToken ct = default)
    {
        var doctor = await GetCurrentDoctorAsync();
        if (doctor is null)
            return Challenge();

        var appointment = _appointmentRepository.GetOne(
            a => a.Id == appointmentId && a.DoctorId == doctor.Id,
            tracked: false);

        if (appointment is null)
            return NotFound();

        if (medicalRecord is null)
            return BadRequest();

        try
        {
            var existingRecord = _medicalRecordRepository.GetOne(m => m.AppointmentId == appointmentId, tracked: true);

            if (existingRecord is null)
            {
                medicalRecord.AppointmentId = appointmentId;
                await _medicalRecordRepository.CreateAsync(medicalRecord, ct);
            }
            else
            {
                existingRecord.Diagnosis = medicalRecord.Diagnosis;
                existingRecord.DoctorNotes = medicalRecord.DoctorNotes;
                existingRecord.Prescription = medicalRecord.Prescription;
                existingRecord.Symptoms = medicalRecord.Symptoms;
                _medicalRecordRepository.Update(existingRecord);
            }

            var saved = await _medicalRecordRepository.CommitAsync(ct);
            if (saved <= 0)
            {
                TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save the medical record."].Value;
                return RedirectToAction(nameof(Details), new { id = appointment.Id });
            }

            TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Medical record saved successfully."].Value;
        }
        catch
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["An unexpected error occurred while saving the medical record."].Value;
        }

        return RedirectToAction(nameof(Details), new { id = appointment.Id });
    }
}