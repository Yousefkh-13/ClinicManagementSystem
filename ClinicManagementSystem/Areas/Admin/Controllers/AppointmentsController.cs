using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.Admin.Controllers
{
    [Area(AreaConstants.ADMIN_CONSTANT)]
    [Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
    public class AppointmentsController : Controller
    {
        private readonly IRepository<Appointment> _appointment;
        private readonly IRepository<Patient> _patient;
        private readonly IRepository<Doctor> _doctor;

        public AppointmentsController(
            IRepository<Appointment> appointment,
            IRepository<Patient> patient,
            IRepository<Doctor> doctor)
        {
            _appointment = appointment;
            _patient = patient;
            _doctor = doctor;
        }

        // GET: Admin/Appointments
        // This method retrieves a list of all appointments from the database,
        // including related entities such as Patient, Doctor, CreatedByUser, and MedicalRecord.
        public async Task<IActionResult> Index()
        {
            var appointments = await _appointment.Get(
                includes: [a => a.Patient, a => a.Doctor, a => a.CreatedByUser, a => a.MedicalRecord!],
                tracked: false,
                ignoreFilters: true)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }

        // GET: Admin/Appointments/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSelectListsAsync();
            return View(new Appointment
            {
                AppointmentDate = DateTime.Now.AddHours(1),
                AppointmentStatus = "Scheduled"
            });
        }

        // POST: Admin/Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment appointment)
        {
            // We'll configure the navigation fields and the CreatedByUserId on the server
            ModelState.Remove(nameof(Appointment.Patient));
            ModelState.Remove(nameof(Appointment.Doctor));
            ModelState.Remove(nameof(Appointment.CreatedByUser));
            ModelState.Remove(nameof(Appointment.CreatedByUserId));
            ModelState.Remove(nameof(Appointment.MedicalRecord));

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            appointment.CreatedByUserId = userId;

            await ValidateAppointmentAsync(appointment);

            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId);
                return View(appointment);
            }

            var created = await _appointment.CreateAsync(appointment);
            if (!created)
            {
                TempData["Error"] = "Could not save the appointment.";
                await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId);
                return View(appointment);
            }

            await _appointment.CommitAsync();
            TempData["Success"] = "Appointment created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Appointments/Update/5
        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var appointment = _appointment.GetOne(
                a => a.Id == id,
                includes: [a => a.MedicalRecord!],
                tracked: false,
                ignoreFilters: true);

            if (appointment is null)
            {
                return NotFound();
            }

            await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId);
            return View(appointment);
        }

        // POST: Admin/Appointments/Update/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, Appointment appointment)
        {
            if (id != appointment.Id)
            {
                return BadRequest();
            }

            ModelState.Remove(nameof(Appointment.Patient));
            ModelState.Remove(nameof(Appointment.Doctor));
            ModelState.Remove(nameof(Appointment.CreatedByUser));
            ModelState.Remove(nameof(Appointment.MedicalRecord));

            var existing = _appointment.GetOne(a => a.Id == id, tracked: false, ignoreFilters: true);
            if (existing is null)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(appointment.CreatedByUserId))
            {
                appointment.CreatedByUserId = existing.CreatedByUserId;
            }

            await ValidateAppointmentAsync(appointment, ignoreAppointmentId: appointment.Id);

            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(appointment.PatientId, appointment.DoctorId);
                return View(appointment);
            }

            _appointment.Update(appointment);
            await _appointment.CommitAsync();

            TempData["Success"] = "Appointment updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Appointments/Delete/5
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var appointment = _appointment.GetOne(
                a => a.Id == id,
                includes: [a => a.MedicalRecord!],
                tracked: true,
                ignoreFilters: true);

            if (appointment is null)
            {
                return NotFound();
            }

            // Protecting medical records: If an appointment has a MedicalRecord, we should deactivate it instead of permanently deleting it.
            if (appointment.MedicalRecord is not null)
            {
                appointment.AppointmentStatus = "Cancelled";
                _appointment.Update(appointment);
                await _appointment.CommitAsync();
                TempData["Warning"] = "Appointment has a medical record, so its status was set to Cancelled instead of deleting.";
                return RedirectToAction(nameof(Index));
            }

            _appointment.Delete(appointment);
            await _appointment.CommitAsync();

            TempData["Success"] = "Appointment deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Helper Methods

        //ValidateAppointmentAsync is used to ensure that the appointment being created or updated meets certain criteria.
        //It checks if the appointment date is in the past,
        //verifies that the selected patient and doctor exist,
        //and checks for scheduling conflicts with other appointments for the same doctor.
        //If any validation fails, it adds appropriate error messages to the ModelState.
        private async Task ValidateAppointmentAsync(Appointment appointment, int? ignoreAppointmentId = null)
        {
            if (appointment.AppointmentDate < DateTime.Now.AddMinutes(-5) && appointment.AppointmentStatus == "Scheduled")
            {
                ModelState.AddModelError(nameof(Appointment.AppointmentDate), "Appointment date cannot be in the past.");
            }

            var patientExists = await _patient.Get(p => p.Id == appointment.PatientId, tracked: false).AnyAsync();
            if (!patientExists)
            {
                ModelState.AddModelError(nameof(Appointment.PatientId), "Selected patient does not exist.");
            }

            var doctorExists = await _doctor.Get(d => d.Id == appointment.DoctorId, tracked: false).AnyAsync();
            if (!doctorExists)
            {
                ModelState.AddModelError(nameof(Appointment.DoctorId), "Selected active doctor does not exist.");
            }

            if (appointment.AppointmentStatus != "Cancelled")
            {
                var hasConflict = await _appointment.Get(
                    a => a.DoctorId == appointment.DoctorId
                         && a.AppointmentDate == appointment.AppointmentDate
                         && a.AppointmentStatus != "Cancelled"
                         && (!ignoreAppointmentId.HasValue || a.Id != ignoreAppointmentId.Value),
                    tracked: false,
                    ignoreFilters: true).AnyAsync();

                if (hasConflict)
                {
                    ModelState.AddModelError(nameof(Appointment.AppointmentDate), "This doctor already has an appointment at this exact time.");
                }
            }
        }

        // Load Select Lists for Patients and Doctors
        // This method retrieves the list of patients and doctors from the database,
        //We didn't  want to load the entire patient and doctor entities into the view,
        //so we project them into anonymous types containing only the necessary fields for display in the dropdowns.
        private async Task LoadSelectListsAsync(int? selectedPatientId = null, int? selectedDoctorId = null)
        {
            var patients = await _patient.Get(tracked: false)
                .OrderBy(p => p.FName)
                .ThenBy(p => p.LName)
                .Select(p => new
                {
                    p.Id,
                    FullName = p.FName + " " + p.LName + " (" + p.Phone + ")"
                })
                .ToListAsync();

            var doctors = await _doctor.Get(includes: [d => d.User, d => d.Specialty], tracked: false)
                .Select(d => new
                {
                    d.Id,
                    DisplayName = d.User.FirstName + " " + d.User.LastName + " - " + d.Specialty.Name
                })
                .ToListAsync();

            ViewBag.Patients = new SelectList(patients, "Id", "FullName", selectedPatientId);
            ViewBag.Doctors = new SelectList(doctors, "Id", "DisplayName", selectedDoctorId);
            ViewBag.Statuses = new SelectList(new[] { "Scheduled", "Completed", "Cancelled" },
                selectedValue: null);
        }

    }
}
