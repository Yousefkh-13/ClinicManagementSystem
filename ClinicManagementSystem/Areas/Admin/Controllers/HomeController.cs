namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]

public class HomeController : Controller
{
    private readonly IRepository<Patient> _patientRepository;
    private readonly IRepository<Doctor> _doctorRepository;
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly IRepository<MedicalRecord> _medicalRecordRepository;

    public HomeController(
    IRepository<Patient> patientRepository,
    IRepository<Doctor> doctorRepository,
    IRepository<Appointment> appointmentRepository,
    IRepository<MedicalRecord> medicalRecordRepository)
    {
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _appointmentRepository = appointmentRepository;
        _medicalRecordRepository = medicalRecordRepository;
    }

    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        var model = new AdminDashboardVM
        {
            PatientsCount = await _patientRepository.Get(tracked: false).CountAsync(ct),
            DoctorsCount = await _doctorRepository.Get(tracked: false).CountAsync(ct),
            MedicalRecordsCount = await _medicalRecordRepository.Get(tracked: false).CountAsync(ct),
            TodayAppointments = await _appointmentRepository.Get(
                    a => a.AppointmentDate.Date == DateTime.Today,
                    includes: [a => a.Patient, a => a.Doctor, a => a.Doctor.User],
                    tracked: false,
                    ignoreFilters: true)
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync(ct)
        };
        return View(model);
    }
}
