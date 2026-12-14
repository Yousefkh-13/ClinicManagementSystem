using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClinicManagementSystem.Areas.Admin.Controllers
{
    [Area(AreaConstants.ADMIN_CONSTANT)]
    [Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.DOCTOR_ROLE}")]
    public class MedicalRecordsController : Controller
    {
        private readonly IRepository<MedicalRecord> _medicalRecord;
        private readonly IRepository<Appointment> _appointment;

        public MedicalRecordsController(
            IRepository<MedicalRecord> medicalRecord,
            IRepository<Appointment> appointment)
        {
            _medicalRecord = medicalRecord;
            _appointment = appointment;
        }

        //  عرض كل السجلات الطبية (Index)
        public async Task<IActionResult> Index()
        {
            var records = await _medicalRecord.Get(
                includes: new Expression<Func<MedicalRecord, object>>[] { m => m.Appointment },
                tracked: false
            ).ToListAsync();

            return View(records);
        }

        //  عرض تفاصيل سجل طبي واحد (Details)
        public IActionResult Details(int id)
        {
            var record = _medicalRecord.GetOne(
                expression: m => m.Id == id,
                includes: new Expression<Func<MedicalRecord, object>>[] { m => m.Appointment },
                tracked: false
            );

            if (record == null)
                return NotFound();

            return View(record);
        }

        //  فتح صفحة إضافة سجل طبي جديد (Create - GET)
        [HttpGet]
        public IActionResult Create()
        {
            PopulateAppointmentsDropDown();
            return View();
        }

        //  حفظ السجل الطبي الجديد (Create - POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicalRecord model)
        {
            // التأكد إن الحجز ملوش سجل طبي مسجل قبل كده (علاقة 1:1)
            var existingRecord = _medicalRecord.GetOne(
                expression: m => m.AppointmentId == model.AppointmentId,
                tracked: false
            );

            if (existingRecord != null)
            {
                ModelState.AddModelError("AppointmentId", "This appointment already has a medical record.");
            }

            // تجاهل التحقق من Navigation Property لو موجودة في الموديل
            ModelState.Remove(nameof(MedicalRecord.Appointment));

            if (!ModelState.IsValid)
            {
                PopulateAppointmentsDropDown(model.AppointmentId);
                return View(model);
            }

            model.CreatedAt = DateTime.Now;
            await _medicalRecord.CreateAsync(model);
            await _medicalRecord.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        //  فتح صفحة تعديل سجل طبي (Edit - GET)
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var record = _medicalRecord.GetOne(expression: m => m.Id == id);
            if (record == null)
                return NotFound();

            PopulateAppointmentsDropDown(record.AppointmentId);
            return View(record);
        }

        //  حفظ التعديلات (Edit - POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MedicalRecord model)
        {
            if (id != model.Id)
                return BadRequest();

            ModelState.Remove(nameof(MedicalRecord.Appointment));

            if (!ModelState.IsValid)
            {
                PopulateAppointmentsDropDown(model.AppointmentId);
                return View(model);
            }

            var existingRecord = _medicalRecord.GetOne(expression: m => m.Id == id);
            if (existingRecord == null)
                return NotFound();

            existingRecord.Symptoms = model.Symptoms;
            existingRecord.Diagnosis = model.Diagnosis;
            existingRecord.Prescription = model.Prescription;
            existingRecord.DoctorNotes = model.DoctorNotes;
            existingRecord.AppointmentId = model.AppointmentId;

            _medicalRecord.Update(existingRecord);
            await _medicalRecord.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        //  حذف سجل طبي (Delete - POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var record = _medicalRecord.GetOne(expression: m => m.Id == id);
            if (record == null)
                return NotFound();

            _medicalRecord.Delete(record);
            await _medicalRecord.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        private void PopulateAppointmentsDropDown(object? selectedAppointment = null)
        {
            var appointments = _appointment.Get(tracked: false).ToList();
            ViewBag.Appointments = new SelectList(appointments, nameof(Appointment.Id), nameof(Appointment.Id), selectedAppointment);
        }
    }
}