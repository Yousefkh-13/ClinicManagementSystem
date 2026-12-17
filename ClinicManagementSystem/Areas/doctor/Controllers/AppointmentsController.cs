using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.doctor.Controllers;

[Area(AreaConstants.DOCTOR_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.DOCTOR_ROLE}")]
public class AppointmentsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Patient> _patientRepository;
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly IRepository<MedicalRecord> _medicalRecordRepository;
    private IEnumerable<Appointment> GetDoctorAppointments(DateTime date)
    {
        var userId = _userManager.GetUserId(User);

        var doctor = _doctorRepository.GetOne(d => d.UserId == userId);
        if (doctor is null) return Enumerable.Empty<Appointment>();

        return _appointmentRepository
            .Get(a => a.DoctorId == doctor.Id && a.AppointmentDate.Date == date.Date,
            includes:
                [
                    a => a.Patient,
                    a => a.CreatedByUser
                ]);
    }
    public AppointmentsController(UserManager<ApplicationUser> userManager, IRepository<Doctor> doctorRepository, IRepository<Appointment> appointmentRepository, IRepository<Patient> patientRepository, IRepository<MedicalRecord> medicalRecordRepository)
    {
        _userManager = userManager;
        _doctorRepository = doctorRepository;
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _medicalRecordRepository = medicalRecordRepository;
    }

    [HttpGet]
    public IActionResult Index(DateTime? date)
    {
        var selectedDate = date?.Date ?? DateTime.Today;

        var appointments = GetDoctorAppointments(selectedDate);

        ViewBag.SelectedDate = selectedDate;

        return View(appointments);
    }

    [HttpGet]
    public IActionResult Dashboard(DateTime? date)
    {

        var selectedDate = date?.Date ?? DateTime.Today;

        var appointments = GetDoctorAppointments(selectedDate);

        ViewBag.SelectedDate = selectedDate;

        return View(appointments);
    }


    [HttpGet]
    public IActionResult Details(int id)
    {
        var appointment = _appointmentRepository.GetOne(a => a.Id == id && a.Doctor.UserId == _userManager.GetUserId(User),
         includes:
         [
            a => a.Patient,
            a => a.CreatedByUser,
            a => a.MedicalRecord
         ]);

        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (!ModelState.IsValid) return BadRequest();

        var appointment = _appointmentRepository
         .GetOne(a => a.Id == id && a.Doctor.UserId == _userManager.GetUserId(User));

        if (appointment == null) return NotFound();

        appointment.AppointmentStatus = status;

        await _appointmentRepository.CommitAsync();
        return RedirectToAction(nameof(Details), new { id = appointment.Id });
    }

    [HttpPost]
    public async Task<IActionResult> SaveMedicalRecord(int AppointmentId, MedicalRecord medicalRecord)
    {
        var appointment = _appointmentRepository
            .GetOne(a => a.Id == AppointmentId && a.Doctor.UserId == _userManager.GetUserId(User));

        var medicalRecrodInDb = _medicalRecordRepository.GetOne(m => m.AppointmentId == AppointmentId);

        if (appointment == null)
            return NotFound();

        if (medicalRecord == null) return NotFound();

        if (medicalRecrodInDb == null)
        {
            medicalRecord.AppointmentId = AppointmentId;
            await _medicalRecordRepository.CreateAsync(medicalRecord);

        }
        else
        {
            medicalRecrodInDb.Diagnosis = medicalRecord.Diagnosis;
            medicalRecrodInDb.DoctorNotes = medicalRecord.DoctorNotes;
            medicalRecrodInDb.Prescription = medicalRecord.Prescription;
            medicalRecrodInDb.Symptoms = medicalRecord.Symptoms;
        }
        await _appointmentRepository.CommitAsync();
        return RedirectToAction(nameof(Details), new { id = appointment.Id });
    }

}
