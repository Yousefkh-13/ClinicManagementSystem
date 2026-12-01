using System.Linq.Expressions;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Repositories.IRepositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class MedicalRecordsController : Controller
    {
        private readonly IRepository<MedicalRecord> _medicalRecordRepo;
        private readonly IRepository<Appointment> _appointmentRepo;

        public MedicalRecordsController(
            IRepository<MedicalRecord> medicalRecordRepo,
            IRepository<Appointment> appointmentRepo)
        {
            _medicalRecordRepo = medicalRecordRepo;
            _appointmentRepo = appointmentRepo;
        }

        //  عرض كل السجلات الطبية (Index)
        public async Task<IActionResult> Index()
        {
            var records = await _medicalRecordRepo.Get(
                includes: new Expression<Func<MedicalRecord, object>>[] { m => m.Appointment },
                tracked: false
            ).ToListAsync();

            return View(records);
        }

        //  عرض تفاصيل سجل طبي واحد (Details)
        public IActionResult Details(int id)
        {
            var record = _medicalRecordRepo.GetOne(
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
            var existingRecord = _medicalRecordRepo.GetOne(
                expression: m => m.AppointmentId == model.AppointmentId,
                tracked: false
            );

            if (existingRecord != null)
            {
                ModelState.AddModelError("AppointmentId", "هذا الحجز مسجل له سجل طبي بالفعل.");
            }

            // تجاهل التحقق من Navigation Property لو موجودة في الموديل
            ModelState.Remove(nameof(MedicalRecord.Appointment));

            if (!ModelState.IsValid)
            {
                PopulateAppointmentsDropDown(model.AppointmentId);
                return View(model);
            }

            model.CreatedAt = DateTime.Now;
            await _medicalRecordRepo.CreateAsync(model);
            await _medicalRecordRepo.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        //  فتح صفحة تعديل سجل طبي (Edit - GET)
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var record = _medicalRecordRepo.GetOne(expression: m => m.Id == id);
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

            var existingRecord = _medicalRecordRepo.GetOne(expression: m => m.Id == id);
            if (existingRecord == null)
                return NotFound();

            existingRecord.Symptoms = model.Symptoms;
            existingRecord.Diagnosis = model.Diagnosis;
            existingRecord.Prescription = model.Prescription;
            existingRecord.DoctorNotes = model.DoctorNotes;
            existingRecord.AppointmentId = model.AppointmentId;

            _medicalRecordRepo.Update(existingRecord);
            await _medicalRecordRepo.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        //  حذف سجل طبي (Delete - POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var record = _medicalRecordRepo.GetOne(expression: m => m.Id == id);
            if (record == null)
                return NotFound();

            _medicalRecordRepo.Delete(record);
            await _medicalRecordRepo.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        private void PopulateAppointmentsDropDown(object? selectedAppointment = null)
        {
            var appointments = _appointmentRepo.Get(tracked: false).ToList();
            ViewBag.Appointments = new SelectList(appointments, nameof(Appointment.Id), nameof(Appointment.Id), selectedAppointment);
        }
    }
}