
using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Areas.Admin.Controllers
{
    [Area(AreaConstants.ADMIN_CONSTANT)]
    [Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
    public class PatientsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PatientsController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index(string? searchString, int page = 1)
        {
            int pageSize = 10;

            var patients = _context.Patients.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                patients = patients.Where(p =>
                    p.NationalId == searchString ||
                    p.Phone.Contains(searchString));
            }

            int totalPatients = await patients.CountAsync();

            int totalPages = (int)Math.Ceiling(totalPatients / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            page = Math.Max(1, page);

            var result = await patients
                .AsNoTracking()
                .OrderBy(p => p.FName)
                .ThenBy(p => p.LName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SearchString = searchString;

            return View(result);
        }


        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Patient patient)
        {
            if (!string.IsNullOrWhiteSpace(patient.NationalId))
            {
                bool nationalIdExists = await _context.Patients
                    .AnyAsync(p => p.NationalId == patient.NationalId);

                if (nationalIdExists)
                {
                    ModelState.AddModelError(
                        nameof(patient.NationalId),
                        "This National ID is already registered.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(patient);
            }

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var patient = await _context.Patients.FindAsync(id);

            if (patient == null)
            {
                return NotFound();
            }

            return View(patient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, Patient patient)
        {
            if (id != patient.Id)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(patient.NationalId))
            {
                bool nationalIdExists = await _context.Patients
                    .AnyAsync(p =>
                        p.NationalId == patient.NationalId &&
                        p.Id != patient.Id);

                if (nationalIdExists)
                {
                    ModelState.AddModelError(
                        nameof(patient.NationalId),
                        "This National ID is already registered.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(patient);
            }

            var existingPatient = await _context.Patients.FindAsync(id);

            if (existingPatient == null)
            {
                return NotFound();
            }

            existingPatient.FName = patient.FName;
            existingPatient.LName = patient.LName;
            existingPatient.NationalId = patient.NationalId;
            existingPatient.Phone = patient.Phone;
            existingPatient.Age = patient.Age;
            existingPatient.Gender = patient.Gender;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var patient = await _context.Patients.FindAsync(id);

            if (patient == null)
            {
                return NotFound();
            }

            _context.Patients.Remove(patient);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }



    }
}
